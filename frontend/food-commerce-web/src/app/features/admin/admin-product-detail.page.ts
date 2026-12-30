import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AdminProductDetail } from '../../core/admin/admin.models';
import { toUpsertProductRequest } from '../../core/admin/admin-product-upsert';
import { AdminService } from '../../core/admin/admin.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';
import { AdminGalleryImage, AdminImageGallery } from './admin-image-gallery';
import { hasStandardJarSizes, standardJarVariants } from './admin-jar-variants';

@Component({
  selector: 'jp-admin-product-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Field, Input, Button, Skeleton, ErrorState, Alert, AdminImageGallery],
  template: `
    <p class="jp-small"><a routerLink="/admin/products">← Products</a></p>
    @if (loading()) {
      <jp-skeleton height="320px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load product" (retry)="load()" />
    } @else if (product(); as p) {
      <section data-testid="admin-product-detail">
        <header class="admin-product-detail__header">
          <div>
            <p class="jp-eyebrow">Product</p>
            <h1 class="jp-h1">{{ p.name }}</h1>
            <p class="jp-small jp-muted">Status: <strong data-testid="admin-product-status">{{ p.status }}</strong> · {{ p.slug }}</p>
          </div>
          <div class="admin-product-detail__actions">
            @if (p.status !== 'Published') {
              <button jpButton type="button" variant="secondary" [loading]="busy()" (click)="setStatus('Published')" data-testid="admin-product-publish">
                Publish
              </button>
            }
            @if (p.status === 'Published') {
              <button jpButton type="button" variant="secondary" [loading]="busy()" (click)="setStatus('Unpublished')" data-testid="admin-product-unpublish">
                Unpublish
              </button>
            }
            <button jpButton type="button" variant="ghost" [loading]="archiving()" (click)="archive()" data-testid="admin-product-archive">
              Archive
            </button>
            <a
              jpButton
              variant="secondary"
              [routerLink]="['/admin/pricing']"
              [queryParams]="{ productId: p.id }"
              data-testid="admin-product-pricing-link"
              >Pricing &amp; inventory</a
            >
          </div>
        </header>

        <form class="admin-product-detail__form" [formGroup]="form" (ngSubmit)="saveDetails()">
          <jp-field label="Name"><input jpInput formControlName="name" /></jp-field>
          <jp-field label="Short description"><textarea jpInput rows="3" formControlName="shortDescription"></textarea></jp-field>
          @if (formError()) {
            <jp-alert tone="danger" [heading]="formError()!" />
          }
          <button jpButton type="submit" [loading]="saving()">Save details</button>
        </form>

        <h2 class="jp-h2">Images</h2>
        <jp-admin-image-gallery [images]="gallery()" (imagesChange)="onGalleryChange($event)" />
        <div class="admin-section-actions">
          <button jpButton type="button" variant="secondary" [loading]="savingImages()" (click)="saveImages()">Save images</button>
        </div>

        <h2 class="jp-h2">Variants</h2>
        @if (!hasJarSizes(p)) {
          <p class="jp-small jp-muted">Offer standard jar sizes for customers to choose at checkout.</p>
          <button
            jpButton
            type="button"
            variant="secondary"
            [loading]="addingJarSizes()"
            (click)="addJarSizes()"
            data-testid="admin-product-add-jar-sizes"
          >
            Add jar sizes (250–1000 g)
          </button>
        }
        <table class="admin-table" data-testid="admin-product-variants">
          <thead><tr><th>SKU</th><th>Name</th><th>Active</th><th></th></tr></thead>
          <tbody>
            @for (v of p.variants; track v.id) {
              <tr>
                <td>{{ v.sku }}</td>
                <td>{{ v.name }}</td>
                <td>{{ v.isActive ? 'Yes' : 'No' }}</td>
                <td>
                  <a [routerLink]="['/admin/pricing']" [queryParams]="{ productId: p.id }">{{ v.sku }}</a>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </section>
    }
  `,
  styleUrl: './admin-product-detail.scss',
})
export class AdminProductDetailPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly busy = signal(false);
  readonly archiving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly savingImages = signal(false);
  readonly addingJarSizes = signal(false);
  readonly product = signal<AdminProductDetail | null>(null);
  readonly gallery = signal<readonly AdminGalleryImage[]>([]);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    shortDescription: [''],
  });

  private productId: string | null = null;

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.productId = params.get('productId');
      if (this.productId) {
        this.load();
      }
    });
  }

  load(): void {
    if (!this.productId) {
      return;
    }
    this.loading.set(true);
    this.error.set(false);
    this.admin.getProduct(this.productId).subscribe({
      next: (p) => {
        this.product.set(p);
        this.gallery.set(
          p.images.map((i) => ({
            url: i.url,
            altText: i.altText,
            displayOrder: i.displayOrder,
            isPrimary: i.isPrimary,
          })),
        );
        this.form.patchValue({ name: p.name, shortDescription: p.shortDescription ?? '' });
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

  saveImages(): void {
    const p = this.product();
    if (!p) {
      return;
    }
    this.savingImages.set(true);
    const images = this.gallery().map((img, index) => {
      const existing = p.images.find((i) => i.url === img.url);
      return {
        id: existing?.id ?? null,
        url: img.url,
        altText: img.altText,
        width: existing?.width ?? 800,
        height: existing?.height ?? 800,
        displayOrder: index,
        isPrimary: img.isPrimary,
        variantId: existing?.variantId ?? null,
      };
    });
    this.admin.updateProduct(p.id, toUpsertProductRequest(p, { images })).subscribe({
      next: (updated) => {
        this.product.set(updated);
        this.gallery.set(
          updated.images.map((i) => ({
            url: i.url,
            altText: i.altText,
            displayOrder: i.displayOrder,
            isPrimary: i.isPrimary,
          })),
        );
        this.toast.success('Product images saved');
        this.savingImages.set(false);
      },
      error: (err) => {
        this.toast.error(err?.error?.title ?? 'Image save failed');
        this.savingImages.set(false);
      },
    });
  }

  saveDetails(): void {
    const p = this.product();
    if (!p || this.form.invalid) {
      return;
    }
    const v = this.form.getRawValue();
    this.saving.set(true);
    this.formError.set(null);
    const body = toUpsertProductRequest(p, {
      name: v.name.trim(),
      shortDescription: v.shortDescription.trim() || null,
    });
    this.admin.updateProduct(p.id, body).subscribe({
      next: (updated) => {
        this.product.set(updated);
        this.toast.success('Product saved');
        this.saving.set(false);
      },
      error: (err) => {
        this.formError.set(err?.error?.title ?? 'Save failed');
        this.saving.set(false);
      },
    });
  }

  setStatus(status: string): void {
    const p = this.product();
    if (!p) {
      return;
    }
    this.busy.set(true);
    this.admin.updateProduct(p.id, toUpsertProductRequest(p, { status })).subscribe({
      next: (updated) => {
        this.product.set(updated);
        this.toast.success(status === 'Published' ? 'Product published' : 'Product unpublished');
        this.busy.set(false);
      },
      error: (err) => {
        this.toast.error(err?.error?.title ?? 'Status update failed');
        this.busy.set(false);
      },
    });
  }

  hasJarSizes(p: AdminProductDetail): boolean {
    return hasStandardJarSizes(p.variants.map((v) => v.sku));
  }

  addJarSizes(): void {
    const p = this.product();
    if (!p || this.hasJarSizes(p)) {
      return;
    }

    const defaultVariant = p.variants.find((v) => v.isDefault) ?? p.variants[0];
    const price = defaultVariant?.sellingPrice ?? 199;
    const skuPrefix = (defaultVariant?.sku ?? p.slug).replace(/-(250|300|500|1000)G$/i, '');
    const drafts = standardJarVariants(skuPrefix, price);
    const mapDraft = (draft: (typeof drafts)[number]) => ({
      id: null as string | null,
      ...draft,
      inventory: {
        quantityOnHand: 0,
        quantityReserved: 0,
        lowStockThreshold: 5,
        trackInventory: true,
        rowVersion: '',
      },
    });
    const newVariants = drafts.map(mapDraft);
    const replaceDefault = p.variants.length === 1 && defaultVariant?.name === 'Default';
    const variants = replaceDefault
      ? newVariants
      : [
          ...p.variants,
          ...newVariants.filter((nv) => !p.variants.some((v) => v.sku.toUpperCase() === nv.sku.toUpperCase())),
        ];

    this.addingJarSizes.set(true);
    this.admin
      .updateProduct(
        p.id,
        toUpsertProductRequest(p, {
          variants,
        }),
      )
      .subscribe({
        next: (updated) => {
          this.product.set(updated);
          this.toast.success('Jar sizes added');
          this.addingJarSizes.set(false);
        },
        error: (err) => {
          this.toast.error(err?.error?.title ?? 'Could not add jar sizes');
          this.addingJarSizes.set(false);
        },
      });
  }

  archive(): void {
    const p = this.product();
    if (!p) {
      return;
    }
    this.archiving.set(true);
    this.admin.archiveProduct(p.id).subscribe({
      next: () => {
        this.toast.success('Product archived');
        void this.router.navigate(['/admin/products']);
      },
      error: (err) => {
        this.toast.error(err?.error?.title ?? 'Archive failed');
        this.archiving.set(false);
      },
    });
  }
}