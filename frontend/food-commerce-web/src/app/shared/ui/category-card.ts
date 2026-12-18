import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FeaturedCategory } from '../../core/catalog/catalog.models';
import { Icon } from './icon';

@Component({
  selector: 'jp-category-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon],
  template: `
    <a class="category-card" [routerLink]="['/categories', category().slug]">
      <div class="category-card__media">
        @if (category().imageUrl; as src) {
          <img [src]="src" [alt]="" width="480" height="320" loading="lazy" />
        } @else {
          <div class="category-card__placeholder" aria-hidden="true"><jp-icon name="jar" [size]="28" /></div>
        }
      </div>
      <h3 class="category-card__title jp-h3">{{ category().name }}</h3>
      @if (category().description) {
        <p class="category-card__desc jp-small jp-muted">{{ category().description }}</p>
      }
    </a>
  `,
  styles: `
    :host {
      display: block;
    }
    .category-card {
      display: grid;
      gap: var(--jp-space-3);
      height: 100%;
      padding: var(--jp-space-3);
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-md);
      background: var(--jp-color-surface);
      text-decoration: none;
      color: inherit;
      transition: border-color var(--jp-duration-fast) var(--jp-ease-out);

      &:hover {
        border-color: var(--jp-color-border-strong);
      }
    }
    .category-card__media {
      aspect-ratio: 3 / 2;
      overflow: hidden;
      border-radius: var(--jp-radius-sm);
      background: var(--jp-color-bg-subtle);

      img {
        width: 100%;
        height: 100%;
        object-fit: cover;
      }
    }
    .category-card__placeholder {
      display: grid;
      place-items: center;
      width: 100%;
      height: 100%;
      color: var(--jp-color-text-muted);
    }
    .category-card__title {
      margin: 0;
      color: var(--jp-color-text);
    }
    .category-card__desc {
      margin: 0;
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
      overflow: hidden;
    }
  `,
})
export class CategoryCard {
  readonly category = input.required<FeaturedCategory>();
}