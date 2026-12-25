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
    <article class="about jp-container">
      <header class="about__hero">
        <div class="about__copy">
          <p class="jp-eyebrow">About Jaadi Pickles</p>
          <h1 class="jp-h1">Heritage recipes, honest ingredients</h1>
          <p class="jp-lead">
            We are a family-owned kitchen in South India crafting pickles, podis and snacks in small batches. Every
            recipe comes from home — not a factory line.
          </p>
        </div>
        <figure class="about__figure">
          <img
            src="/images/brand/kitchen-jars-1200.jpg"
            alt="Glass jars of pickles and preserves on a wooden kitchen table"
            width="1200"
            height="900"
            loading="eager"
            decoding="async"
          />
        </figure>
      </header>
      <jp-card class="about__panel">
        <h2 class="jp-h2">How we work</h2>
        <ul class="about__list">
          <li>Sun-drying and stone-grinding where the recipe calls for it, never shortcuts for scale.</li>
          <li>Cold-pressed oils and spice sourcing from trusted farms we have worked with for years.</li>
          <li>Limited weekly production so shelves reflect what is actually fresh.</li>
        </ul>
        <a jpButton routerLink="/shop">Browse the shop</a>
      </jp-card>
    </article>
  `,
  styles: `
    .about {
      padding-block: var(--jp-space-10) var(--jp-space-12);
    }
    .about__hero {
      display: grid;
      gap: var(--jp-space-8);
      align-items: center;
      margin-bottom: var(--jp-space-10);
    }
    @media (min-width: 768px) {
      .about__hero {
        grid-template-columns: 1fr 1.05fr;
        gap: var(--jp-space-12);
      }
    }
    .about__copy {
      display: grid;
      gap: var(--jp-space-4);
    }
    .about__figure {
      margin: 0;
      overflow: hidden;
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-lg);
      aspect-ratio: 4 / 3;

      img {
        width: 100%;
        height: 100%;
        object-fit: cover;
      }
    }
    .about__panel {
      display: grid;
      gap: var(--jp-space-4);
      max-width: 40rem;
    }
    .about__list {
      margin: 0;
      padding-left: 1.2rem;
      display: grid;
      gap: var(--jp-space-2);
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