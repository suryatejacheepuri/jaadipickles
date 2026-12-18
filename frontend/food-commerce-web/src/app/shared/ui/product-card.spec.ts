import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProductCard as Product } from '../../core/catalog/catalog.models';
import { ProductCardComponent } from './product-card';

const sample: Product = {
  id: '1',
  name: 'Avakaya Mango Pickle',
  slug: 'avakaya-mango-pickle',
  shortDescription: 'Stone-ground raw mango.',
  categoryName: 'Pickles',
  categorySlug: 'pickles',
  imageUrl: 'https://example.com/avakaya.jpg',
  imageAlt: 'Jar of avakaya',
  price: 249,
  compareAtPrice: 299,
  currency: 'INR',
  inStock: true,
  isBestseller: true,
  isNewArrival: false,
  isFeatured: false,
};

describe('ProductCardComponent', () => {
  let fixture: ComponentFixture<ProductCardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductCardComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', sample);
    fixture.detectChanges();
  });

  it('shows name, category and formatted price', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Avakaya Mango Pickle');
    expect(el.textContent).toContain('Pickles');
    expect(el.textContent).toContain('₹249');
    expect(el.textContent).toContain('₹299');
    expect(el.textContent).toContain('Bestseller');
  });

  it('links to shop search by slug', () => {
    const link = fixture.nativeElement.querySelector('a.product-card__media') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toContain('/shop');
    expect(link.getAttribute('href')).toContain('avakaya-mango-pickle');
  });
});