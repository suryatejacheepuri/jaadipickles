import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AdminProductDetail } from '../../core/admin/admin.models';
import { toUpsertProductRequest } from '../../core/admin/admin-product-upsert';
import { AdminService } from '../../core/admin/admin.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';
import { AdminGalleryImage, AdminImageGallery } from './admin-image-gallery';
import {
  ensureExactlyOneDefault,
  mapAdminVariantToUpsert,
  STANDARD_PACK_GRAMS,
  variantFromGrams,
  withPackSizeDisplayOrder,
  type VariantUpsert,
} from '../../core/admin/admin-product-variants';
import { sortVariantsByPackSize } from '../../core/catalog/sort-variants';
import { defaultVariantInventory } from '../../core/admin/default-variant-inventory';
import { hasStandardJarSizes, standardJarVariants } from './admin-jar-variants';

@Component({
  selector: 'jp-admin-product-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Field, Input, Button, Skeleton, ErrorState, Alert, AdminImageGallery, Icon],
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
            @if (canWriteCatalog()) {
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
            <button
              type="button"
              class="admin-icon-btn admin-icon-btn--danger"
              [disabled]="archiving()"
              [attr.aria-label]="'Delete product ' + p.name"
              data-testid="admin-product-archive"
              (click)="archive()"
            >
              <jp-icon name="trash-2" [size]="18" />
            </button>
            }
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
          <jp-field label="Name"><input jpInput formControlName="name" [readOnly]="!canWriteCatalog()" /></jp-field>
          <jp-field label="Short description"><textarea jpInput rows="3" formControlName="shortDescription" [readOnly]="!canWriteCatalog()"></textarea></jp-field>
          @if (formError()) {
            <jp-alert tone="danger" [heading]="formError()!" />
          }
          @if (canWriteCatalog()) {
            <button jpButton type="submit" [loading]="saving()">Save details</button>
          }
        </form>

        <h2 class="jp-h2">Images</h2>
        <jp-admin-image-gallery
          [images]="gallery()"
          [readonly]="!canWriteCatalog()"
          (imagesChange)="onGalleryChange($event)"
        />
        @if (canWriteCatalog()) {
        <div class="admin-section-actions">
          <button jpButton type="button" variant="secondary" [loading]="savingImages()" (click)="saveImages()">Save images</button>
        </div>
        }

        <h2 class="jp-h2">Variants</h2>
        <p class="jp-small jp-muted">
          Configure pack sizes (grams) and prices. Shoppers pick a variant on the product page; the price updates with their selection.
        </p>
        @if (canWriteCatalog()) {
        <div class="admin-variant-presets">
          <span class="jp-small jp-muted">Quick add:</span>
          @for (grams of standardGrams; track grams) {
            <button jpButton type="button" variant="ghost" size="sm" (click)="addPresetGrams(grams)">{{ grams }} g</button>
          }
          @if (!hasJarSizes(p)) {
            <button
              jpButton
              type="button"
              variant="secondary"
              size="sm"
              [loading]="addingJarSizes()"
              (click)="addJarSizes()"
              data-testid="admin-product-add-jar-sizes"
            >
              Add full set (200–1000 g)
            </button>
          }
        </div>
        <div class="admin-variant-add">
          <jp-field label="Grams">
            <input jpInput type="number" min="50" step="50" [value]="newGrams()" (input)="onNewGrams($event)" />
          </jp-field>
          <jp-field label="Selling price (₹)">
            <input jpInput type="number" min="1" step="1" [value]="newVariantPrice()" (input)="onNewVariantPrice($event)" />
          </jp-field>
          <button jpButton type="button" variant="secondary" size="sm" (click)="addCustomVariant()">Add variant</button>
        </div>
        }
        <table class="admin-table" data-testid="admin-product-variants">
          <thead>
            <tr>
              <th>Pack</th>
              <th>SKU</th>
              <th>Price (₹)</th>
              <th>On hand</th>
              <th>Track stock</th>
              <th>Default</th>
              <th>Active</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (v of variantDrafts(); track trackVariant(v); let i = $index) {
              <tr>
                <td>{{ v.name }}</td>
                <td class="jp-small jp-muted">{{ v.sku }}</td>
                <td>
                  <input
                    jpInput
                    class="admin-variant-price"
                    type="number"
                    min="0"
                    step="1"
                    [value]="v.sellingPrice"
                    [disabled]="!canWriteCatalog()"
                    (input)="patchVariantPrice(i, $event)"
                  />
                </td>
                <td>
                  <input
                    jpInput
                    class="admin-variant-qty"
                    type="number"
                    min="0"
                    step="1"
                    [value]="v.inventory?.quantityOnHand ?? 0"
                    [disabled]="!canWriteCatalog()"
                    (input)="patchVariantOnHand(i, $event)"
                  />
                </td>
                <td>
                  <input
                    type="checkbox"
                    [checked]="v.inventory?.trackInventory ?? false"
                    [disabled]="!canWriteCatalog()"
                    (change)="patchVariantTrack(i, $event)"
                  />
                </td>
                <td>
                  <input type="radio" name="default-variant" [checked]="v.isDefault" [disabled]="!canWriteCatalog()" (change)="setDefaultVariant(i)" />
                </td>
                <td>
                  <input type="checkbox" [checked]="v.isActive" [disabled]="!canWriteCatalog()" (change)="toggleVariantActive(i, $event)" />
                </td>
                <td>
                  @if (canWriteCatalog()) {
                  <button
                    jpButton
                    type="button"
                    variant="ghost"
                    size="sm"
                    [disabled]="variantDrafts().length <= 1"
                    (click)="removeVariant(i)"
                  >
                    Remove
                  </button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        @if (variantsError()) {
          <jp-alert tone="danger" [heading]="variantsError()!" />
        }
        @if (canWriteCatalog()) {
        <div class="admin-section-actions">
          <button jpButton type="button" variant="secondary" [loading]="savingVariants()" (click)="saveVariants()">Save variants</button>
        </div>
        }
      </section>
    }
  `,
  styleUrls: ['./admin-product-detail.scss', './admin-layout.scss'],
})
export class AdminProductDetailPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  readonly canWriteCatalog = this.auth.canWriteCatalog;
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
  readonly savingVariants = signal(false);
  readonly variantsError = signal<string | null>(null);
  readonly addingJarSizes = signal(false);
  readonly product = signal<AdminProductDetail | null>(null);
  readonly gallery = signal<readonly AdminGalleryImage[]>([]);
  readonly variantDrafts = signal<readonly VariantUpsert[]>([]);
  readonly newGrams = signal(500);
  readonly newVariantPrice = signal(199);
  protected readonly standardGrams = STANDARD_PACK_GRAMS;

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
        this.variantDrafts.set(withPackSizeDisplayOrder(p.variants.map(mapAdminVariantToUpsert)));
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

  trackVariant(v: VariantUpsert): string {
    return v.id ?? v.sku;
  }

  onNewGrams(event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    if (Number.isFinite(value) && value > 0) {
      this.newGrams.set(value);
    }
  }

  onNewVariantPrice(event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    if (Number.isFinite(value) && value >= 0) {
      this.newVariantPrice.set(value);
    }
  }

  private skuPrefix(p: AdminProductDetail): string {
    const defaultVariant = p.variants.find((v) => v.isDefault) ?? p.variants[0];
    return (defaultVariant?.sku ?? p.slug).replace(/-(200|250|300|500|1000)G$/i, '');
  }

  addPresetGrams(grams: number): void {
    const p = this.product();
    if (!p) {
      return;
    }
    const price = this.newVariantPrice();
    const sku = `${this.skuPrefix(p)}-${grams}G`.toUpperCase();
    if (this.variantDrafts().some((v) => v.sku.toUpperCase() === sku)) {
      this.toast.error(`${grams} g variant already exists`);
      return;
    }
    const next = [
      ...this.variantDrafts(),
      variantFromGrams(this.skuPrefix(p), grams, price, {
        isDefault: this.variantDrafts().length === 0,
        displayOrder: this.variantDrafts().length,
      }),
    ];
    this.variantDrafts.set(ensureExactlyOneDefault(next));
  }

  addCustomVariant(): void {
    const grams = this.newGrams();
    if (!Number.isFinite(grams) || grams <= 0) {
      this.variantsError.set('Enter a valid pack size in grams.');
      return;
    }
    this.addPresetGrams(grams);
    this.variantsError.set(null);
  }

  patchVariantOnHand(index: number, event: Event): void {
    const qty = Number((event.target as HTMLInputElement).value);
    if (!Number.isFinite(qty) || qty < 0) {
      return;
    }
    this.variantDrafts.set(
      this.variantDrafts().map((v, i) =>
        i === index ? { ...v, inventory: defaultVariantInventory({ ...v.inventory, quantityOnHand: qty }) } : v,
      ),
    );
  }

  patchVariantTrack(index: number, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.variantDrafts.set(
      this.variantDrafts().map((v, i) =>
        i === index ? { ...v, inventory: defaultVariantInventory({ ...v.inventory, trackInventory: checked }) } : v,
      ),
    );
  }

  patchVariantPrice(index: number, event: Event): void {
    const price = Number((event.target as HTMLInputElement).value);
    if (!Number.isFinite(price) || price < 0) {
      return;
    }
    this.variantDrafts.set(
      this.variantDrafts().map((v, i) =>
        i === index ? { ...v, sellingPrice: price, basePrice: price } : v,
      ),
    );
  }

  setDefaultVariant(index: number): void {
    this.variantDrafts.set(
      this.variantDrafts().map((v, i) => ({ ...v, isDefault: i === index })),
    );
  }

  toggleVariantActive(index: number, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.variantDrafts.set(
      this.variantDrafts().map((v, i) => (i === index ? { ...v, isActive: checked } : v)),
    );
  }

  removeVariant(index: number): void {
    if (this.variantDrafts().length <= 1) {
      return;
    }
    const next = this.variantDrafts().filter((_, i) => i !== index);
    this.variantDrafts.set(ensureExactlyOneDefault(next));
  }

  saveVariants(): void {
    const p = this.product();
    if (!p) {
      return;
    }
    this.savingVariants.set(true);
    this.variantsError.set(null);
    const variants = withPackSizeDisplayOrder(
      this.variantDrafts().map((v) => ({
        ...v,
        inventory: v.inventory ?? defaultVariantInventory(),
      })),
    );
    this.admin.updateProduct(p.id, toUpsertProductRequest(p, { variants })).subscribe({
      next: (updated) => {
        this.product.set(updated);
        this.variantDrafts.set(withPackSizeDisplayOrder(updated.variants.map(mapAdminVariantToUpsert)));
        this.toast.success('Variants saved');
        this.savingVariants.set(false);
      },
      error: (err) => {
        const message = err?.error?.errors?.variants?.[0] ?? err?.error?.title ?? 'Variant save failed';
        this.variantsError.set(message);
        this.savingVariants.set(false);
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
    const prefix = this.skuPrefix(p);
    const drafts = standardJarVariants(prefix, price);
    const replaceDefault = p.variants.length === 1 && defaultVariant?.name === 'Default';
    let variants: VariantUpsert[];
    if (replaceDefault) {
      variants = ensureExactlyOneDefault(drafts.map((d, index) => ({ ...d, displayOrder: index })));
    } else {
      const newOnes = drafts
        .filter((nv) => !this.variantDrafts().some((v) => v.sku.toUpperCase() === nv.sku.toUpperCase()))
        .map((d) => ({ ...d, isDefault: false }));
      variants = ensureExactlyOneDefault([
        ...this.variantDrafts(),
        ...newOnes.map((v, i) => ({ ...v, displayOrder: this.variantDrafts().length + i })),
      ]);
    }

    this.addingJarSizes.set(true);
    this.variantDrafts.set(variants);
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
          this.variantDrafts.set(withPackSizeDisplayOrder(updated.variants.map(mapAdminVariantToUpsert)));
          this.toast.success('Pack sizes added');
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
    if (!globalThis.confirm(`Delete (archive) product “${p.name}”? It will be hidden from the catalog.`)) {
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