import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { ProductDetail, ProductVariantDetail } from '../../core/catalog/catalog.models';
import { sortVariantsByPackSize } from '../../core/catalog/sort-variants';
import { CatalogService } from '../../core/catalog/catalog.service';
import { CartService } from '../../core/cart/cart.service';
import { CommerceRealtimeService } from '../../core/realtime/commerce-realtime.service';
import { SITE_BASE_URL } from '../../core/seo/site-url';
import { SeoService } from '../../core/seo/seo.service';
import { productStructuredData } from '../../core/seo/structured-data';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { CatalogImage } from '../../shared/ui/catalog-image';

type State = 'loading' | 'ready' | 'error';

@Component({
  selector: 'jp-product-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, CatalogImage, ErrorState, Skeleton, Alert],
  template: `
    <div class="jp-container product">
      @switch (state()) {
        @case ('loading') {
          <jp-skeleton width="100%" height="420px" />
        }
        @case ('error') {
          <jp-error-state heading="Product unavailable" description="This product may have been removed or is not published yet." (retry)="reload()" />
        }
        @case ('ready') {
          @if (product(); as p) {
            <nav class="jp-small jp-muted product__crumb" aria-label="Breadcrumb">
              <a routerLink="/shop">Shop</a>
              <span aria-hidden="true"> · </span>
              <a [routerLink]="['/categories', p.categorySlug]">{{ p.categoryName }}</a>
            </nav>
            <div class="product__layout" data-testid="product-detail">
              <div class="product__gallery">
                @if (primaryImage(); as img) {
                  <jp-catalog-image
                    class="product__primary-image"
                    [src]="img.url"
                    [width]="800"
                    [height]="800"
                    priority
                  />
                } @else {
                  <jp-catalog-image
                    class="product__primary-image"
                    [src]="''"
                    [width]="800"
                    [height]="800"
                    priority
                  />
                }
              </div>
              <div>
                <p class="jp-eyebrow jp-muted">{{ p.categoryName }}</p>
                <h1 class="jp-h1">{{ p.name }}</h1>
                @if (p.shortDescription) {
                  <p class="jp-lead">{{ p.shortDescription }}</p>
                }
                <ul class="product__meta">
                  @if (p.isBestseller) {
                    <li class="product__badge">Bestseller</li>
                  }
                  @if (p.isNewArrival) {
                    <li class="product__badge">New</li>
                  }
                </ul>
                @if (selectedVariant(); as v) {
                  <p class="product__price" data-testid="product-price">
                    {{ formatPrice(v) }}
                    @if (comparePrice(v); as cmp) {
                      <span class="product__compare">{{ cmp }}</span>
                    }
                  </p>
                  @if (!effectiveInStock(v)) {
                    <jp-alert tone="warning" heading="Out of stock" />
                  }
                }
                @if (p.variants.length > 1) {
                  <div class="product__variants" role="list" aria-label="Pack sizes">
                    @for (v of packVariants(p.variants); track v.id) {
                      <button
                        type="button"
                        class="variant-pill"
                        [class.variant-pill--active]="selectedVariant()?.id === v.id"
                        [class.variant-pill--oos]="!effectiveInStock(v)"
                        (click)="selectVariant(v)"
                        [attr.data-testid]="'variant-' + v.sku"
                        [attr.aria-pressed]="selectedVariant()?.id === v.id"
                      >
                        {{ v.name }}
                        @if (!effectiveInStock(v)) {
                          <span class="variant-pill__oos jp-small"> · Out of stock</span>
                        }
                      </button>
                    }
                  </div>
                }
                @if (cartNote()) {
                  <jp-alert tone="info" [heading]="cartNote()!" />
                }
                <p style="margin-top: var(--jp-space-6)">
                  <button
                    jpButton
                    type="button"
                    (click)="addToCart()"
                    [disabled]="!selectedVariant() || (selectedVariant() && !effectiveInStock(selectedVariant()!)) || adding()"
                  >
                    {{ adding() ? 'Adding…' : 'Add to cart' }}
                  </button>
                </p>
                @if (p.description) {
                  <p style="margin-top: var(--jp-space-8)">{{ p.description }}</p>
                }
                @if (p.attributes.length) {
                  <dl class="product__attrs">
                    @for (a of p.attributes; track a.code) {
                      <div class="product__attr">
                        <dt>{{ a.name }}</dt>
                        <dd>{{ a.value }}{{ a.unit ? ' ' + a.unit : '' }}</dd>
                      </div>
                    }
                  </dl>
                }
              </div>
            </div>
          }
        }
      }
    </div>
  `,
  styleUrl: './product.page.scss',
})
export class ProductPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly catalog = inject(CatalogService);
  private readonly cart = inject(CartService);
  private readonly realtime = inject(CommerceRealtimeService);
  private readonly seo = inject(SeoService);
  private readonly siteBase = inject(SITE_BASE_URL);
  private readonly destroyRef = inject(DestroyRef);

  readonly state = signal<State>('loading');
  readonly product = signal<ProductDetail | null>(null);
  readonly selectedVariantId = signal<string | null>(null);
  readonly cartNote = signal<string | null>(null);
  readonly adding = signal(false);

  protected packVariants(variants: readonly ProductVariantDetail[]): readonly ProductVariantDetail[] {
    return sortVariantsByPackSize(variants);
  }

  readonly selectedVariant = computed(() => {
    const p = this.product();
    const id = this.selectedVariantId();
    if (!p) {
      return null;
    }
    const base = p.variants.find((v) => v.id === id) ?? p.variants.find((v) => v.isDefault) ?? p.variants[0] ?? null;
    if (!base) {
      return null;
    }

    const live = this.realtime.livePrices()[base.id];
    if (!live) {
      return base;
    }

    return { ...base, effectivePrice: live.effectivePrice, priceVersion: live.priceVersion };
  });

  readonly primaryImage = computed(() => {
    const p = this.product();
    if (!p?.images.length) {
      return null;
    }
    return p.images.find((i) => i.isPrimary) ?? p.images[0];
  });

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          this.state.set('loading');
          return this.catalog.getProduct(params.get('slug') ?? '');
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (detail) => {
          this.product.set(detail);
          const def = detail.variants.find((v) => v.isDefault) ?? detail.variants[0];
          this.selectedVariantId.set(def?.id ?? null);
          this.state.set('ready');
          const description =
            detail.seoDescription ?? detail.shortDescription ?? detail.description ?? detail.name;
          const image = detail.images.find((i) => i.isPrimary) ?? detail.images[0];
          this.seo.setPage({
            title: detail.seoTitle ?? detail.name,
            description,
            canonicalPath: `/products/${detail.slug}`,
            ogType: 'product',
            ogImage: image?.url,
            ogImageAlt: image?.altText ?? detail.name,
          });
          this.seo.setBreadcrumbList([
            { name: 'Home', path: '/' },
            { name: 'Shop', path: '/shop' },
            { name: detail.categoryName, path: `/categories/${detail.categorySlug}` },
            { name: detail.name, path: `/products/${detail.slug}` },
          ]);
          const variant = def;
          if (variant) {
            this.seo.setJsonLd(
              'product',
              productStructuredData(this.siteBase, {
                name: detail.name,
                description,
                slug: detail.slug,
                imageUrl: image?.url,
                sku: variant.sku,
                price: variant.effectivePrice,
                currency: variant.currency,
                inStock: variant.inStock,
                categoryName: detail.categoryName,
              }),
            );
          }
        },
        error: () => this.state.set('error'),
      });
  }

  reload(): void {
    const slug = this.route.snapshot.paramMap.get('slug');
    if (!slug) {
      return;
    }
    this.state.set('loading');
    this.catalog.getProduct(slug).subscribe({
      next: (detail) => {
        this.product.set(detail);
        this.state.set('ready');
      },
      error: () => this.state.set('error'),
    });
  }

  selectVariant(variant: ProductVariantDetail): void {
    this.selectedVariantId.set(variant.id);
  }

  protected effectiveInStock(variant: ProductVariantDetail): boolean {
    return this.realtime.inStockForVariant(variant.id, variant.inStock);
  }

  formatPrice(v: ProductVariantDetail): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: v.currency }).format(v.effectivePrice);
  }

  comparePrice(v: ProductVariantDetail): string | null {
    if (v.discountPrice != null && v.discountPrice < v.sellingPrice) {
      return new Intl.NumberFormat('en-IN', { style: 'currency', currency: v.currency }).format(v.sellingPrice);
    }
    return null;
  }

  async addToCart(): Promise<void> {
    const variant = this.selectedVariant();
    if (!variant) {
      return;
    }

    this.adding.set(true);
    this.cartNote.set(null);
    try {
      await this.cart.addVariant(variant.id, 1);
      this.cartNote.set('Added to your bag.');
    } catch {
      this.cartNote.set('Could not add to bag. Please try again.');
    } finally {
      this.adding.set(false);
    }
  }
}