import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AdminBanner, UpsertAdminBannerRequest } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { CatalogImage } from '../../shared/ui/catalog-image';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';

type BannerPlacement = 'HomeHero' | 'HomePromo';

@Component({
  selector: 'jp-admin-banners',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Field, Input, Button, Skeleton, ErrorState, Alert, CatalogImage, Icon],
  template: `
    <h1 class="jp-h1">Banners</h1>
    <p class="jp-small jp-muted">Hero carousel uses <strong>Home hero</strong> placement; promo tiles use <strong>Home promo</strong>.</p>
    @if (loading()) {
      <jp-skeleton height="200px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load banners" (retry)="load()" />
    } @else {
      <table class="admin-table admin-banners__table" data-testid="admin-banners">
        <thead>
          <tr>
            <th>Preview</th>
            <th>Placement</th>
            <th>Order</th>
            <th>Active</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (b of sortedItems(); track b.id) {
            <tr>
              <td>
                <jp-catalog-image class="admin-banners__thumb" [src]="b.desktopImageUrl" [alt]="b.altText" [width]="96" [height]="54" />
              </td>
              <td>{{ placementLabel(b.placement) }}</td>
              <td>
                @if (editingId() === b.id) {
                  <input
                    class="admin-banners__order-input"
                    type="number"
                    min="1"
                    [value]="editOrder()"
                    (input)="editOrder.set(+($any($event.target).value || 1))"
                  />
                } @else {
                  {{ b.displayOrder }}
                }
              </td>
              <td>{{ b.isActive ? 'Yes' : 'No' }}</td>
              <td>
                <div class="admin-row-actions admin-banners__row-actions">
                  @if (canWriteCatalog() && editingId() === b.id) {
                    <button jpButton type="button" size="sm" [loading]="saving()" (click)="saveEdit(b)">Save</button>
                    <button jpButton type="button" size="sm" variant="ghost" (click)="cancelEdit()">Cancel</button>
                  } @else if (canWriteCatalog()) {
                    <button
                      type="button"
                      class="admin-icon-btn"
                      aria-label="Edit banner"
                      (click)="startEdit(b)"
                    >
                      <jp-icon name="pencil" [size]="18" />
                    </button>
                    <button
                      type="button"
                      class="admin-icon-btn admin-icon-btn--danger"
                      aria-label="Delete banner"
                      [disabled]="deletingId() === b.id"
                      (click)="remove(b)"
                    >
                      <jp-icon name="trash-2" [size]="18" />
                    </button>
                  }
                </div>
              </td>
            </tr>
            @if (editingId() === b.id) {
              <tr class="admin-banners__edit-row">
                <td colspan="5">
                  <form class="admin-form admin-banners__edit-form" [formGroup]="editForm" (ngSubmit)="saveEdit(b)">
                    <jp-field label="Button label">
                      <input jpInput formControlName="callToActionText" placeholder="Shop now" />
                    </jp-field>
                    <jp-field label="Link URL"><input jpInput formControlName="linkUrl" /></jp-field>
                    <jp-field label="Image">
                      <input jpInput formControlName="desktopImageUrl" />
                      <input type="file" accept="image/jpeg,image/png,image/webp" (change)="onEditFile($event)" />
                    </jp-field>
                    <jp-field label="Alt text"><input jpInput formControlName="altText" /></jp-field>
                    <jp-field label="Placement">
                      <select jpInput formControlName="placement">
                        <option value="HomeHero">Home hero (carousel)</option>
                        <option value="HomePromo">Home promo (tiles)</option>
                      </select>
                    </jp-field>
                    <label class="jp-small admin-banners__active">
                      <input type="checkbox" formControlName="isActive" />
                      Active
                    </label>
                  </form>
                </td>
              </tr>
            }
          }
        </tbody>
      </table>

      @if (canWriteCatalog()) {
      <h2 class="jp-h2 admin-banners__add-title">Add banner</h2>
      <form class="admin-form" [formGroup]="form" (ngSubmit)="submit()">
        <jp-field label="Placement">
          <select jpInput formControlName="placement">
            <option value="HomeHero">Home hero (carousel)</option>
            <option value="HomePromo">Home promo (tiles)</option>
          </select>
        </jp-field>
        <jp-field label="Display order"><input jpInput type="number" min="1" formControlName="displayOrder" /></jp-field>
        <jp-field label="Button label"><input jpInput formControlName="callToActionText" placeholder="Shop now" /></jp-field>
        <jp-field label="Link URL"><input jpInput formControlName="linkUrl" /></jp-field>
        <jp-field label="Image">
          <input jpInput formControlName="desktopImageUrl" placeholder="Upload or paste URL" />
          <input type="file" accept="image/jpeg,image/png,image/webp" (change)="onCreateFile($event)" />
        </jp-field>
        <jp-field label="Alt text"><input jpInput formControlName="altText" /></jp-field>
        <jp-field label="Title (admin only)">
          <input jpInput formControlName="title" placeholder="Internal label" />
        </jp-field>
        @if (formError()) {
          <jp-alert tone="danger" [heading]="formError()!" />
        }
        <button jpButton type="submit" [loading]="saving()">Create banner</button>
      </form>
      }
    }
  `,
  styles: `
    .admin-banners__table {
      margin-top: var(--jp-space-6);
    }
    .admin-banners__thumb {
      width: 96px;
      height: 54px;
      border-radius: var(--jp-radius-sm);
    }
    .admin-banners__row-actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--jp-space-2);
      justify-content: flex-end;
    }
    .admin-banners__order-input {
      width: 4.5rem;
      padding: 0.35rem 0.5rem;
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-sm);
      font: inherit;
    }
    .admin-banners__edit-row td {
      background: var(--jp-color-bg-subtle);
      padding-bottom: var(--jp-space-6);
    }
    .admin-banners__edit-form {
      max-width: 32rem;
    }
    .admin-banners__active {
      display: flex;
      align-items: center;
      gap: var(--jp-space-2);
    }
    .admin-banners__add-title {
      margin-top: var(--jp-space-10);
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminBannersPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  readonly canWriteCatalog = this.auth.canWriteCatalog;

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly items = signal<readonly AdminBanner[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly editOrder = signal(1);
  readonly deletingId = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    placement: ['HomeHero' as BannerPlacement, Validators.required],
    displayOrder: [1, Validators.required],
    title: ['Banner', Validators.required],
    callToActionText: ['Shop now'],
    desktopImageUrl: ['', Validators.required],
    linkUrl: ['/shop'],
    altText: ['', Validators.required],
  });

  readonly editForm = this.fb.nonNullable.group({
    placement: ['HomeHero' as BannerPlacement, Validators.required],
    callToActionText: ['Shop now'],
    desktopImageUrl: ['', Validators.required],
    linkUrl: ['/shop'],
    altText: ['', Validators.required],
    isActive: [true],
  });

  ngOnInit(): void {
    this.load();
  }

  sortedItems(): readonly AdminBanner[] {
    return [...this.items()].sort((a, b) => a.displayOrder - b.displayOrder || a.title.localeCompare(b.title));
  }

  placementLabel(placement: string): string {
    return placement === 'HomeHero' ? 'Home hero' : placement === 'HomePromo' ? 'Home promo' : placement;
  }

  load(): void {
    this.loading.set(true);
    this.admin.listBanners().subscribe({
      next: (list) => {
        this.items.set(list);
        this.form.patchValue({ displayOrder: list.length + 1 });
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }

  onCreateFile(event: Event): void {
    this.uploadToForm(event, this.form);
  }

  onEditFile(event: Event): void {
    this.uploadToForm(event, this.editForm);
  }

  private uploadToForm(event: Event, form: typeof this.form | typeof this.editForm): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) {
      return;
    }
    this.admin.uploadCatalogImage(file).subscribe({
      next: (r) => {
        form.patchValue({ desktopImageUrl: r.blobName?.trim() || r.url });
        if (!form.controls.altText.value) {
          form.patchValue({ altText: file.name.replace(/\.[^.]+$/, '') });
        }
        this.toast.success('Image uploaded');
      },
      error: () => this.toast.error('Upload failed — check blob storage'),
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }
    const v = this.form.getRawValue();
    this.persist('create', null, this.toRequest(v));
  }

  startEdit(banner: AdminBanner): void {
    this.editingId.set(banner.id);
    this.editOrder.set(banner.displayOrder);
    this.editForm.patchValue({
      placement: banner.placement as BannerPlacement,
      callToActionText: banner.callToActionText ?? 'Shop now',
      desktopImageUrl: banner.desktopImageUrl,
      linkUrl: banner.linkUrl ?? '/shop',
      altText: banner.altText,
      isActive: banner.isActive,
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  saveEdit(banner: AdminBanner): void {
    if (this.editForm.invalid) {
      return;
    }
    const v = this.editForm.getRawValue();
    this.persist('update', banner.id, {
      ...this.toRequest({
        placement: v.placement,
        displayOrder: this.editOrder(),
        title: banner.title,
        callToActionText: v.callToActionText,
        desktopImageUrl: v.desktopImageUrl,
        linkUrl: v.linkUrl,
        altText: v.altText,
      }),
      isActive: v.isActive,
    });
  }

  remove(banner: AdminBanner): void {
    if (!globalThis.confirm(`Delete banner "${banner.title}"?`)) {
      return;
    }
    this.deletingId.set(banner.id);
    this.admin.deleteBanner(banner.id).subscribe({
      next: () => {
        this.toast.success('Banner deleted');
        this.deletingId.set(null);
        if (this.editingId() === banner.id) {
          this.cancelEdit();
        }
        this.load();
      },
      error: () => {
        this.toast.error('Could not delete banner');
        this.deletingId.set(null);
      },
    });
  }

  private persist(mode: 'create' | 'update', id: string | null, body: UpsertAdminBannerRequest): void {
    this.saving.set(true);
    this.formError.set(null);
    const req =
      mode === 'create'
        ? this.admin.createBanner(body)
        : this.admin.updateBanner(id!, body);
    req.subscribe({
      next: () => {
        this.toast.success(mode === 'create' ? 'Banner created' : 'Banner updated');
        this.saving.set(false);
        if (mode === 'create') {
          this.form.reset({
            placement: 'HomeHero',
            displayOrder: this.items().length + 1,
            title: 'Banner',
            callToActionText: 'Shop now',
            linkUrl: '/shop',
          });
        } else {
          this.cancelEdit();
        }
        this.load();
      },
      error: (err) => {
        this.formError.set(err?.error?.title ?? 'Could not save banner');
        this.saving.set(false);
      },
    });
  }

  private toRequest(v: {
    placement: BannerPlacement;
    displayOrder: number;
    title: string;
    callToActionText?: string | null;
    desktopImageUrl: string;
    linkUrl?: string | null;
    altText: string;
    isActive?: boolean;
  }): UpsertAdminBannerRequest {
    return {
      placement: v.placement,
      title: v.title.trim(),
      subtitle: null,
      callToActionText: v.callToActionText?.trim() || 'Shop now',
      linkUrl: v.linkUrl?.trim() || '/shop',
      desktopImageUrl: v.desktopImageUrl.trim(),
      mobileImageUrl: null,
      altText: v.altText.trim(),
      categoryId: null,
      displayOrder: v.displayOrder,
      startsAtUtc: null,
      endsAtUtc: null,
      isActive: v.isActive ?? true,
    };
  }
}