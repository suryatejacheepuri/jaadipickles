import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminCategoryListItem } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';

@Component({
  selector: 'jp-admin-categories',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Field, Input, Button, Skeleton, ErrorState, Alert],
  template: `
    <h1 class="jp-h1">Categories</h1>
    @if (loading()) {
      <jp-skeleton height="240px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load categories" (retry)="load()" />
    } @else {
      <table class="admin-table" data-testid="admin-categories">
        <thead><tr><th>Name</th><th>Slug</th><th>Order</th><th>Visible</th><th></th></tr></thead>
        <tbody>
          @for (c of items(); track c.id) {
            <tr>
              <td>{{ c.name }}</td>
              <td>{{ c.slug }}</td>
              <td>{{ c.displayOrder }}</td>
              <td>{{ c.isVisible ? 'Yes' : 'No' }}</td>
              <td>
                <a jpButton variant="ghost" size="sm" [routerLink]="['/admin/categories', c.id]">{{
                  canWriteCatalog() ? 'Edit' : 'View'
                }}</a>
                @if (canWriteCatalog() && c.isActive) {
                  <button jpButton type="button" variant="ghost" size="sm" (click)="deactivate(c)">Deactivate</button>
                }
              </td>
            </tr>
          }
        </tbody>
      </table>
      @if (canWriteCatalog()) {
      <h2 class="jp-h2" style="margin-top: var(--jp-space-10)">Add category</h2>
      <form class="admin-form" [formGroup]="form" (ngSubmit)="submit()">
        <jp-field label="Name"><input jpInput formControlName="name" /></jp-field>
        <jp-field label="Slug (optional)"><input jpInput formControlName="slug" /></jp-field>
        @if (formError()) {
          <jp-alert tone="danger" [heading]="formError()!" />
        }
        <button jpButton type="submit" [loading]="saving()">Create category</button>
      </form>
      }
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminCategoriesPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  readonly canWriteCatalog = this.auth.canWriteCatalog;

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly items = signal<readonly AdminCategoryListItem[]>([]);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    slug: [''],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.admin.listCategories().subscribe({
      next: (list) => {
        this.items.set(list);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }
    this.saving.set(true);
    const v = this.form.getRawValue();
    this.admin
      .createCategory({
        name: v.name,
        slug: v.slug || null,
        displayOrder: this.items().length + 1,
        isActive: true,
        isVisible: true,
        showInNavigation: true,
      })
      .subscribe({
        next: () => {
          this.toast.success('Category created');
          this.form.reset();
          this.saving.set(false);
          this.load();
        },
        error: (err) => {
          this.formError.set(err?.error?.title ?? 'Could not create category');
          this.saving.set(false);
        },
      });
  }

  deactivate(c: AdminCategoryListItem): void {
    this.admin.deactivateCategory(c.id).subscribe({
      next: () => {
        this.toast.success('Category deactivated');
        this.load();
      },
      error: () => this.toast.error('Could not deactivate — remove products first'),
    });
  }
}