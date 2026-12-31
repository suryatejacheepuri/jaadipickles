import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AdminCategoryDetail } from '../../core/admin/admin.models';
import { galleryToCategoryImages, toUpsertCategoryRequest } from '../../core/admin/admin-category-upsert';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';
import { AdminGalleryImage, AdminImageGallery } from './admin-image-gallery';

@Component({
  selector: 'jp-admin-category-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Skeleton, ErrorState, Alert, AdminImageGallery, Icon],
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

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly deactivating = signal(false);
  readonly saveError = signal<string | null>(null);
  readonly category = signal<AdminCategoryDetail | null>(null);
  readonly gallery = signal<readonly AdminGalleryImage[]>([]);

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
        this.category.set(cat);
        this.gallery.set(
          cat.images.map((i) => ({
            url: i.url,
            altText: i.altText,
            displayOrder: i.displayOrder,
            isPrimary: i.isPrimary,
            isBanner: i.isBanner,
          })),
        );
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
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
        `Delete category “${cat.name}”? Archive or remove all products in this category first.`,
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
        this.toast.error('Could not delete — archive products in this category first');
        this.deactivating.set(false);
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
        this.category.set(updated);
        this.gallery.set(
          updated.images.map((i) => ({
            url: i.url,
            altText: i.altText,
            displayOrder: i.displayOrder,
            isPrimary: i.isPrimary,
            isBanner: i.isBanner,
          })),
        );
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