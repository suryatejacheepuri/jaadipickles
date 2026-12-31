import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminCategoryListItem } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';

@Component({
  selector: 'jp-admin-categories',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Field, Input, Button, Skeleton, ErrorState, Alert, Icon],
  template: `
    <h1 class="jp-h1">Categories</h1>
    @if (loading()) {
      <jp-skeleton height="240px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load categories" (retry)="load()" />
    } @else {
      <table class="admin-table" data-testid="admin-categories">
        <thead><tr><th>Name</th><th>Slug</th><th>Order</th><th>Visible</th><th>Actions</th></tr></thead>
        <tbody>
          @for (c of items(); track c.id) {
            <tr>
              <td>{{ c.name }}</td>
              <td>{{ c.slug }}</td>
              <td>{{ c.displayOrder }}</td>
              <td>{{ c.isVisible ? 'Yes' : 'No' }}</td>
              <td>
                <div class="admin-row-actions" [attr.data-testid]="'admin-category-actions-' + c.id">
                  <a
                    class="admin-icon-btn"
                    [routerLink]="['/admin/categories', c.id]"
                    [attr.data-testid]="'admin-category-edit-' + c.id"
                    [attr.aria-label]="canWriteCatalog() ? 'Edit ' + c.name : 'View ' + c.name"
                  >
                    <jp-icon name="pencil" [size]="18" />
                  </a>
                  @if (canWriteCatalog() && c.isActive) {
                    <button
                      type="button"
                      class="admin-icon-btn admin-icon-btn--danger"
                      [attr.data-testid]="'admin-category-delete-' + c.id"
                      [attr.aria-label]="'Delete category ' + c.name"
                      [disabled]="deactivatingId() === c.id"
                      (click)="deactivate(c)"
                    >
                      <jp-icon name="trash-2" [size]="18" />
                    </button>
                  }
                </div>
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
  readonly deactivatingId = signal<string | null>(null);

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
    if (
      !globalThis.confirm(
        `Delete category “${c.name}”? Archive or remove all products in this category first.`,
      )
    ) {
      return;
    }

    this.deactivatingId.set(c.id);
    this.admin.deactivateCategory(c.id).subscribe({
      next: () => {
        this.toast.success('Category deleted');
        this.deactivatingId.set(null);
        this.load();
      },
      error: () => {
        this.toast.error('Could not delete — archive products in this category first');
        this.deactivatingId.set(null);
      },
    });
  }
}