import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { discountPercent, productCompareLabel, productPriceLabel } from '../../core/catalog/catalog.format';
import { ProductCard as Product } from '../../core/catalog/catalog.models';
import { Icon } from './icon';

@Component({
  selector: 'jp-product-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'jp-product-card' },
  imports: [RouterLink, Icon],
  template: `
    <article class="product-card">
      <a class="product-card__media" [routerLink]="shopLink()" [queryParams]="shopQuery()" [attr.aria-label]="product().name">
        @if (product().imageUrl; as src) {
          <img [src]="src" [alt]="product().imageAlt ?? product().name" width="400" height="400" loading="lazy" />
        } @else {
          <div class="product-card__placeholder" aria-hidden="true"><jp-icon name="jar" [size]="32" /></div>
        }
        <ul class="product-card__badges">
          @if (!product().inStock) {
            <li class="product-card__badge product-card__badge--muted">Out of stock</li>
          }
          @if (product().isBestseller) {
            <li class="product-card__badge">Bestseller</li>
          } @else if (product().isNewArrival) {
            <li class="product-card__badge">New</li>
          }
          @if (discount(); as pct) {
            <li class="product-card__badge product-card__badge--accent">{{ pct }}% off</li>
          }
        </ul>
      </a>
      <div class="product-card__body">
        <p class="product-card__category jp-small jp-muted">{{ product().categoryName }}</p>
        <h3 class="product-card__title">
          <a [routerLink]="shopLink()" [queryParams]="shopQuery()">{{ product().name }}</a>
        </h3>
        @if (product().shortDescription) {
          <p class="product-card__desc jp-small jp-muted">{{ product().shortDescription }}</p>
        }
        <p class="product-card__price">
          <span class="product-card__amount">{{ price() }}</span>
          @if (compare()) {
            <span class="product-card__compare jp-small">{{ compare() }}</span>
          }
        </p>
      </div>
    </article>
  `,
  styleUrl: './product-card.scss',
})
export class ProductCardComponent {
  readonly product = input.required<Product>();

  protected price(): string {
    return productPriceLabel(this.product());
  }

  protected compare(): string | null {
    return productCompareLabel(this.product());
  }

  protected discount(): number | null {
    return discountPercent(this.product());
  }

  protected shopLink(): string[] {
    return ['/products', this.product().slug];
  }

  protected shopQuery(): Record<string, string> {
    return {};
  }
}