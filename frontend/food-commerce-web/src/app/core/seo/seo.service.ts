import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { joinSiteUrl, SITE_BASE_URL } from './site-url';

export interface PageMeta {
  readonly title: string;
  readonly description?: string;
  /** Path starting with `/` on this site; used for canonical and `og:url`. */
  readonly canonicalPath?: string;
  readonly ogType?: 'website' | 'product';
  readonly ogImage?: string;
  readonly ogImageAlt?: string;
  readonly twitterCard?: 'summary' | 'summary_large_image';
  /** Account, auth, cart, checkout and admin pages must not be indexed. */
  readonly noindex?: boolean;
}

const SITE_NAME = 'Jaadi Pickles';
const DEFAULT_DESCRIPTION = 'Homemade pickles, podis and traditional snacks from Jaadi Pickles.';
const DEFAULT_OG_IMAGE = '/og-default.jpg';

/** Sets per-page title, social tags, canonical and robots directives (rendered server-side). */
@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly document = inject(DOCUMENT);
  private readonly siteBase = inject(SITE_BASE_URL).replace(/\/$/, '');

  setPage(page: PageMeta): void {
    const fullTitle =
      page.title === SITE_NAME || page.title.startsWith(`${SITE_NAME} |`)
        ? page.title
        : `${page.title} | ${SITE_NAME}`;
    this.title.setTitle(fullTitle);

    const description = page.description ?? DEFAULT_DESCRIPTION;
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ name: 'robots', content: page.noindex ? 'noindex, nofollow' : 'index, follow' });

    const canonicalPath = page.canonicalPath ?? this.guessPathFromLocation();
    if (canonicalPath) {
      const canonical = joinSiteUrl(this.siteBase, canonicalPath);
      this.setLinkTag('canonical', canonical);
      this.meta.updateTag({ property: 'og:url', content: canonical });
    }

    this.meta.updateTag({ property: 'og:site_name', content: SITE_NAME });
    this.meta.updateTag({ property: 'og:title', content: fullTitle });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: page.ogType ?? 'website' });
    this.meta.updateTag({ property: 'og:locale', content: 'en_IN' });

    const ogImage = page.ogImage ? this.toAbsoluteMediaUrl(page.ogImage) : joinSiteUrl(this.siteBase, DEFAULT_OG_IMAGE);
    this.meta.updateTag({ property: 'og:image', content: ogImage });
    if (page.ogImageAlt) {
      this.meta.updateTag({ property: 'og:image:alt', content: page.ogImageAlt });
    }

    const card = page.twitterCard ?? (page.ogImage ? 'summary_large_image' : 'summary_large_image');
    this.meta.updateTag({ name: 'twitter:card', content: card });
    this.meta.updateTag({ name: 'twitter:title', content: fullTitle });
    this.meta.updateTag({ name: 'twitter:description', content: description });
    this.meta.updateTag({ name: 'twitter:image', content: ogImage });

    this.document.documentElement.lang = 'en-IN';
  }

  /** Injects or replaces a JSON-LD script. Use stable ids such as `organization`, `product`, `breadcrumb`. */
  setJsonLd(id: string, data: Record<string, unknown>): void {
    const scriptId = `jp-jsonld-${id}`;
    let el = this.document.getElementById(scriptId) as HTMLScriptElement | null;
    if (!el) {
      el = this.document.createElement('script');
      el.id = scriptId;
      el.type = 'application/ld+json';
      this.document.head.appendChild(el);
    }
    el.textContent = JSON.stringify(data);
  }

  removeJsonLd(id: string): void {
    this.document.getElementById(`jp-jsonld-${id}`)?.remove();
  }

  setOrganization(): void {
    this.setJsonLd('organization', {
      '@context': 'https://schema.org',
      '@type': 'Organization',
      name: SITE_NAME,
      url: this.siteBase,
      logo: joinSiteUrl(this.siteBase, '/favicon.ico'),
      sameAs: [],
    });
  }

  setBreadcrumbList(items: ReadonlyArray<{ name: string; path: string }>): void {
    this.setJsonLd('breadcrumb', {
      '@context': 'https://schema.org',
      '@type': 'BreadcrumbList',
      itemListElement: items.map((item, index) => ({
        '@type': 'ListItem',
        position: index + 1,
        name: item.name,
        item: joinSiteUrl(this.siteBase, item.path),
      })),
    });
  }

  private setLinkTag(rel: string, href: string): void {
    let el = this.document.querySelector(`link[rel="${rel}"]`) as HTMLLinkElement | null;
    if (!el) {
      el = this.document.createElement('link');
      el.rel = rel;
      this.document.head.appendChild(el);
    }
    el.href = href;
  }

  private guessPathFromLocation(): string | undefined {
    if (typeof globalThis === 'undefined' || !('location' in globalThis)) {
      return undefined;
    }
    const path = (globalThis as Window & typeof globalThis).location?.pathname;
    return path && path !== '/' ? path : '/';
  }

  private toAbsoluteMediaUrl(url: string): string {
    if (url.startsWith('http://') || url.startsWith('https://')) {
      return url;
    }
    return joinSiteUrl(this.siteBase, url.startsWith('/') ? url : `/${url}`);
  }
}