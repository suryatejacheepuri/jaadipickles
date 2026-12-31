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

/**
 * Renders catalog images only from Azure blob storage via the storefront media proxy.
 * No stock fallbacks — failed or non-blob URLs show an empty frame.
 */
@Component({
  selector: 'jp-catalog-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'jp-catalog-image',
    '[class.jp-catalog-image--empty]': 'isEmpty()',
    '[class.jp-catalog-image--failed]': 'failed()',
  },
  template: `
    @if (resolvedUrl(); as url) {
      @if (!failed()) {
        <img
          [src]="url"
          [attr.alt]="alt() || null"
          [attr.width]="width()"
          [attr.height]="height()"
          [attr.loading]="priority() ? 'eager' : 'lazy'"
          [attr.fetchpriority]="priority() ? 'high' : null"
          decoding="async"
          (error)="onError()"
        />
      }
    }
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
      overflow: hidden;
      background-color: var(--jp-color-bg-subtle);
    }
    :host(.jp-catalog-image--failed) {
      outline: 1px dashed var(--jp-color-border-strong);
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

  protected readonly failed = signal(false);

  protected readonly resolvedUrl = computed(() => {
    const raw = this.src();
    if (!isBlobCatalogSource(raw)) {
      return null;
    }
    const url = resolveCatalogImageUrl(raw, this.apiBase);
    return url || null;
  });

  protected readonly isEmpty = computed(() => !this.resolvedUrl() || this.failed());

  constructor() {
    effect(() => {
      this.src();
      this.failed.set(false);
    });
  }

  protected onError(): void {
    this.failed.set(true);
  }
}