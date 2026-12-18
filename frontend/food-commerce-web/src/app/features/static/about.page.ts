import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { Card } from '../../shared/ui/brand';

@Component({
  selector: 'jp-about-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Card],
  template: `
    <article class="jp-container static-page">
      <p class="jp-eyebrow">About Jaadi Pickles</p>
      <h1 class="jp-h1">Heritage recipes, honest ingredients</h1>
      <p class="jp-lead static-page__lead">
        We are a family-owned kitchen in South India crafting pickles, podis and snacks in small batches. Every recipe
        comes from home — not a factory line — and we publish ingredients and batch dates on every jar.
      </p>
      <jp-card class="static-page__panel">
        <h2 class="jp-h2">How we work</h2>
        <ul class="static-page__list">
          <li>Sun-drying and stone-grinding where the recipe calls for it, never shortcuts for scale.</li>
          <li>Cold-pressed oils and spice sourcing from trusted farms we have worked with for years.</li>
          <li>Limited weekly production so shelves reflect what is actually fresh.</li>
        </ul>
        <a jpButton routerLink="/shop">Browse the shop</a>
      </jp-card>
    </article>
  `,
  styles: `
    .static-page {
      padding-block: var(--jp-space-10) var(--jp-space-16);
      max-width: 48rem;
    }
    .static-page__lead {
      margin-block: var(--jp-space-4) var(--jp-space-8);
    }
    .static-page__panel {
      display: grid;
      gap: var(--jp-space-4);
    }
    .static-page__list {
      margin: 0;
      padding-left: 1.2rem;
      display: grid;
      gap: var(--jp-space-2);
      font-size: var(--jp-text-body);
      line-height: 1.6;
    }
  `,
})
export class AboutPage {
  constructor() {
    inject(SeoService).setPage({
      title: 'About us',
      description: 'Learn how Jaadi Pickles crafts small-batch pickles, podis and snacks.',
      canonicalPath: '/about',
    });
  }
}