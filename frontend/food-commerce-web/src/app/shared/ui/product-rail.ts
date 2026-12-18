import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ProductCard as Product } from '../../core/catalog/catalog.models';
import { ProductCardComponent } from './product-card';
import { SectionHeader } from './section-header';

@Component({
  selector: 'jp-product-rail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SectionHeader, ProductCardComponent],
  template: `
    <section class="rail">
      <div class="jp-container">
        <jp-section-header
          [eyebrow]="eyebrow()"
          [title]="title()"
          [description]="description()"
          [linkUrl]="linkUrl()"
          [linkLabel]="linkLabel()"
        />
        <div class="rail__track" role="list">
          @for (product of products(); track product.id) {
            <div class="rail__item" role="listitem">
              <jp-product-card [product]="product" />
            </div>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    .rail {
      padding-block: var(--jp-space-12);
      border-bottom: 1px solid var(--jp-color-border);
    }
    .rail__track {
      display: grid;
      grid-auto-flow: column;
      grid-auto-columns: minmax(240px, 280px);
      gap: var(--jp-space-4);
      overflow-x: auto;
      padding-bottom: var(--jp-space-2);
      scroll-snap-type: x proximity;
      scrollbar-width: thin;
    }
    .rail__item {
      scroll-snap-align: start;
    }
    @media (min-width: 1024px) {
      .rail__track {
        grid-auto-flow: unset;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        overflow: visible;
      }
    }
  `,
})
export class ProductRail {
  readonly eyebrow = input<string | null>(null);
  readonly title = input.required<string>();
  readonly description = input<string | null>(null);
  readonly products = input.required<readonly Product[]>();
  readonly linkUrl = input<string | string[] | null>(null);
  readonly linkLabel = input<string | null>(null);
}