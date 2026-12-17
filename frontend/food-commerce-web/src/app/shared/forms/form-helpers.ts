import { afterNextRender, ElementRef, inject, Injector } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { ApiProblem } from '../../core/api/api';

/**
 * Copies server field errors onto matching controls (as `{ server: message }`). Angular clears
 * them automatically on the next value change. Returns true when at least one field matched.
 */
export function applyServerFieldErrors(form: FormGroup, problem: ApiProblem): boolean {
  let matched = false;
  for (const [field, messages] of Object.entries(problem.fieldErrors)) {
    const control = form.get(field);
    if (control && messages.length) {
      control.setErrors({ ...(control.errors ?? {}), server: messages[0] });
      control.markAsTouched();
      matched = true;
    }
  }

  return matched;
}

/**
 * Returns a function that moves focus to the first invalid control, so keyboard and screen-reader
 * users land on the problem. Focus waits for the next render because `aria-invalid` is only
 * updated by change detection. Must be called in an injection context.
 */
export function invalidFieldFocuser(): () => void {
  const host = inject<ElementRef<HTMLElement>>(ElementRef);
  const injector = inject(Injector);
  return () =>
    afterNextRender(() => host.nativeElement.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(), { injector });
}
