import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AdminBanner } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';

@Component({
  selector: 'jp-admin-banners',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Field, Input, Button, Skeleton, ErrorState, Alert],
  template: `
    <h1 class="jp-h1">Banners</h1>
    @if (loading()) {
      <jp-skeleton height="200px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load banners" (retry)="load()" />
    } @else {
      <table class="admin-table" data-testid="admin-banners">
        <thead><tr><th>Title</th><th>Placement</th><th>Order</th><th>Active</th></tr></thead>
        <tbody>
          @for (b of items(); track b.id) {
            <tr>
              <td>{{ b.title }}</td>
              <td>{{ b.placement }}</td>
              <td>{{ b.displayOrder }}</td>
              <td>{{ b.isActive ? 'Yes' : 'No' }}</td>
            </tr>
          }
        </tbody>
      </table>
      <h2 class="jp-h2" style="margin-top: var(--jp-space-10)">Add banner</h2>
      <form [formGroup]="form" (ngSubmit)="submit()">
        <jp-field label="Title"><input jpInput formControlName="title" /></jp-field>
        <jp-field label="Desktop image">
          <input jpInput formControlName="desktopImageUrl" placeholder="Upload or paste blob URL" />
          <input type="file" accept="image/jpeg,image/png,image/webp" (change)="onBannerFile($event)" />
        </jp-field>
        <jp-field label="Link URL"><input jpInput formControlName="linkUrl" /></jp-field>
        <jp-field label="Alt text"><input jpInput formControlName="altText" /></jp-field>
        @if (formError()) {
          <jp-alert tone="danger" [heading]="formError()!" />
        }
        <button jpButton type="submit" [loading]="saving()">Create banner</button>
      </form>
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminBannersPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly items = signal<readonly AdminBanner[]>([]);

  readonly form = this.fb.nonNullable.group({
    title: ['', Validators.required],
    desktopImageUrl: ['', Validators.required],
    linkUrl: ['/shop'],
    altText: ['', Validators.required],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.admin.listBanners().subscribe({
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

  onBannerFile(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) {
      return;
    }
    this.admin.uploadCatalogImage(file).subscribe({
      next: (r) => {
        this.form.patchValue({ desktopImageUrl: r.url });
        this.toast.success('Image uploaded');
      },
      error: () => this.toast.error('Upload failed — is Azurite/Azure Blob running?'),
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }
    const v = this.form.getRawValue();
    this.saving.set(true);
    this.admin
      .createBanner({
        placement: 'HomePromo',
        title: v.title,
        desktopImageUrl: v.desktopImageUrl,
        linkUrl: v.linkUrl,
        altText: v.altText,
        displayOrder: this.items().length + 1,
        isActive: true,
      })
      .subscribe({
        next: () => {
          this.toast.success('Banner created');
          this.form.reset({ linkUrl: '/shop' });
          this.saving.set(false);
          this.load();
        },
        error: (err) => {
          this.formError.set(err?.error?.title ?? 'Could not create banner');
          this.saving.set(false);
        },
      });
  }
}