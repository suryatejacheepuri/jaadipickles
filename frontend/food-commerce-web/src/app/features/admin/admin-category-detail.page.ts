import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AdminCategoryDetail } from '../../core/admin/admin.models';
import { galleryToCategoryImages, toUpsertCategoryRequest } from '../../core/admin/admin-category-upsert';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';
import { AdminGalleryImage, AdminImageGallery } from './admin-image-gallery';

@Component({
  selector: 'jp-admin-category-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    ReactiveFormsModule,
    Button,
    Skeleton,
    ErrorState,
    Alert,
    AdminImageGallery,
    Icon,
    Field,
    Input,
  ],
  template: `
    <p class="jp-small"><a routerLink="/admin/categories">← Categories</a></p>
    @if (loading()) {
      <jp-skeleton height="320px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load category" (retry)="load()" />
    } @else if (category(); as cat) {
      <header class="admin-detail-head">
        <div>
          <h1 class="jp-h1">{{ cat.name }}</h1>
          <p class="jp-small jp-muted">Slug: {{ cat.slug }}</p>
        </div>
        @if (canWriteCatalog() && cat.isActive) {
          <button
            type="button"
            class="admin-icon-btn admin-icon-btn--danger"
            data-testid="admin-category-delete"
            aria-label="Delete category"
            [disabled]="deactivating()"
            (click)="deactivate()"
          >
            <jp-icon name="trash-2" [size]="18" />
          </button>
        }
      </header>

      <h2 class="jp-h2">Details</h2>
      <form class="admin-form" [formGroup]="form" (ngSubmit)="saveDetails()">
        <jp-field label="Name">
          <input jpInput formControlName="name" [readonly]="!canWriteCatalog()" />
        </jp-field>
        <jp-field label="Slug">
          <input jpInput formControlName="slug" [readonly]="!canWriteCatalog()" />
        </jp-field>
        <jp-field label="Description">
          <textarea jpInput formControlName="description" rows="3" [readonly]="!canWriteCatalog()"></textarea>
        </jp-field>
        <jp-field label="Display order">
          <input jpInput type="number" formControlName="displayOrder" [readonly]="!canWriteCatalog()" />
        </jp-field>
        <label class="jp-small admin-form__check">
          <input type="checkbox" formControlName="isVisible" [disabled]="!canWriteCatalog()" />
          Visible on storefront
        </label>
        <label class="jp-small admin-form__check">
          <input type="checkbox" formControlName="showInNavigation" [disabled]="!canWriteCatalog()" />
          Show in navigation
        </label>
        @if (detailsError()) {
          <jp-alert tone="danger" [heading]="detailsError()!" />
        }
        @if (canWriteCatalog()) {
          <button jpButton type="submit" [loading]="savingDetails()">Save details</button>
        }
      </form>

      <h2 class="jp-h2">Images</h2>
      <jp-admin-image-gallery
        [images]="gallery()"
        [showBannerFlag]="true"
        [readonly]="!canWriteCatalog()"
        (imagesChange)="onGalleryChange($event)"
      />
      @if (saveError()) {
        <jp-alert tone="danger" [heading]="saveError()!" />
      }
      @if (canWriteCatalog()) {
        <button jpButton type="button" [loading]="saving()" (click)="saveImages()">Save images</button>
      }
    }
  `,
  styles: `
    .admin-form__check {
      display: flex;
      align-items: center;
      gap: var(--jp-space-2);
      min-height: 2.75rem;
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminCategoryDetailPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly auth = inject(AuthService);
  readonly canWriteCatalog = this.auth.canWriteCatalog;
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly savingDetails = signal(false);
  readonly deactivating = signal(false);
  readonly saveError = signal<string | null>(null);
  readonly detailsError = signal<string | null>(null);
  readonly category = signal<AdminCategoryDetail | null>(null);
  readonly gallery = signal<readonly AdminGalleryImage[]>([]);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    slug: ['', Validators.required],
    description: [''],
    displayOrder: [0, Validators.required],
    isVisible: [true],
    showInNavigation: [true],
  });

  private categoryId: string | null = null;

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.categoryId = params.get('categoryId');
      if (this.categoryId) {
        this.load();
      }
    });
  }

  load(): void {
    if (!this.categoryId) {
      return;
    }
    this.loading.set(true);
    this.admin.getCategory(this.categoryId).subscribe({
      next: (cat) => {
        this.applyCategory(cat);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }

  private applyCategory(cat: AdminCategoryDetail): void {
    this.category.set(cat);
    this.form.patchValue({
      name: cat.name,
      slug: cat.slug,
      description: cat.description ?? '',
      displayOrder: cat.displayOrder,
      isVisible: cat.isVisible,
      showInNavigation: cat.showInNavigation,
    });
    this.gallery.set(
      cat.images.map((i) => ({
        url: i.url,
        altText: i.altText,
        displayOrder: i.displayOrder,
        isPrimary: i.isPrimary,
        isBanner: i.isBanner,
      })),
    );
  }

  onGalleryChange(images: readonly AdminGalleryImage[]): void {
    this.gallery.set(images);
  }

  deactivate(): void {
    const cat = this.category();
    if (!cat) {
      return;
    }
    if (
      !globalThis.confirm(
        `Delete category “${cat.name}”? Archive active products in this category first.`,
      )
    ) {
      return;
    }

    this.deactivating.set(true);
    this.admin.deactivateCategory(cat.id).subscribe({
      next: () => {
        this.toast.success('Category deleted');
        void this.router.navigate(['/admin/categories']);
      },
      error: () => {
        this.toast.error('Could not delete — archive active products in this category first');
        this.deactivating.set(false);
      },
    });
  }

  saveDetails(): void {
    const cat = this.category();
    if (!cat || this.form.invalid) {
      return;
    }
    const v = this.form.getRawValue();
    this.savingDetails.set(true);
    this.detailsError.set(null);
    const body = toUpsertCategoryRequest(cat, {
      name: v.name,
      slug: v.slug,
      description: v.description || null,
      displayOrder: v.displayOrder,
      isVisible: v.isVisible,
      showInNavigation: v.showInNavigation,
    });
    this.admin.updateCategory(cat.id, body).subscribe({
      next: (updated) => {
        this.applyCategory(updated);
        this.toast.success('Category updated');
        this.savingDetails.set(false);
      },
      error: (err) => {
        this.detailsError.set(err?.error?.title ?? 'Save failed');
        this.savingDetails.set(false);
      },
    });
  }

  saveImages(): void {
    const cat = this.category();
    if (!cat) {
      return;
    }
    this.saving.set(true);
    this.saveError.set(null);
    const body = toUpsertCategoryRequest(cat, { images: galleryToCategoryImages(this.gallery()) });
    this.admin.updateCategory(cat.id, body).subscribe({
      next: (updated) => {
        this.applyCategory(updated);
        this.toast.success('Category images saved');
        this.saving.set(false);
      },
      error: (err) => {
        this.saveError.set(err?.error?.title ?? 'Save failed');
        this.saving.set(false);
      },
    });
  }
}