import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { API_BASE_URL, CSRF_HEADER } from '../api/api';
import { AuthService, SKIP_AUTH_REFRESH } from './auth.service';

/**
 * For API requests: attaches the anti-CSRF header and the in-memory bearer token. On a 401 it
 * refreshes once (single-flight) and retries; if that fails the session has expired, so the user
 * is sent to sign in with a return URL.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const apiBase = inject(API_BASE_URL);
  if (!req.url.startsWith(apiBase)) {
    return next(req);
  }

  const auth = inject(AuthService);
  const router = inject(Router);

  const withAuth = (request: HttpRequest<unknown>) => {
    const token = auth.accessToken;
    return request.clone({
      setHeaders: {
        [CSRF_HEADER.name]: CSRF_HEADER.value,
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
    });
  };

  return next(withAuth(req)).pipe(
    catchError((error: unknown) => {
      const isUnauthorized =
        error instanceof HttpErrorResponse && error.status === 401 && !req.context.get(SKIP_AUTH_REFRESH);
      if (!isUnauthorized) {
        return throwError(() => error);
      }

      const refreshThenRetry = () =>
        auth.refresh().pipe(
          switchMap(() => next(withAuth(req))),
          catchError((refreshError: unknown) => {
            auth.clearSession();
            void router.navigate(['/auth/login'], {
              queryParams: { returnUrl: router.url, reason: 'session-expired' },
            });
            return throwError(() => refreshError);
          }),
        );

      if (auth.accessToken) {
        return refreshThenRetry();
      }

      // Access token may still be restoring after F5; wait for init then retry once.
      if (auth.status() === 'unknown') {
        return from(auth.ensureInitialized()).pipe(
          switchMap(() => (auth.accessToken ? next(withAuth(req)) : throwError(() => error))),
        );
      }

      return throwError(() => error);
    }),
  );
};
