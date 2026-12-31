import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthResponse } from './auth.models';
import { authInterceptor } from './auth.interceptor';
import { AuthService, SKIP_AUTH_REFRESH } from './auth.service';
import { safeReturnUrl } from './auth.guards';

const profile = {
  id: '6c2a',
  fullName: 'Asha Rao',
  email: 'asha@example.com',
  mobileNumber: '+919876543210',
  emailVerified: false,
  roles: ['Customer'],
};

function authResponse(token: string, minutes = 15): AuthResponse {
  return { accessToken: token, accessTokenExpiresAt: new Date(Date.now() + minutes * 60_000).toISOString(), user: profile };
}

describe('AuthService and authInterceptor', () => {
  let auth: AuthService;
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    auth.clearSession();
    backend.verify();
    TestBed.inject(DOCUMENT).cookie = 'jp_has_session=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/';
  });

  it('logs in, keeps the token in memory only and sends credentials plus the CSRF header', () => {
    let user: unknown;
    auth.login({ email: 'asha@example.com', password: 'Mango&Chilli42' }).subscribe((u) => (user = u));

    const req = backend.expectOne('/api/v1/auth/login');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.get('X-Requested-With')).toBe('JaadiPickles');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush(authResponse('access-1'));

    expect(user).toEqual(profile);
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.firstName()).toBe('Asha');
    expect(auth.accessToken).toBe('access-1');
    expect(JSON.stringify(localStorage)).not.toContain('access-1');
    expect(JSON.stringify(sessionStorage)).not.toContain('access-1');
  });

  it('attaches the bearer token to API calls but never to third-party URLs', () => {
    auth.login({ email: 'a@b.co', password: 'x' }).subscribe();
    backend.expectOne('/api/v1/auth/login').flush(authResponse('access-1'));

    http.get('/api/v1/account/me').subscribe();
    http.get('https://cdn.example.com/x.json').subscribe();

    expect(backend.expectOne('/api/v1/account/me').request.headers.get('Authorization')).toBe('Bearer access-1');
    const external = backend.expectOne('https://cdn.example.com/x.json').request;
    expect(external.headers.has('Authorization')).toBe(false);
    expect(external.headers.has('X-Requested-With')).toBe(false);
  });

  it('shares one refresh between concurrent callers', () => {
    const results: string[] = [];
    auth.refresh().subscribe((r) => results.push(r.accessToken));
    auth.refresh().subscribe((r) => results.push(r.accessToken));

    backend.expectOne('/api/v1/auth/refresh').flush(authResponse('access-2'));
    expect(results).toEqual(['access-2', 'access-2']);
  });

  it('refreshes once on a 401 and retries the original request with the new token', () => {
    auth.login({ email: 'a@b.co', password: 'x' }).subscribe();
    backend.expectOne('/api/v1/auth/login').flush(authResponse('stale'));

    let body: unknown;
    http.get('/api/v1/account/me').subscribe((b) => (body = b));
    backend.expectOne('/api/v1/account/me').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/v1/auth/refresh').flush(authResponse('fresh'));

    const retry = backend.expectOne('/api/v1/account/me');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer fresh');
    retry.flush(profile);
    expect(body).toEqual(profile);
  });

  it('signs the user out and redirects to sign in when the refresh also fails', () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    auth.login({ email: 'a@b.co', password: 'x' }).subscribe();
    backend.expectOne('/api/v1/auth/login').flush(authResponse('stale'));

    let failed = false;
    http.get('/api/v1/account/me').subscribe({ error: () => (failed = true) });
    backend.expectOne('/api/v1/account/me').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/v1/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(failed).toBe(true);
    expect(auth.isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/auth/login'], expect.objectContaining({ queryParams: expect.objectContaining({ reason: 'session-expired' }) }));
  });

  it('does not clear a session established while refresh was in flight', async () => {
    const ready = auth.ensureInitialized();
    const refresh = backend.expectOne('/api/v1/auth/refresh');
    auth.login({ email: 'a@b.co', password: 'x' }).subscribe();
    backend.expectOne('/api/v1/auth/login').flush(authResponse('fresh'));
    refresh.flush(null, { status: 401, statusText: 'Unauthorized' });
    await ready;
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.accessToken).toBe('fresh');
  });

  it('does not attempt a refresh for anonymous 401s', async () => {
    const ready = auth.ensureInitialized();
    backend.expectOne('/api/v1/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });
    await ready;
    expect(auth.status()).toBe('anonymous');

    let status = 0;
    http.get('/api/v1/account/me').subscribe({ error: (e: { status: number }) => (status = e.status) });
    const me = backend.expectOne('/api/v1/account/me');
    expect(me.request.context.get(SKIP_AUTH_REFRESH)).toBeFalsy();
    me.flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectNone('/api/v1/auth/refresh');
    expect(status).toBe(401);
  });

  it('attempts silent refresh on first load even without a readable hint cookie', async () => {
    const ready = auth.ensureInitialized();
    backend.expectOne('/api/v1/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });
    await ready;
    expect(auth.status()).toBe('anonymous');
  });

  it('does not call refresh again after an explicit anonymous session', async () => {
    const ready = auth.ensureInitialized();
    backend.expectOne('/api/v1/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });
    await ready;
    await auth.ensureInitialized();
    backend.verify();
    expect(auth.status()).toBe('anonymous');
  });

  it('restores the session from the refresh cookie when the hint cookie is present', async () => {
    TestBed.inject(DOCUMENT).cookie = 'jp_has_session=1; path=/';
    const ready = auth.ensureInitialized();
    backend.expectOne('/api/v1/auth/refresh').flush(authResponse('restored'));
    await ready;
    expect(auth.status()).toBe('authenticated');
  });

  it('clears the local session even if the logout call fails', () => {
    auth.login({ email: 'a@b.co', password: 'x' }).subscribe();
    backend.expectOne('/api/v1/auth/login').flush(authResponse('access-1'));

    auth.logout().subscribe();
    backend.expectOne('/api/v1/auth/logout').flush(null, { status: 500, statusText: 'Server Error' });
    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.accessToken).toBeNull();
  });
});

describe('safeReturnUrl', () => {
  it.each([
    ['/account', '/account'],
    ['/account?tab=orders', '/account?tab=orders'],
    ['https://evil.example', '/'],
    ['//evil.example', '/'],
    ['/\\evil.example', '/'],
    ['/auth/login', '/'],
    [null, '/'],
  ])('maps %s to %s', (input, expected) => {
    expect(safeReturnUrl(input)).toBe(expected);
  });
});
