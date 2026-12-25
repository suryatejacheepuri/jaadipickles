import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { CatalogService } from '../../core/catalog/catalog.service';
import { Homepage } from '../../core/catalog/catalog.models';
import { SeoService } from '../../core/seo/seo.service';
import { CategoryCard } from '../../shared/ui/category-card';
import { ErrorState, Skeleton } from '../../shared/ui/feedback';
import { HeroCarousel } from '../../shared/ui/hero-carousel';
import { Icon } from '../../shared/ui/icon';
import { ProductRail } from '../../shared/ui/product-rail';
import { SectionHeader } from '../../shared/ui/section-header';
import { ProductCardComponent } from '../../shared/ui/product-card';
import { CatalogImage, CATALOG_IMAGE_FALLBACK } from '../../shared/ui/catalog-image';

type LoadState = 'loading' | 'ready' | 'error';

@Component({
  selector: 'jp-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, CategoryCard, HeroCarousel, ProductRail, SectionHeader, ProductCardComponent, CatalogImage, Skeleton, ErrorState],
  template: `
    @if (auth.isAuthenticated()) {
      <section class="welcome-band">
        <h1 class="jp-container welcome-band__title jp-h3">Welcome back, {{ auth.firstName() }}.</h1>
      </section>
    }

    @switch (state()) {
      @case ('loading') {
        <div class="jp-container home-skeleton">
          <jp-skeleton height="320px" radius="var(--jp-radius-lg)" />
          <jp-skeleton height="200px" />
        </div>
      }
      @case ('error') {
        <div class="jp-container section-pad">
          <jp-error-state heading="We could not load the storefront" (retry)="load()" />
        </div>
      }
      @case ('ready') {
        @if (page(); as home) {
          @if (home.heroBanners.length) {
            <jp-hero-carousel
              [slides]="home.heroBanners"
              ariaLabel="Jaadi Pickles highlights"
              [primaryHeading]="!auth.isAuthenticated()"
            />
          }

          @if (home.featuredCategories.length) {
            <section class="section-pad">
              <div class="jp-container">
                <jp-section-header
                  eyebrow="Browse"
                  title="Shop by category"
                  description="From Andhra avakaya to Chettinad podis, every jar is small-batch and honestly spiced."
                  linkUrl="/shop"
                />
                <div class="category-grid">
                  @for (category of home.featuredCategories; track category.id) {
                    <jp-category-card [category]="category" />
                  }
                </div>
              </div>
            </section>
          }

          @if (home.bestsellers.length) {
            <jp-product-rail
              eyebrow="Crowd favourites"
              title="Bestsellers"
              [products]="home.bestsellers"
              linkUrl="/shop"
              linkLabel="Shop all"
            />
          }

          @if (home.promoBanners.length) {
            <section class="promo section-pad">
              <div class="jp-container promo__grid">
                @for (banner of home.promoBanners; track banner.id) {
                  <a class="promo-card" [routerLink]="promoLink(banner.linkUrl).path" [queryParams]="promoLink(banner.linkUrl).query">
                    <jp-catalog-image
                      [src]="banner.desktopImageUrl || fallback"
                      [width]="640"
                      [height]="360"
                    />
                    <div class="promo-card__copy">
                      <h3 class="jp-h3">{{ banner.title }}</h3>
                      @if (banner.subtitle) {
                        <p class="jp-small jp-muted">{{ banner.subtitle }}</p>
                      }
                    </div>
                  </a>
                }
              </div>
            </section>
          }

          @if (home.newArrivals.length) {
            <jp-product-rail eyebrow="Fresh batches" title="New arrivals" [products]="home.newArrivals" linkUrl="/shop" />
          }

          @if (home.trending.length) {
            <jp-product-rail eyebrow="Popular now" title="Trending" [products]="home.trending" linkUrl="/shop" />
          }

          @if (home.specialOffers.length) {
            <section class="section-pad offers">
              <div class="jp-container">
                <jp-section-header eyebrow="Limited" title="Special offers" linkUrl="/shop" linkLabel="See offers" />
                <div class="product-grid">
                  @for (product of home.specialOffers; track product.id) {
                    <jp-product-card [product]="product" />
                  }
                </div>
              </div>
            </section>
          }

          @if (home.regionalCollections.length) {
            <section class="section-pad regional">
              <div class="jp-container">
                <jp-section-header
                  eyebrow="Regional heritage"
                  title="Flavours by region"
                  description="Explore Andhra heat, Tamil chettinad spice and more."
                />
                <div class="category-grid category-grid--compact">
                  @for (category of home.regionalCollections; track category.id) {
                    <jp-category-card [category]="category" />
                  }
                </div>
              </div>
            </section>
          }

          <section class="brand-story section-pad">
            <div class="jp-container brand-story__grid">
              <div class="brand-story__copy">
                <p class="jp-eyebrow">{{ home.brandStory.eyebrow }}</p>
                <h2 class="jp-h1">{{ home.brandStory.heading }}</h2>
                <p class="jp-lead">{{ home.brandStory.body }}</p>
                <a jpButton routerLink="/about">Read our story</a>
              </div>
              <jp-catalog-image
                class="brand-story__image"
                [src]="home.brandStory.imageUrl ?? fallback"
                [width]="720"
                [height]="540"
              />
            </div>
          </section>

          @if (home.testimonials.length) {
            <section class="section-pad testimonials">
              <div class="jp-container">
                <jp-section-header eyebrow="Kind words" title="What our customers say" />
                <div class="testimonial-grid">
                  @for (item of home.testimonials; track item.author) {
                    <blockquote class="testimonial">
                      <p class="testimonial__quote">“{{ item.quote }}”</p>
                      <footer class="testimonial__meta jp-small">
                        <span>{{ item.author }}</span>
                        @if (item.location) {
                          <span class="jp-muted"> · {{ item.location }}</span>
                        }
                      </footer>
                    </blockquote>
                  }
                </div>
              </div>
            </section>
          }

          @if (home.recommended.length) {
            <jp-product-rail eyebrow="Curated" title="Recommended for you" [products]="home.recommended" linkUrl="/shop" />
          }
        }
      }
    }

  `,
  styleUrl: './home.page.scss',
})
export class HomePage implements OnInit {
  protected readonly fallback = CATALOG_IMAGE_FALLBACK;
  protected readonly auth = inject(AuthService);
  private readonly catalog = inject(CatalogService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly state = signal<LoadState>('loading');
  protected readonly page = signal<Homepage | null>(null);

  constructor() {
    const seo = inject(SeoService);
    seo.setPage({
      title: 'Jaadi Pickles',
      description: 'Homemade pickles, podis and traditional snacks from Jaadi Pickles.',
      canonicalPath: '/',
    });
    seo.setOrganization();
  }

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.state.set('loading');
    this.catalog
      .getHomepage()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (home) => {
          this.page.set(home);
          this.state.set('ready');
        },
        error: () => this.state.set('error'),
      });
  }

  protected promoLink(url: string | null): { path: string; query: Record<string, string> } {
    if (!url?.startsWith('/')) {
      return { path: '/shop', query: {} };
    }
    const [rawPath, qs] = url.split('?');
    const path = rawPath.replace(/^\/products/, '/shop');
    const query: Record<string, string> = {};
    if (qs) {
      for (const part of qs.split('&')) {
        const [key, value] = part.split('=');
        if (key && value) {
          const k = key === 'category' ? 'categorySlug' : key;
          query[k] = decodeURIComponent(value);
        }
      }
    }
    return { path, query };
  }

}