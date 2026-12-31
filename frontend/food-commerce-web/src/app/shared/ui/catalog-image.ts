import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { API_BASE_URL } from '../../core/api/api';
import { resolveCatalogImageUrl } from '../../core/catalog/resolve-catalog-image-url';

export const CATALOG_IMAGE_FALLBACK = '/images/catalog/fallback.jpg';

/**
 * Storefront image with a committed fallback surface — never shows a broken-image icon or alt text leak.
 */
@Component({
  selector: 'jp-catalog-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'jp-catalog-image',
    '[class.jp-catalog-image--fallback]': 'useFallback()',
  },
  template: `
    @if (!useFallback()) {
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
    }
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
      overflow: hidden;
      background-color: var(--jp-color-bg-subtle);
      background-image: url('/images/catalog/fallback.jpg');
      background-size: cover;
      background-position: center;
    }
    :host(.jp-catalog-image--fallback) img {
      display: none;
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

  private readonly resolvedSrc = signal<string | null>(null);
  protected readonly useFallback = signal(false);

  constructor() {
    effect(() => {
      this.src();
      this.resolvedSrc.set(null);
      this.useFallback.set(false);
    });
  }

  protected displaySrc(): string {
    const raw = this.resolvedSrc() ?? this.src();
    return resolveCatalogImageUrl(raw, this.apiBase) || raw;
  }

  protected onError(): void {
    if (!this.useFallback() && this.displaySrc() !== CATALOG_IMAGE_FALLBACK) {
      this.resolvedSrc.set(CATALOG_IMAGE_FALLBACK);
      return;
    }
    this.useFallback.set(true);
  }
}