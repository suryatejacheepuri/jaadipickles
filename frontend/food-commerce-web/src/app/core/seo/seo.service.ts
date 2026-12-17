import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';

export interface PageMeta {
  readonly title: string;
  readonly description?: string;
  /** Account, auth, cart, checkout and admin pages must not be indexed. */
  readonly noindex?: boolean;
}

const SITE_NAME = 'Jaadi Pickles';

/** Sets per-page title, description and robots directives (rendered server-side). */
@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly document = inject(DOCUMENT);

  setPage(page: PageMeta): void {
    this.title.setTitle(page.title === SITE_NAME ? SITE_NAME : `${page.title} | ${SITE_NAME}`);
    if (page.description) {
      this.meta.updateTag({ name: 'description', content: page.description });
    }

    this.meta.updateTag({ name: 'robots', content: page.noindex ? 'noindex, nofollow' : 'index, follow' });
    this.document.documentElement.lang = 'en-IN';
  }
}
