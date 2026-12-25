import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CatalogService } from './catalog.service';
import { Homepage, NavigationItem, ProductListPage } from './catalog.models';

const navigation: NavigationItem[] = [
  { id: '1', name: 'Pickles', slug: 'pickles', imageUrl: null, children: [] },
];

const homepage: Homepage = {
  heroBanners: [],
  promoBanners: [],
  featuredCategories: [],
  bestsellers: [],
  newArrivals: [],
  trending: [],
  recommended: [],
  specialOffers: [],
  regionalCollections: [],
  brandStory: { eyebrow: 'Our story', heading: 'Rooted', body: 'Text', imageUrl: null, imageAlt: '' },
  testimonials: [],
};

const productPage: ProductListPage = {
  items: [
    {
      id: 'p1',
      defaultVariantId: 'v1',
      name: 'Avakaya',
      slug: 'avakaya',
      shortDescription: null,
      categoryName: 'Pickles',
      categorySlug: 'pickles',
      imageUrl: null,
      imageAlt: null,
      price: 249,
      compareAtPrice: 299,
      currency: 'INR',
      priceVersion: 1,
      inStock: true,
      isBestseller: true,
      isNewArrival: false,
      isFeatured: false,
      defaultVariantId: 'v1',
      priceVersion: 1,
    },
  ],
  nextCursor: 'abc',
  pageSize: 24,
};

describe('CatalogService', () => {
  let service: CatalogService;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CatalogService);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('loads navigation into a signal', () => {
    service.ensureNavigationLoaded();
    backend.expectOne('/api/v1/storefront/navigation').flush(navigation);
    expect(service.navigation()).toEqual(navigation);
    expect(service.navigationLoadStatus()).toBe('ready');
  });

  it('fetches homepage content', () => {
    let result: Homepage | undefined;
    service.getHomepage().subscribe((h) => (result = h));
    backend.expectOne('/api/v1/storefront/homepage').flush(homepage);
    expect(result).toEqual(homepage);
  });

  it('lists products with query parameters', () => {
    let result: ProductListPage | undefined;
    service
      .listProducts({ q: 'mango', categorySlug: 'pickles', sort: 'price_asc', inStockOnly: true, pageSize: 12 })
      .subscribe((p) => (result = p));

    const req = backend.expectOne((r) => r.url.startsWith('/api/v1/storefront/products'));
    expect(req.request.params.get('q')).toBe('mango');
    expect(req.request.params.get('categorySlug')).toBe('pickles');
    expect(req.request.params.get('sort')).toBe('price_asc');
    expect(req.request.params.get('inStockOnly')).toBe('true');
    expect(req.request.params.get('pageSize')).toBe('12');
    req.flush(productPage);
    expect(result?.items).toHaveLength(1);
    expect(result?.nextCursor).toBe('abc');
  });

  it('subscribes to the newsletter', () => {
    let subscribed = false;
    service.subscribeNewsletter({ email: 'fan@example.com' }).subscribe((r) => (subscribed = r.subscribed));
    const req = backend.expectOne('/api/v1/storefront/newsletter/subscribe');
    expect(req.request.body).toEqual({ email: 'fan@example.com' });
    req.flush({ subscribed: true });
    expect(subscribed).toBe(true);
  });
});