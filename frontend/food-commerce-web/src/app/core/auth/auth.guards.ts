import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Client-side convenience only: the API enforces authorization on every request. */
export const authGuard: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.ensureInitialized();

  return auth.isAuthenticated() ? true : router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
};

/** Keeps signed-in users away from sign-in / sign-up screens. */
export const guestGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.ensureInitialized();

  if (!auth.isAuthenticated()) {
    return true;
  }

  const roles = auth.user()?.roles ?? [];
  if (roles.includes('Staff')) {
    return router.createUrlTree(['/staff/counter']);
  }

  return router.createUrlTree(['/']);
};

export const roleGuard =
  (...roles: string[]): CanActivateFn =>
  async (_route, state) => {
    const auth = inject(AuthService);
    const router = inject(Router);
    await auth.ensureInitialized();

    if (!auth.isAuthenticated()) {
      return router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
    }

    return roles.some((r) => auth.user()?.roles.includes(r)) ? true : router.createUrlTree(['/']);
  };

/** Legacy `/staff/login` → shared sign-in with counter return URL. */
export const staffLoginRedirectGuard: CanActivateFn = () => {
  const router = inject(Router);
  return router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: '/staff/counter' } });
};

function canUseStaffCounter(roles: readonly string[]): boolean {
  return roles.includes('Staff') || roles.includes('Admin');
}

export const staffGuard: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.ensureInitialized();

  if (!auth.isAuthenticated()) {
    return router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
  }

  return canUseStaffCounter(auth.user()?.roles ?? []) ? true : router.createUrlTree(['/']);
};

/** Only allows same-site relative return URLs, preventing open redirects. */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\') || value.startsWith('/auth')) {
    return '/';
  }

  return value;
}
