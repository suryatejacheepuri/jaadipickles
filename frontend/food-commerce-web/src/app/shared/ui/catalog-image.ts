import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { API_BASE_URL } from '../../core/api/api';
import {
  isBlobCatalogSource,
  resolveCatalogImageUrl,
} from '../../core/catalog/resolve-catalog-image-url';

export const CATALOG_IMAGE_FALLBACK = '/images/catalog/fallback.jpg';

const STATIC_CATALOG_ASSET = /^\/images\/catalog\//i;

function isStaticCatalogAsset(src: string): boolean {
  return STATIC_CATALOG_ASSET.test(src.trim());
}

/**
 * Prefer Azure blob catalog media via the API proxy; use the site fallback when missing or broken.
 */
@Component({
  selector: 'jp-catalog-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'jp-catalog-image',
    '[class.jp-catalog-image--fallback]': 'showingFallback()',
  },
  template: `
  <img
    [src]="displaySrc()"
    [attr.alt]="alt() || null"
    [attr.width]="width()"
    [attr.height]="height()"
    [attr.loading]="priority() ? 'eager' : 'lazy'"
    [attr.fetchpriority]="priority() ? 'high' : null"
    decoding="async"
    (error)="onError()"
  />
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
      overflow: hidden;
      background-color: var(--jp-color-bg-subtle);
    }
    img {
      display: block;
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
  `,
})
export class CatalogImage {
  private readonly apiBase = inject(API_BASE_URL);

  readonly src = input.required<string>();
  readonly alt = input('');
  readonly width = input<number | undefined>();
  readonly height = input<number | undefined>();
  readonly priority = input(false, { transform: booleanAttribute });

  private readonly forceFallback = signal(false);

  protected readonly displaySrc = computed(() => {
    if (this.forceFallback()) {
      return CATALOG_IMAGE_FALLBACK;
    }

    const raw = this.src()?.trim() ?? '';
    if (!raw) {
      return CATALOG_IMAGE_FALLBACK;
    }

    if (isStaticCatalogAsset(raw)) {
      return raw;
    }

    if (isBlobCatalogSource(raw)) {
      return resolveCatalogImageUrl(raw, this.apiBase) || CATALOG_IMAGE_FALLBACK;
    }

    return CATALOG_IMAGE_FALLBACK;
  });

  protected readonly showingFallback = computed(
    () => this.displaySrc() === CATALOG_IMAGE_FALLBACK,
  );

  constructor() {
    effect(() => {
      this.src();
      this.forceFallback.set(false);
    });
  }

  protected onError(): void {
    if (this.displaySrc() !== CATALOG_IMAGE_FALLBACK) {
      this.forceFallback.set(true);
    }
  }
}