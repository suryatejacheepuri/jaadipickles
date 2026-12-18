import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { CatalogService } from '../../core/catalog/catalog.service';
import { CategoryPage as CategoryDto, ProductCard } from '../../core/catalog/catalog.models';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { EmptyState, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { ProductCardComponent } from '../../shared/ui/product-card';

@Component({
  selector: 'jp-category-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, ProductCardComponent, Skeleton, EmptyState, ErrorState],
  template: `
    @switch (state()) {
      @case ('loading') {
        <div class="jp-container category-pad">
          <jp-skeleton height="240px" radius="var(--jp-radius-lg)" />
        </div>
      }
      @case ('error') {
        <div class="jp-container category-pad">
          <jp-error-state data-testid="category-error" heading="Category not found" description="That category may have been removed or renamed." />
        </div>
      }
      @case ('ready') {
        @if (category(); as cat) {
          <section class="category-hero" [style.background-image]="heroImage(cat)">
            <div class="jp-container category-hero__inner">
              <p class="jp-eyebrow">Category</p>
              <h1 class="jp-h1 category-hero__title">{{ cat.name }}</h1>
              @if (cat.description) {
                <p class="category-hero__desc">{{ cat.description }}</p>
              }
              <a jpButton [routerLink]="['/shop']" [queryParams]="{ categorySlug: cat.slug }" data-testid="category-shop-link">
                Shop {{ cat.name }}
              </a>
            </div>
          </section>
          <div class="jp-container category-pad">
            @if (preview().length) {
              <h2 class="jp-h2">Popular in {{ cat.name }}</h2>
              <div class="category-grid" data-testid="category-preview">
                @for (product of preview(); track product.id) {
                  <jp-product-card [product]="product" />
                }
              </div>
            } @else {
              <jp-empty-state
                data-testid="category-empty"
                heading="No products here yet"
                description="We are restocking this category. Browse the full shop meanwhile."
              >
                <a jpButton routerLink="/shop">Shop all</a>
              </jp-empty-state>
            }
          </div>
        }
      }
    }
  `,
  styleUrl: './category.page.scss',
})
export class CategoryPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly catalog = inject(CatalogService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly seo = inject(SeoService);

  protected readonly state = signal<'loading' | 'ready' | 'error'>('loading');
  protected readonly category = signal<CategoryDto | null>(null);
  protected readonly preview = signal<readonly ProductCard[]>([]);

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          const slug = params.get('slug') ?? '';
          this.state.set('loading');
          return this.catalog.getCategory(slug);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (cat) => {
          this.category.set(cat);
          this.state.set('ready');
          this.seo.setPage({
            title: cat.seoTitle ?? cat.name,
            description: cat.seoDescription ?? cat.description ?? `Shop ${cat.name} from Jaadi Pickles.`,
            canonicalPath: `/categories/${cat.slug}`,
            ogImage: cat.bannerImageUrl ?? cat.imageUrl ?? undefined,
            ogImageAlt: cat.name,
          });
          this.seo.setBreadcrumbList([
            { name: 'Home', path: '/' },
            { name: 'Shop', path: '/shop' },
            { name: cat.name, path: `/categories/${cat.slug}` },
          ]);
          this.loadPreview(cat.slug);
        },
        error: () => this.state.set('error'),
      });
  }

  protected heroImage(cat: CategoryDto): string | undefined {
    const url = cat.bannerImageUrl ?? cat.imageUrl;
    return url ? `linear-gradient(rgb(29 26 22 / 55%), rgb(29 26 22 / 55%)), url(${url})` : undefined;
  }

  private loadPreview(slug: string): void {
    this.catalog
      .listProducts({ categorySlug: slug, pageSize: 8 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (page) => this.preview.set(page.items),
        error: () => this.preview.set([]),
      });
  }
}