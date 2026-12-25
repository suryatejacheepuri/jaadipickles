import { ChangeDetectionStrategy, Component, effect, ElementRef, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiProblem, toApiProblem } from '../../core/api/api';
import { UserProfile } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { safeReturnUrl } from '../../core/auth/auth.guards';
import { SeoService } from '../../core/seo/seo.service';
import { applyServerFieldErrors, invalidFieldFocuser } from '../../shared/forms/form-helpers';
import { Button } from '../../shared/ui/button';
import { Alert } from '../../shared/ui/feedback';
import { Field, Input, PasswordToggle } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { PasswordStrength } from '../../shared/ui/password-strength';
import {
  controlError,
  emailAddress,
  fullName,
  indianMobile,
  matchingFields,
  normalizeIndianMobile,
  strongPassword,
} from '../../shared/validation/validators';

type SignupField = 'fullName' | 'email' | 'mobileNumber' | 'password' | 'confirmPassword';

@Component({
  selector: 'jp-signup-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Button, Alert, Field, Input, PasswordToggle, PasswordStrength, Icon],
  template: `
    @if (createdUser(); as user) {
      <section class="success" aria-live="polite">
        <span class="success__badge"><jp-icon name="check" [size]="28" [strokeWidth]="2" /></span>
        <p class="jp-eyebrow">Account created</p>
        <h1 tabindex="-1" #successHeading>Welcome to Jaadi, {{ user.fullName.split(' ')[0] }}.</h1>
        <p>
          You're signed in. We've sent a verification link to <strong>{{ user.email }}</strong> &mdash; confirm it whenever
          you're ready.
        </p>
        <div class="success__actions">
          <button jpButton size="lg" type="button" (click)="continue()">Continue <jp-icon name="arrow-right" [size]="18" /></button>
          <a jpButton variant="secondary" size="lg" routerLink="/account">View my account</a>
        </div>
      </section>
    } @else {
      <div class="intro">
        <p class="jp-eyebrow">Join Jaadi Pickles</p>
        <h1>Create your account</h1>
        <p>It takes less than a minute.</p>
      </div>

      <form class="form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (problem(); as p) {
          <jp-alert [tone]="p.status === 429 ? 'warning' : 'danger'">{{ p.title }}</jp-alert>
        }

        <jp-field label="Full name" [error]="error('fullName', 'Full name')">
          <input jpInput formControlName="fullName" type="text" autocomplete="name" autocapitalize="words" maxlength="100" />
        </jp-field>

        <jp-field label="Email address" [error]="error('email', 'Email')" hint="We'll send your order updates here.">
          <input jpInput formControlName="email" type="email" autocomplete="email" inputmode="email" autocapitalize="off" spellcheck="false" />
        </jp-field>

        <jp-field label="Mobile number" [error]="error('mobileNumber', 'Mobile number')" hint="Used for delivery updates." hasPrefix>
          <span jpPrefix>+91</span>
          <input jpInput formControlName="mobileNumber" type="tel" autocomplete="tel-national" inputmode="numeric" maxlength="14" />
        </jp-field>

        <jp-field label="Password" [error]="error('password', 'Password')">
          <input jpInput #pw formControlName="password" type="password" autocomplete="new-password" maxlength="128" />
          <button jpSuffix [jpPasswordToggle]="pw"></button>
          <jp-password-strength jpFieldFooter compact [password]="passwordValue() ?? ''" />
        </jp-field>

        <jp-field label="Confirm password" [error]="error('confirmPassword', 'Password confirmation')">
          <input jpInput #cpw formControlName="confirmPassword" type="password" autocomplete="new-password" maxlength="128" />
          <button jpSuffix [jpPasswordToggle]="cpw"></button>
        </jp-field>

        <button jpButton type="submit" size="lg" block class="form__submit" [loading]="submitting()">
          {{ submitting() ? 'Creating your account…' : 'Create account' }}
        </button>
      </form>

      <p class="switch">Already have an account? <a routerLink="/auth/login" [queryParams]="returnQuery">Sign in</a></p>
    }
  `,
  styleUrl: './auth-form.scss',
})
export class SignupPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly focusFirstInvalid = invalidFieldFocuser();
  private readonly route = inject(ActivatedRoute);

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      fullName: ['', [Validators.required, Validators.maxLength(100), fullName]],
      email: ['', [Validators.required, Validators.maxLength(254), emailAddress]],
      mobileNumber: ['', [Validators.required, indianMobile]],
      password: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: matchingFields('password', 'confirmPassword') },
  );

  protected readonly passwordValue = toSignal(this.form.controls.password.valueChanges, { initialValue: '' });
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);
  protected readonly createdUser = signal<UserProfile | null>(null);

  private readonly returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
  protected readonly returnQuery = this.returnUrl === '/' ? {} : { returnUrl: this.returnUrl };

  private readonly successHeading = viewChild<ElementRef<HTMLElement>>('successHeading');

  constructor() {
    effect(() => this.successHeading()?.nativeElement.focus());
    inject(SeoService).setPage({ title: 'Create account', description: 'Create your Jaadi Pickles account.', noindex: true });
  }

  protected error(name: SignupField, label: string): string | null {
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
    const value = this.form.getRawValue();
    this.auth
      .register({
        fullName: value.fullName.trim().replace(/\s+/g, ' '),
        email: value.email.trim(),
        mobileNumber: normalizeIndianMobile(value.mobileNumber) ?? value.mobileNumber,
        password: value.password,
        confirmPassword: value.confirmPassword,
      })
      .subscribe({
        next: (user) => {
          this.submitting.set(false);
          this.createdUser.set(user);
        },
        error: (err: unknown) => {
          const problem = toApiProblem(err);
          this.submitting.set(false);
          if (!applyServerFieldErrors(this.form, problem)) {
            this.problem.set(problem);
          }

          this.focusFirstInvalid();
        },
      });
  }

  protected continue(): void {
    void this.router.navigateByUrl(this.returnUrl);
  }
}
