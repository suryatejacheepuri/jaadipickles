import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormGroup, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AdminStaffListItem, AdminStaffService } from '../../core/admin/admin-staff.service';
import { toApiProblem } from '../../core/api/api';
import { applyServerFieldErrors, invalidFieldFocuser } from '../../shared/forms/form-helpers';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input, PasswordToggle } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';
import { controlError, indianMobile, strongPassword } from '../../shared/validation/validators';

@Component({
  selector: 'jp-admin-staff',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, DatePipe, Button, Field, Input, PasswordToggle, Skeleton, ErrorState, Alert],
  template: `
    <header>
      <p class="jp-eyebrow">Team</p>
      <h1 class="jp-h1">Staff</h1>
      <p class="jp-lead">Onboard counter staff with mobile sign-in for the offline stall.</p>
    </header>

  @if (loadError()) {
      <jp-error-state heading="Could not load staff" (retry)="load()" />
    } @else {
      <section class="staff-grid">
        <div>
          <h2 class="jp-h3">Add staff</h2>
          @if (formProblem(); as p) {
            <jp-alert tone="danger">{{ p.title }}</jp-alert>
          }
          <form class="staff-form" [formGroup]="form" (ngSubmit)="create()" novalidate>
            <jp-field label="Full name" [error]="fieldError('fullName', 'Name')">
              <input jpInput formControlName="fullName" autocomplete="name" />
            </jp-field>
            <jp-field label="Mobile number" [error]="fieldError('mobileNumber', 'Mobile')">
              <input jpInput formControlName="mobileNumber" inputmode="tel" autocomplete="tel" placeholder="10-digit mobile" />
            </jp-field>
            <jp-field label="Password" [error]="fieldError('password', 'Password')">
              <input jpInput #pw formControlName="password" type="password" autocomplete="new-password" />
              <button jpSuffix [jpPasswordToggle]="pw"></button>
            </jp-field>
            <jp-field label="Confirm password" [error]="fieldError('confirmPassword', 'Confirm password')">
              <input jpInput formControlName="confirmPassword" type="password" autocomplete="new-password" />
            </jp-field>
            <button jpButton type="submit" [loading]="saving()">Create staff account</button>
          </form>
        </div>

        <div>
          <h2 class="jp-h3">Active roster</h2>
          @if (loading()) {
            <jp-skeleton height="200px" width="100%" />
          } @else {
            <table class="admin-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Mobile</th>
                  <th>Status</th>
                  <th>Last sign-in</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (s of staff(); track s.id) {
                  <tr>
                    <td>{{ s.fullName }}</td>
                    <td>{{ s.mobileNumber }}</td>
                    <td>{{ s.status }}</td>
                    <td>{{ s.lastLoginAtUtc ? (s.lastLoginAtUtc | date: 'short') : '—' }}</td>
                    <td>
                      @if (s.status === 'Active') {
                        <button jpButton type="button" variant="ghost" size="sm" (click)="suspend(s)">Suspend</button>
                      } @else {
                        <button jpButton type="button" variant="ghost" size="sm" (click)="reactivate(s)">Reactivate</button>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </div>
      </section>
    }
  `,
  styles: `
    .staff-grid {
      display: grid;
      gap: var(--space-8);
      grid-template-columns: 1fr;
    }

    @media (min-width: 900px) {
      .staff-grid {
        grid-template-columns: minmax(280px, 380px) 1fr;
      }
    }

    .staff-form {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      margin-top: var(--space-4);
    }
  `,
})
export class AdminStaffPage implements OnInit {
  private readonly api = inject(AdminStaffService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly focusFirstInvalid = invalidFieldFocuser();

  protected readonly loading = signal(true);
  protected readonly loadError = signal(false);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly staff = signal<readonly AdminStaffListItem[]>([]);
  protected readonly formProblem = signal<{ title: string } | null>(null);

  protected readonly form = this.fb.group(
    {
      fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
      mobileNumber: ['', [Validators.required, indianMobile]],
      password: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', [Validators.required]],
    },
    {
      validators: (g) => {
        const group = g as FormGroup;
        return group.controls['password'].value === group.controls['confirmPassword'].value
          ? null
          : { passwordMismatch: true };
      },
    },
  );

  ngOnInit(): void {
    void this.load();
  }

  protected fieldError(name: keyof typeof this.form.controls, label: string): string | null {
    return controlError(this.form.controls[name], label, this.submitted());
  }

  protected async load(): Promise<void> {
    this.loading.set(true);
    this.loadError.set(false);
    try {
      this.staff.set(await this.api.list());
    } catch {
      this.loadError.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  protected async create(): Promise<void> {
    this.submitted.set(true);
    this.formProblem.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    this.saving.set(true);
    try {
      const row = await this.api.create(this.form.getRawValue());
      this.staff.update((list) => [...list, row].sort((a, b) => a.fullName.localeCompare(b.fullName)));
      this.form.reset();
      this.submitted.set(false);
      this.toast.show('Staff account created. They can sign in on the main Sign in page.');
    } catch (err) {
      const problem = toApiProblem(err);
      if (!applyServerFieldErrors(this.form, problem)) {
        this.formProblem.set({ title: problem.title });
      }
    } finally {
      this.saving.set(false);
    }
  }

  protected async suspend(member: AdminStaffListItem): Promise<void> {
    const updated = await this.api.suspend(member.id);
    this.patchMember(updated);
  }

  protected async reactivate(member: AdminStaffListItem): Promise<void> {
    const updated = await this.api.reactivate(member.id);
    this.patchMember(updated);
  }

  private patchMember(updated: AdminStaffListItem): void {
    this.staff.update((list) => list.map((s) => (s.id === updated.id ? updated : s)));
  }
}