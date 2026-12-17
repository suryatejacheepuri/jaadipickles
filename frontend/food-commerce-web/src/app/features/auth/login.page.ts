import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiProblem, toApiProblem } from '../../core/api/api';
import { AuthService } from '../../core/auth/auth.service';
import { safeReturnUrl } from '../../core/auth/auth.guards';
import { SeoService } from '../../core/seo/seo.service';
import { applyServerFieldErrors, invalidFieldFocuser } from '../../shared/forms/form-helpers';
import { Button } from '../../shared/ui/button';
import { Alert } from '../../shared/ui/feedback';
import { Field, Input, PasswordToggle } from '../../shared/ui/field';
import { controlError, emailAddress } from '../../shared/validation/validators';

@Component({
  selector: 'jp-login-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Button, Alert, Field, Input, PasswordToggle],
  template: `
    <div class="intro">
      <p class="jp-eyebrow">Welcome back</p>
      <h1>Sign in to Jaadi</h1>
      <p>Pick up right where you left off.</p>
    </div>

    <form class="form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
      @if (sessionExpired && !problem()) {
        <jp-alert tone="info" heading="Your session has ended">Please sign in again to continue.</jp-alert>
      }
      @if (problem(); as p) {
        <jp-alert [tone]="p.status === 423 || p.status === 429 ? 'warning' : 'danger'">{{ p.title }}</jp-alert>
      }

      <jp-field label="Email address" [error]="error('email', 'Email')">
        <input jpInput formControlName="email" type="email" autocomplete="email" inputmode="email" autocapitalize="off" spellcheck="false" />
      </jp-field>

      <jp-field label="Password" [error]="error('password', 'Password')">
        <a jpFieldAction class="form__aside" routerLink="/auth/forgot-password">Forgot password?</a>
        <input jpInput #pw formControlName="password" type="password" autocomplete="current-password" />
        <button jpSuffix [jpPasswordToggle]="pw"></button>
      </jp-field>

      <button jpButton type="submit" size="lg" block class="form__submit" [loading]="submitting()">
        {{ submitting() ? 'Signing in…' : 'Sign in' }}
      </button>
    </form>

    <p class="switch">New to Jaadi Pickles? <a routerLink="/auth/signup" [queryParams]="returnQuery">Create an account</a></p>
  `,
  styleUrl: './auth-form.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly focusFirstInvalid = invalidFieldFocuser();
  private readonly route = inject(ActivatedRoute);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, emailAddress]],
    password: ['', [Validators.required]],
  });
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);

  private readonly returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
  protected readonly returnQuery = this.returnUrl === '/' ? {} : { returnUrl: this.returnUrl };
  protected readonly sessionExpired = this.route.snapshot.queryParamMap.get('reason') === 'session-expired';

  constructor() {
    inject(SeoService).setPage({ title: 'Sign in', description: 'Sign in to your Jaadi Pickles account.', noindex: true });
  }

  protected error(name: 'email' | 'password', label: string): string | null {
    return controlError(this.form.controls[name], label, this.submitted());
  }

  protected submit(): void {
    if (this.submitting()) {
      return;
    }

    this.submitted.set(true);
    this.problem.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    this.submitting.set(true);
    const { email, password } = this.form.getRawValue();
    this.auth.login({ email: email.trim(), password }).subscribe({
      next: () => void this.router.navigateByUrl(this.returnUrl),
      error: (err: unknown) => {
        const problem = toApiProblem(err);
        this.submitting.set(false);
        if (!applyServerFieldErrors(this.form, problem)) {
          this.problem.set(problem);
        }

        this.form.controls.password.reset('');
        this.submitted.set(false);
        this.focusFirstInvalid();
      },
    });
  }
}
