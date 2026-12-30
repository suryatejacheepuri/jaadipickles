import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, combineLatest, map, of, switchMap, tap } from 'rxjs';
import { toApiProblem } from '../../core/api/api';
import { CatalogService } from '../../core/catalog/catalog.service';
import { ProductCard, ProductListParams, ProductSort } from '../../core/catalog/catalog.models';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { Alert, EmptyState, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ProductCardComponent } from '../../shared/ui/product-card';

type ShopState = 'idle' | 'loading' | 'ready' | 'error';

@Component({
  selector: 'jp-shop-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Button, Field, Input, ProductCardComponent, EmptyState, ErrorState, Skeleton, Alert],
  template: `
    <div class="jp-container shop">
      <header class="shop__head">
        <p class="jp-eyebrow">Shop</p>
        <h1 class="jp-h1">All products</h1>
        <p class="jp-lead shop__lead">Search small-batch pickles, podis and snacks across our full catalogue.</p>
      </header>

      <div class="shop__filter-bar">
        <button
          jpButton
          type="button"
          variant="secondary"
          (click)="toggleFilters()"
          [attr.aria-expanded]="filtersOpen()"
          data-testid="shop-filters-toggle"
        >
          {{ filtersOpen() ? 'Hide filters' : 'Filters' }}
          @if (activeFilterCount() > 0) {
            <span class="shop__filter-count">({{ activeFilterCount() }})</span>
          }
        </button>
      </div>

      @if (filtersOpen()) {
      <form class="shop__filters" [formGroup]="filters" (ngSubmit)="applyFilters()" data-testid="shop-filters">
        <jp-field label="Search" hint="Names, descriptions and categories">
          <input jpInput type="search" formControlName="q" autocomplete="off" data-testid="shop-search" />
        </jp-field>
        <div class="shop__filter-row">
          <jp-field label="Min price (₹)">
            <input
              jpInput
              type="number"
              inputmode="numeric"
              formControlName="minPrice"
              min="0"
              data-testid="shop-min-price"
            />
          </jp-field>
          <jp-field label="Max price (₹)">
            <input
              jpInput
              type="number"
              inputmode="numeric"
              formControlName="maxPrice"
              min="0"
              data-testid="shop-max-price"
            />
          </jp-field>
        </div>
        <jp-field label="Sort">
          <select class="jp-select" formControlName="sort">
            <option value="newest">Newest</option>
            <option value="price_asc">Price: low to high</option>
            <option value="price_desc">Price: high to low</option>
            <option value="name">Name</option>
          </select>
        </jp-field>
        <label class="shop__check">
          <input type="checkbox" formControlName="inStockOnly" />
          <span>In stock only</span>
        </label>
        @if (clientFilterError()) {
          <jp-alert tone="danger" [heading]="clientFilterError()!" />
        }
        @if (serverFilterError()) {
          <jp-alert tone="danger" [heading]="serverFilterError()!" />
        }
        <div class="shop__filter-actions">
          <button jpButton type="submit">Apply filters</button>
          <button jpButton type="button" variant="ghost" (click)="resetFilters()">Reset</button>
        </div>
      </form>
      }

      @switch (state()) {
        @case ('loading') {
          <div class="shop__grid" data-testid="shop-loading">
            @for (i of skeletons; track i) {
              <jp-skeleton height="360px" radius="var(--jp-radius-md)" />
            }
          </div>
        }
        @case ('error') {
          <jp-error-state data-testid="shop-error" heading="We could not load products" (retry)="reload()" />
        }
        @case ('ready') {
          @if (products().length === 0) {
            <jp-empty-state
              data-testid="shop-empty"
              heading="No products match your filters"
              description="Try clearing search terms, widening the price range, or turning off in-stock only."
            >
              <button jpButton type="button" (click)="resetFilters()">Reset filters</button>
            </jp-empty-state>
          } @else {
            <p class="jp-small jp-muted shop__count" data-testid="shop-count">{{ products().length }} shown</p>
            <div class="shop__grid" data-testid="shop-grid">
              @for (product of products(); track product.id) {
                <jp-product-card [product]="product" />
              }
            </div>
            @if (hasMore()) {
              <div class="shop__more">
                <button jpButton type="button" variant="secondary" [loading]="loadingMore()" (click)="loadMore()" data-testid="shop-load-more">
                  Load more
                </button>
              </div>
            }
          }
        }
      }
    </div>
  `,
  styleUrl: './shop.page.scss',
})
export class ShopPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly catalog = inject(CatalogService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly skeletons = [1, 2, 3, 4, 5, 6];
  protected readonly state = signal<ShopState>('idle');
  protected readonly products = signal<readonly ProductCard[]>([]);
  protected readonly hasMore = signal(false);
  protected readonly loadingMore = signal(false);
  protected readonly clientFilterError = signal<string | null>(null);
  protected readonly serverFilterError = signal<string | null>(null);
  protected readonly filtersOpen = signal(false);

  protected readonly activeFilterCount = computed(() => {
    const v = this.filters.getRawValue();
    let count = 0;
    if (v.q.trim()) count++;
    if (v.minPrice.trim() || v.maxPrice.trim()) count++;
    if (v.inStockOnly) count++;
    if (v.categorySlug.trim()) count++;
    if (v.sort !== 'newest') count++;
    return count;
  });

  private nextCursor: string | null = null;
  private lastParams: ProductListParams | null = null;

  protected readonly filters = this.fb.nonNullable.group({
    q: [''],
    minPrice: [''],
    maxPrice: [''],
    sort: ['newest' as ProductSort],
    inStockOnly: [false],
    categorySlug: [''],
  });

  constructor() {
    inject(SeoService).setPage({
      title: 'Shop',
      description: 'Browse pickles, podis, snacks and traditional foods from Jaadi Pickles.',
      canonicalPath: '/shop',
    });
  }

  ngOnInit(): void {
    combineLatest([this.route.queryParamMap, this.route.paramMap])
      .pipe(
        map(([query]) => this.queryToForm(query)),
        tap((patch) => {
          this.filters.patchValue(patch, { emitEvent: false });
          this.filtersOpen.set(this.hasActiveFilters(patch));
        }),
        switchMap(() => this.fetchPage(true)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  protected applyFilters(): void {
    this.clientFilterError.set(null);
    this.serverFilterError.set(null);
    const min = this.parseMoney(this.filters.controls.minPrice.value);
    const max = this.parseMoney(this.filters.controls.maxPrice.value);
    if (min !== null && max !== null && min > max) {
      this.clientFilterError.set('Minimum price cannot be greater than maximum price.');
      return;
    }
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: this.formToQuery(),
      queryParamsHandling: 'merge',
    });
  }

  protected resetFilters(): void {
    this.filtersOpen.set(false);
    void this.router.navigate(['/shop']);
  }

  protected toggleFilters(): void {
    this.filtersOpen.update((open) => !open);
  }

  private hasActiveFilters(patch: Partial<typeof this.filters.value>): boolean {
    return !!(
      patch.q?.trim()
      || patch.minPrice?.toString().trim()
      || patch.maxPrice?.toString().trim()
      || patch.inStockOnly
      || patch.categorySlug?.trim()
      || (patch.sort && patch.sort !== 'newest')
    );
  }

  protected reload(): void {
    void this.fetchPage(true).subscribe();
  }

  protected loadMore(): void {
    if (!this.nextCursor || !this.lastParams) {
      return;
    }
    this.loadingMore.set(true);
    this.catalog
      .listProducts({ ...this.lastParams, cursor: this.nextCursor })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (page) => {
          this.products.update((list) => [...list, ...page.items]);
          this.nextCursor = page.nextCursor;
          this.hasMore.set(!!page.nextCursor);
          this.loadingMore.set(false);
        },
        error: () => this.loadingMore.set(false),
      });
  }

  private queryToForm(query: import('@angular/router').ParamMap): Partial<typeof this.filters.value> {
    return {
      q: query.get('q') ?? '',
      categorySlug: query.get('categorySlug') ?? '',
      minPrice: query.get('minPrice') ?? '',
      maxPrice: query.get('maxPrice') ?? '',
      sort: (query.get('sort') as ProductSort) || 'newest',
      inStockOnly: query.get('inStockOnly') === 'true',
    };
  }

  private formToQuery(): Record<string, string | null> {
    const v = this.filters.getRawValue();
    return {
      q: v.q.trim() || null,
      categorySlug: v.categorySlug.trim() || null,
      minPrice: v.minPrice.trim() || null,
      maxPrice: v.maxPrice.trim() || null,
      sort: v.sort,
      inStockOnly: v.inStockOnly ? 'true' : null,
    };
  }

  private parseMoney(raw: string | number | null | undefined): number | null {
    if (raw === null || raw === undefined) {
      return null;
    }

    const trimmed = String(raw).trim();
    if (!trimmed) {
      return null;
    }
    const n = Number(trimmed);
    return Number.isFinite(n) ? n : null;
  }

  private buildParams(): ProductListParams {
    const v = this.filters.getRawValue();
    return {
      q: v.q.trim() || undefined,
      categorySlug: v.categorySlug.trim() || undefined,
      minPrice: this.parseMoney(v.minPrice) ?? undefined,
      maxPrice: this.parseMoney(v.maxPrice) ?? undefined,
      sort: v.sort,
      inStockOnly: v.inStockOnly,
      pageSize: 12,
    };
  }

  private fetchPage(reset: boolean) {
    if (reset) {
      this.state.set('loading');
      this.products.set([]);
      this.nextCursor = null;
      this.hasMore.set(false);
    }
    this.lastParams = this.buildParams();
    return this.catalog.listProducts(this.lastParams).pipe(
      tap((page) => {
        this.products.set(page.items);
        this.nextCursor = page.nextCursor;
        this.hasMore.set(!!page.nextCursor);
        this.state.set('ready');
        this.serverFilterError.set(null);
      }),
      catchError((err) => {
        const problem = toApiProblem(err);
        if (problem.status === 400 && Object.keys(problem.fieldErrors).length) {
          this.serverFilterError.set(problem.title);
          this.state.set('ready');
          this.products.set([]);
        } else if (problem.status === 0 || problem.status >= 500) {
          this.state.set('error');
        } else {
          this.serverFilterError.set(problem.title);
          this.state.set('ready');
        }
        return of({ items: [], nextCursor: null, pageSize: this.lastParams?.pageSize ?? 12 });
      }),
    );
  }
}