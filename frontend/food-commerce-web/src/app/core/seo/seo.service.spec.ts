import { TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { SeoService } from './seo.service';
import { SITE_BASE_URL } from './site-url';

describe('SeoService', () => {
  beforeEach(() => {
    document.head.querySelectorAll('script[id^="jp-jsonld-"]').forEach((n) => n.remove());
    document.head.querySelectorAll('link[rel="canonical"]').forEach((n) => n.remove());

    TestBed.configureTestingModule({
      providers: [{ provide: SITE_BASE_URL, useValue: 'https://www.jaadipickles.com' }],
    });
  });

  it('sets title, description and indexable robots on public pages', () => {
    const seo = TestBed.inject(SeoService);
    const title = TestBed.inject(Title);
    const meta = TestBed.inject(Meta);

    seo.setPage({
      title: 'Shop',
      description: 'Browse pickles and snacks.',
      canonicalPath: '/shop',
    });

    expect(title.getTitle()).toBe('Shop | Jaadi Pickles');
    expect(meta.getTag('name=description')?.content).toBe('Browse pickles and snacks.');
    expect(meta.getTag('name=robots')?.content).toBe('index, follow');
    expect(document.querySelector('link[rel="canonical"]')?.getAttribute('href')).toBe(
      'https://www.jaadipickles.com/shop',
    );
    expect(meta.getTag('property="og:url"')?.content).toBe('https://www.jaadipickles.com/shop');
  });

  it('sets noindex on private pages', () => {
    const seo = TestBed.inject(SeoService);
    const meta = TestBed.inject(Meta);
    seo.setPage({ title: 'Cart', noindex: true });
    expect(meta.getTag('name=robots')?.content).toBe('noindex, nofollow');
  });

  it('writes JSON-LD scripts with stable ids', () => {
    const seo = TestBed.inject(SeoService);
    seo.setOrganization();
    const script = document.getElementById('jp-jsonld-organization');
    expect(script?.textContent).toContain('"@type":"Organization"');
    seo.removeJsonLd('organization');
    expect(document.getElementById('jp-jsonld-organization')).toBeNull();
  });
});