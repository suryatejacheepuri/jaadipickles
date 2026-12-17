import { HttpErrorResponse } from '@angular/common/http';
import { InjectionToken } from '@angular/core';

/**
 * Base URL of the versioned API. Relative in the browser (same-origin via reverse proxy, which keeps
 * the refresh cookie first-party); overridden with an absolute internal URL during SSR.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '/api/v1',
});

/** Header the API requires on cookie-authenticated endpoints (anti-CSRF). */
export const CSRF_HEADER = { name: 'X-Requested-With', value: 'JaadiPickles' } as const;

/** RFC 9457 problem response as returned by the API. */
export interface ApiProblem {
  readonly status: number;
  readonly title: string;
  readonly code: string | null;
  readonly fieldErrors: Readonly<Record<string, string[]>>;
  readonly traceId: string | null;
}

export function toApiProblem(error: unknown): ApiProblem {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return {
        status: 0,
        title: 'We could not reach Jaadi Pickles. Please check your internet connection and try again.',
        code: 'network_error',
        fieldErrors: {},
        traceId: null,
      };
    }

    const body = (error.error ?? {}) as Partial<{ title: string; code: string; errors: Record<string, string[]>; traceId: string }>;
    return {
      status: error.status,
      title: body.title ?? defaultTitle(error.status),
      code: body.code ?? null,
      fieldErrors: body.errors ?? {},
      traceId: body.traceId ?? null,
    };
  }

  return { status: -1, title: 'Something went wrong. Please try again.', code: null, fieldErrors: {}, traceId: null };
}

function defaultTitle(status: number): string {
  if (status === 429) return 'Too many attempts. Please wait a moment and try again.';
  if (status >= 500) return 'Our kitchen is having a moment. Please try again shortly.';
  return 'Something went wrong. Please try again.';
}
