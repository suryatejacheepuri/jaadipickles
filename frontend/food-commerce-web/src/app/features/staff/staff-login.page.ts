import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiProblem, toApiProblem } from '../../core/api/api';
import { AuthService } from '../../core/auth/auth.service';
import { SeoService } from '../../core/seo/seo.service';
import { applyServerFieldErrors, invalidFieldFocuser } from '../../shared/forms/form-helpers';
import { Button } from '../../shared/ui/button';
import { Alert } from '../../shared/ui/feedback';
import { Field, Input, PasswordToggle } from '../../shared/ui/field';
import { controlError, emailOrIndianMobile } from '../../shared/validation/validators';

@Component({
  selector: 'jp-staff-login-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Button, Alert, Field, Input, PasswordToggle],
  template: `
    <div class="staff-auth">
      <p class="jp-eyebrow">Offline counter</p>
      <h1>Staff sign in</h1>
      <p>Use the mobile number and password from your admin.</p>

      <form class="form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (problem(); as p) {
          <jp-alert tone="danger">{{ p.title }}</jp-alert>
        }
        <jp-field label="Email or mobile" [error]="error('mobile', 'Email or mobile')">
          <input jpInput formControlName="mobile" inputmode="text" autocomplete="username" placeholder="Email or 10-digit mobile" />
        </jp-field>
        <jp-field label="Password" [error]="error('password', 'Password')">
          <input jpInput #pw formControlName="password" type="password" autocomplete="current-password" />
          <button jpSuffix [jpPasswordToggle]="pw"></button>
        </jp-field>
        <button jpButton type="submit" size="lg" block [loading]="submitting()">Sign in</button>
      </form>
      <p class="jp-small jp-muted"><a routerLink="/">← Back to storefront</a></p>
    </div>
  `,
  styles: `
    .staff-auth {
      max-width: 28rem;
      margin: var(--space-10) auto;
      padding: var(--space-6);
    }

    .form {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      margin-top: var(--space-6);
    }
  `,
})
export class StaffLoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly focusFirstInvalid = invalidFieldFocuser();

  protected readonly form = inject(NonNullableFormBuilder).group({
    mobile: ['', [Validators.required, emailOrIndianMobile]],
    password: ['', [Validators.required]],
  });
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);

  constructor() {
    inject(SeoService).setPage({ title: 'Staff sign in', noindex: true });
  }

  protected error(name: 'mobile' | 'password', label: string): string | null {
    return controlError(this.form.controls[name], label, this.submitted());
  }

  protected submit(): void {
    this.submitted.set(true);
    this.problem.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const { mobile, password } = this.form.getRawValue();
    this.submitting.set(true);
    this.auth.login({ email: mobile.trim(), password }).subscribe({
      next: () => {
        const roles = this.auth.user()?.roles ?? [];
        void this.router.navigateByUrl(roles.includes('Staff') || roles.includes('Admin') ? '/staff/counter' : '/');
      },
      error: (err: unknown) => {
        const problem = toApiProblem(err);
        this.submitting.set(false);
        if (!applyServerFieldErrors(this.form, problem)) {
          this.problem.set(problem);
        }
        this.form.controls.password.reset('');
        this.submitted.set(false);
      },
    });
  }
}