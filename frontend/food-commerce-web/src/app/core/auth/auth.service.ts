import { HttpClient, HttpContext, HttpContextToken } from '@angular/common/http';
import { computed, DestroyRef, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { catchError, finalize, firstValueFrom, map, Observable, of, shareReplay, tap, throwError } from 'rxjs';
import { API_BASE_URL } from '../api/api';
import { AuthResponse, LoginRequest, RegisterRequest, SessionStatus, UserProfile } from './auth.models';

/** Marks requests that must not trigger the interceptor's refresh-and-retry logic. */
export const SKIP_AUTH_REFRESH = new HttpContextToken<boolean>(() => false);

interface SessionState {
  readonly status: SessionStatus;
  readonly user: UserProfile | null;
  readonly accessToken: string | null;
  readonly expiresAt: number | null;
}

const ANONYMOUS: SessionState = { status: 'anonymous', user: null, accessToken: null, expiresAt: null };

/** Refresh this long before the access token expires so requests rarely see a 401. */
const PROACTIVE_REFRESH_MARGIN_MS = 60_000;

/**
 * Owns the client session. The access token lives only in memory (never localStorage); the
 * refresh token is an HttpOnly cookie the browser sends to /api/v1/auth only. Page reloads
 * restore the session through a silent refresh.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly document = inject(DOCUMENT);

  private readonly state = signal<SessionState>({ ...ANONYMOUS, status: this.isBrowser ? 'unknown' : 'anonymous' });
  private refreshInFlight: Observable<AuthResponse> | null = null;
  private refreshTimer: ReturnType<typeof setTimeout> | null = null;
  private initialized: Promise<void> | null = null;

  readonly status = computed(() => this.state().status);
  readonly user = computed(() => this.state().user);
  readonly isAuthenticated = computed(() => this.state().status === 'authenticated');
  readonly firstName = computed(() => this.state().user?.fullName.split(' ')[0] ?? null);
  readonly roles = computed(() => this.state().user?.roles ?? []);
  readonly isAdmin = computed(() => this.roles().includes('Admin'));
  readonly canWriteCatalog = computed(
    () => this.isAdmin() || this.roles().includes('CatalogManager'),
  );
  readonly canWriteOrders = computed(
    () => this.isAdmin() || this.roles().includes('OrderManager'),
  );
  readonly canManageStaff = computed(() => this.isAdmin());

  constructor() {
    inject(DestroyRef).onDestroy(() => this.clearTimer());
  }

  get accessToken(): string | null {
    return this.state().accessToken;
  }

  /** Resolves once the initial session restore has completed (browser) or immediately (server). */
  ensureInitialized(): Promise<void> {
    if (!this.isBrowser) {
      return Promise.resolve();
    }

    if (this.state().status === 'authenticated' && this.state().accessToken) {
      this.initialized ??= Promise.resolve();
      return this.initialized;
    }

    // After sign-out there is no hint and memory is cleared — skip a pointless refresh call.
    if (this.state().status === 'anonymous' && !this.hasSessionHint()) {
      this.initialized ??= Promise.resolve();
      return this.initialized;
    }

    // Page reload (`unknown`) or session hint: try refresh. The HttpOnly refresh cookie lives on the
    // API host (cross-origin SWA); `jp_has_session` is often unreadable on the SPA origin.
    this.initialized ??= firstValueFrom(
      this.refresh().pipe(
        map(() => undefined),
        catchError(() => of(undefined)),
      ),
    );
    return this.initialized;
  }

  register(request: RegisterRequest): Observable<UserProfile> {
    return this.http
      .post<AuthResponse>(`${this.api}/auth/register`, request, this.authOptions())
      .pipe(map((response) => this.applySession(response)));
  }

  login(request: LoginRequest): Observable<UserProfile> {
    return this.http
      .post<AuthResponse>(`${this.api}/auth/login`, request, this.authOptions())
      .pipe(map((response) => this.applySession(response)));
  }

  /** Single-flight refresh: concurrent callers share one request so the token rotates once. */
  refresh(): Observable<AuthResponse> {
    if (!this.isBrowser) {
      return throwError(() => new Error('Session refresh is only available in the browser.'));
    }

    this.refreshInFlight ??= this.http.post<AuthResponse>(`${this.api}/auth/refresh`, null, this.authOptions()).pipe(
      tap({
        next: (response) => this.applySession(response),
        error: () => {
          // A login/register may finish while the anonymous refresh is in flight; don't sign them out.
          if (!this.state().accessToken) {
            this.clearSession();
          }
        },
      }),
      finalize(() => (this.refreshInFlight = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.refreshInFlight;
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${this.api}/auth/logout`, null, this.authOptions()).pipe(
      catchError(() => of(undefined)),
      map(() => undefined),
      finalize(() => this.clearSession()),
    );
  }

  forgotPassword(email: string): Observable<void> {
    return this.http.post<void>(`${this.api}/auth/forgot-password`, { email }, this.authOptions());
  }

  resetPassword(token: string, password: string, confirmPassword: string): Observable<void> {
    return this.http.post<void>(`${this.api}/auth/reset-password`, { token, password, confirmPassword }, this.authOptions());
  }

  verifyEmail(token: string): Observable<void> {
    return this.http
      .post<void>(`${this.api}/auth/verify-email`, { token }, this.authOptions())
      .pipe(tap(() => this.markEmailVerified()));
  }

  resendVerification(): Observable<void> {
    return this.http.post<void>(`${this.api}/auth/resend-verification`, null, this.authOptions());
  }

  clearSession(): void {
    this.clearTimer();
    this.initialized = null;
    this.refreshInFlight = null;
    this.state.set(ANONYMOUS);
  }

  /** Script-readable hint cookie set by the API next to the HttpOnly refresh cookie. */
  private hasSessionHint(): boolean {
    return /(?:^|;\s*)jp_has_session=1(?:;|$)/.test(this.document.cookie ?? '');
  }

  private applySession(response: AuthResponse): UserProfile {
    const expiresAt = Date.parse(response.accessTokenExpiresAt);
    this.initialized = null;
    this.refreshInFlight = null;
    this.state.set({ status: 'authenticated', user: response.user, accessToken: response.accessToken, expiresAt });
    this.scheduleRefresh(expiresAt);
    return response.user;
  }

  private markEmailVerified(): void {
    this.state.update((s) => (s.user ? { ...s, user: { ...s.user, emailVerified: true } } : s));
  }

  private scheduleRefresh(expiresAt: number): void {
    if (!this.isBrowser) {
      return;
    }

    this.clearTimer();
    const delay = Math.max(5_000, expiresAt - Date.now() - PROACTIVE_REFRESH_MARGIN_MS);
    this.refreshTimer = setTimeout(() => this.refresh().subscribe({ error: () => undefined }), delay);
  }

  private clearTimer(): void {
    if (this.refreshTimer) {
      clearTimeout(this.refreshTimer);
      this.refreshTimer = null;
    }
  }

  private authOptions() {
    return { withCredentials: true, context: new HttpContext().set(SKIP_AUTH_REFRESH, true) };
  }
}
