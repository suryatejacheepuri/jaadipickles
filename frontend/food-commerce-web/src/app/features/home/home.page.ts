import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { CatalogService } from '../../core/catalog/catalog.service';
import { Homepage } from '../../core/catalog/catalog.models';
import { toApiProblem } from '../../core/api/api';
import { SeoService } from '../../core/seo/seo.service';
import { emailAddress } from '../../shared/validation/validators';
import { Alert } from '../../shared/ui/feedback';
import { Button } from '../../shared/ui/button';
import { Logo } from '../../shared/ui/brand';
import { CategoryCard } from '../../shared/ui/category-card';
import { EmptyState, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { HeroCarousel } from '../../shared/ui/hero-carousel';
import { Icon } from '../../shared/ui/icon';
import { ProductRail } from '../../shared/ui/product-rail';
import { SectionHeader } from '../../shared/ui/section-header';
import { ProductCardComponent } from '../../shared/ui/product-card';

type LoadState = 'loading' | 'ready' | 'error';

@Component({
  selector: 'jp-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    ReactiveFormsModule,
    Button,
    Logo,
    CategoryCard,
    HeroCarousel,
    ProductRail,
    SectionHeader,
    ProductCardComponent,
    Alert,
    Skeleton,
    ErrorState,
    Field,
    Input,
  ],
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
                    <img [src]="banner.desktopImageUrl" [alt]="banner.altText" width="640" height="360" loading="lazy" />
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
              @if (home.brandStory.imageUrl; as src) {
                <img class="brand-story__image" [src]="src" [alt]="home.brandStory.imageAlt" width="720" height="540" loading="lazy" />
              }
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

    <footer class="site-footer">
      <div class="jp-container site-footer__grid">
        <div class="site-footer__brand">
          <jp-logo inverse />
          <p class="site-footer__tagline jp-small">Small-batch pickles, podis and snacks from South India.</p>
        </div>
        <div class="site-footer__links">
          <h2 class="jp-h3 site-footer__heading">Shop</h2>
          <ul>
            <li><a routerLink="/shop">All products</a></li>
            <li><a routerLink="/categories/pickles">Pickles</a></li>
            <li><a routerLink="/categories/podis">Podis</a></li>
            <li><a routerLink="/categories/snacks">Snacks</a></li>
          </ul>
        </div>
        <div class="site-footer__links">
          <h2 class="jp-h3 site-footer__heading">Company</h2>
          <ul>
            <li><a routerLink="/about">About us</a></li>
            <li><a routerLink="/contact">Contact</a></li>
            <li><a routerLink="/auth/login">Sign in</a></li>
          </ul>
        </div>
        <div class="site-footer__newsletter">
          <h2 class="jp-h3 site-footer__heading">Newsletter</h2>
          <p class="jp-small">New batches, seasonal drops and recipes in your inbox.</p>
          <form [formGroup]="newsletter" (ngSubmit)="submitNewsletter()">
            <jp-field label="Email address" [error]="newsletterError()">
              <input jpInput type="email" formControlName="email" autocomplete="email" />
            </jp-field>
            <button jpButton type="submit" [loading]="newsletterBusy()" [disabled]="newsletterBusy()">Subscribe</button>
          </form>
          @if (newsletterSuccess()) {
            <jp-alert tone="success" heading="You are on the list">We will write when the next batch is ready.</jp-alert>
          }
        </div>
      </div>
      <div class="jp-container site-footer__bottom">
        <p class="jp-small">&copy; {{ year }} Jaadi Pickles. All rights reserved.</p>
      </div>
    </footer>
  `,
  styleUrl: './home.page.scss',
})
export class HomePage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly catalog = inject(CatalogService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly state = signal<LoadState>('loading');
  protected readonly page = signal<Homepage | null>(null);
  protected readonly year = new Date().getFullYear();

  protected readonly newsletter = this.fb.nonNullable.group({
    email: ['', [Validators.required, emailAddress]],
  });
  protected readonly newsletterBusy = signal(false);
  protected readonly newsletterError = signal<string | null>(null);
  protected readonly newsletterSuccess = signal(false);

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

  protected submitNewsletter(): void {
    this.newsletter.markAllAsTouched();
    this.newsletterError.set(null);
    if (this.newsletter.invalid) {
      const email = this.newsletter.controls.email;
      this.newsletterError.set(email.errors?.['email'] ? 'Enter a valid email address.' : 'Email is required.');
      return;
    }
    this.newsletterBusy.set(true);
    this.catalog
      .subscribeNewsletter({ email: this.newsletter.controls.email.value.trim() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.newsletterBusy.set(false);
          this.newsletterSuccess.set(true);
          this.newsletter.reset();
        },
        error: (err) => {
          this.newsletterBusy.set(false);
          const problem = toApiProblem(err);
          this.newsletterError.set(problem.fieldErrors['email']?.[0] ?? problem.title);
        },
      });
  }
}