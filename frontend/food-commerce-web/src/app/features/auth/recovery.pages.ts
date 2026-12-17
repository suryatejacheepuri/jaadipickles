import { ChangeDetectionStrategy, Component, inject, OnInit, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiProblem, toApiProblem } from '../../core/api/api';
import { AuthService } from '../../core/auth/auth.service';
import { SeoService } from '../../core/seo/seo.service';
import { applyServerFieldErrors, invalidFieldFocuser } from '../../shared/forms/form-helpers';
import { Button } from '../../shared/ui/button';
import { Alert } from '../../shared/ui/feedback';
import { Field, Input, PasswordToggle } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { PasswordStrength } from '../../shared/ui/password-strength';
import { Spinner } from '../../shared/ui/spinner';
import { controlError, emailAddress, matchingFields, strongPassword } from '../../shared/validation/validators';

@Component({
  selector: 'jp-forgot-password-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Button, Alert, Field, Input, Icon],
  template: `
    @if (sentTo(); as email) {
      <section class="success" aria-live="polite">
        <span class="success__badge"><jp-icon name="mail" [size]="26" /></span>
        <h1>Check your inbox</h1>
        <p>If an account exists for <strong>{{ email }}</strong>, you'll receive a link to reset your password. It expires in 1 hour.</p>
        <div class="success__actions">
          <a jpButton variant="secondary" routerLink="/auth/login">Back to sign in</a>
        </div>
      </section>
    } @else {
      <div class="intro">
        <p class="jp-eyebrow">Account recovery</p>
        <h1>Forgot your password?</h1>
        <p>Enter the email you signed up with and we'll send you a reset link.</p>
      </div>
      <form class="form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (problem(); as p) {
          <jp-alert [tone]="p.status === 429 ? 'warning' : 'danger'">{{ p.title }}</jp-alert>
        }
        <jp-field label="Email address" [error]="error()">
          <input jpInput formControlName="email" type="email" autocomplete="email" inputmode="email" autocapitalize="off" />
        </jp-field>
        <button jpButton type="submit" size="lg" block class="form__submit" [loading]="submitting()">Send reset link</button>
      </form>
      <p class="switch">Remembered it? <a routerLink="/auth/login">Sign in</a></p>
    }
  `,
  styleUrl: './auth-form.scss',
})
export class ForgotPasswordPage {
  private readonly auth = inject(AuthService);
  private readonly focusFirstInvalid = invalidFieldFocuser();
  protected readonly form = inject(NonNullableFormBuilder).group({ email: ['', [Validators.required, emailAddress]] });
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);
  protected readonly sentTo = signal<string | null>(null);

  constructor() {
    inject(SeoService).setPage({ title: 'Reset your password', noindex: true });
  }

  protected error(): string | null {
    return controlError(this.form.controls.email, 'Email', this.submitted());
  }

  protected submit(): void {
    this.submitted.set(true);
    this.problem.set(null);
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const email = this.form.getRawValue().email.trim();
    this.submitting.set(true);
    this.auth.forgotPassword(email).subscribe({
      next: () => this.sentTo.set(email),
      error: (err: unknown) => {
        const problem = toApiProblem(err);
        this.submitting.set(false);
        if (!applyServerFieldErrors(this.form, problem)) {
          this.problem.set(problem);
        }
      },
    });
  }
}

@Component({
  selector: 'jp-reset-password-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Button, Alert, Field, Input, PasswordToggle, PasswordStrength, Icon],
  template: `
    @if (done()) {
      <section class="success" aria-live="polite">
        <span class="success__badge"><jp-icon name="check" [size]="28" [strokeWidth]="2" /></span>
        <h1>Password updated</h1>
        <p>For your security we've signed you out on all devices. Sign in with your new password.</p>
        <div class="success__actions"><a jpButton size="lg" routerLink="/auth/login">Sign in</a></div>
      </section>
    } @else if (!token) {
      <div class="intro">
        <h1>This link is incomplete</h1>
        <p>Open the reset link from your email again, or request a new one.</p>
      </div>
      <a jpButton routerLink="/auth/forgot-password">Request a new link</a>
    } @else {
      <div class="intro">
        <p class="jp-eyebrow">Account recovery</p>
        <h1>Choose a new password</h1>
      </div>
      <form class="form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (problem(); as p) {
          <jp-alert tone="danger">
            {{ p.title }}
            @if (p.code === 'auth.invalid_or_expired_token') {
              <a routerLink="/auth/forgot-password">Request a new link</a>
            }
          </jp-alert>
        }
        <jp-field label="New password" [error]="fieldError('password', 'Password')">
          <input jpInput #pw formControlName="password" type="password" autocomplete="new-password" />
          <button jpSuffix [jpPasswordToggle]="pw"></button>
          <jp-password-strength jpFieldFooter [password]="passwordValue() ?? ''" />
        </jp-field>
        <jp-field label="Confirm new password" [error]="fieldError('confirmPassword', 'Password confirmation')">
          <input jpInput #cpw formControlName="confirmPassword" type="password" autocomplete="new-password" />
          <button jpSuffix [jpPasswordToggle]="cpw"></button>
        </jp-field>
        <button jpButton type="submit" size="lg" block class="form__submit" [loading]="submitting()">Update password</button>
      </form>
    }
  `,
  styleUrl: './auth-form.scss',
})
export class ResetPasswordPage {
  private readonly auth = inject(AuthService);
  private readonly focusFirstInvalid = invalidFieldFocuser();
  protected readonly token = inject(ActivatedRoute).snapshot.queryParamMap.get('token');
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      password: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: matchingFields('password', 'confirmPassword') },
  );
  protected readonly passwordValue = toSignal(this.form.controls.password.valueChanges, { initialValue: '' });
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);
  protected readonly done = signal(false);

  constructor() {
    inject(SeoService).setPage({ title: 'Choose a new password', noindex: true });
  }

  protected fieldError(name: 'password' | 'confirmPassword', label: string): string | null {
    return controlError(this.form.controls[name], label, this.submitted());
  }

  protected submit(): void {
    this.submitted.set(true);
    this.problem.set(null);
    if (this.form.invalid || this.submitting() || !this.token) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const { password, confirmPassword } = this.form.getRawValue();
    this.submitting.set(true);
    this.auth.resetPassword(this.token, password, confirmPassword).subscribe({
      next: () => {
        this.auth.clearSession();
        this.done.set(true);
      },
      error: (err: unknown) => {
        const problem = toApiProblem(err);
        this.submitting.set(false);
        if (!applyServerFieldErrors(this.form, problem)) {
          this.problem.set(problem);
        }
      },
    });
  }
}

type VerifyState = 'verifying' | 'verified' | 'failed';

@Component({
  selector: 'jp-verify-email-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Icon, Spinner],
  template: `
    @switch (state()) {
      @case ('verifying') {
        <section class="success" aria-live="polite" aria-busy="true">
          <jp-spinner [size]="36" label="Verifying your email" />
          <h1>Verifying your email…</h1>
        </section>
      }
      @case ('verified') {
        <section class="success" aria-live="polite">
          <span class="success__badge"><jp-icon name="check" [size]="28" [strokeWidth]="2" /></span>
          <h1>Email verified</h1>
          <p>Thank you &mdash; your email address is confirmed.</p>
          <div class="success__actions"><a jpButton size="lg" routerLink="/">Continue</a></div>
        </section>
      }
      @case ('failed') {
        <section class="success" role="alert">
          <h1>We couldn't verify this link</h1>
          <p>{{ message() }}</p>
          <div class="success__actions">
            @if (auth.isAuthenticated()) {
              <button jpButton type="button" [loading]="resending()" (click)="resend()">Send a new link</button>
            } @else {
              <a jpButton routerLink="/auth/login" [queryParams]="{ returnUrl: '/account' }">Sign in to resend</a>
            }
          </div>
        </section>
      }
    }
  `,
  styleUrl: './auth-form.scss',
})
export class VerifyEmailPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly token = inject(ActivatedRoute).snapshot.queryParamMap.get('token');
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  protected readonly state = signal<VerifyState>('verifying');
  protected readonly message = signal('This link is invalid or has expired.');
  protected readonly resending = signal(false);

  constructor() {
    inject(SeoService).setPage({ title: 'Verify email', noindex: true });
  }

  ngOnInit(): void {
    // The token is single-use, so verification must never run during server rendering.
    if (!this.isBrowser) {
      return;
    }

    if (!this.token) {
      this.state.set('failed');
      return;
    }

    this.auth.verifyEmail(this.token).subscribe({
      next: () => this.state.set('verified'),
      error: (err: unknown) => {
        this.message.set(toApiProblem(err).title);
        this.state.set('failed');
      },
    });
  }

  protected resend(): void {
    this.resending.set(true);
    this.auth.resendVerification().subscribe({
      next: () => {
        this.resending.set(false);
        this.message.set('A new verification link is on its way. Please check your inbox.');
      },
      error: () => this.resending.set(false),
    });
  }
}
