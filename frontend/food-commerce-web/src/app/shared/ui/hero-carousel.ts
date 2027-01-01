import { isPlatformBrowser } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  OnInit,
  PLATFORM_ID,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Banner } from '../../core/catalog/catalog.models';
import { isInternalStorefrontLink, parseStorefrontLink } from '../../core/routing/storefront-link';
import { CatalogImage } from './catalog-image';
import { Icon } from './icon';

@Component({
  selector: 'jp-hero-carousel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, CatalogImage, Icon],
  template: `
    <section class="hero" [attr.aria-label]="ariaLabel()" [attr.aria-roledescription]="slides().length > 1 ? 'carousel' : null">
      @for (slide of slides(); track slide.id; let i = $index) {
        @if (i === index()) {
          <div class="hero__slide" [attr.aria-hidden]="false">
            @if (slide.linkUrl; as link) {
              @if (isInternalStorefrontLink(link)) {
                @let nav = storefrontLink(link);
                <a
                  class="hero__link"
                  [routerLink]="nav.path"
                  [queryParams]="nav.query"
                  [attr.aria-label]="slide.altText || slide.callToActionText || 'View collection'"
                >
                  <jp-catalog-image
                    class="hero__image"
                    [src]="slide.desktopImageUrl || slide.mobileImageUrl || ''"
                    [alt]="slide.altText"
                    [width]="1440"
                    [height]="280"
                    priority
                  />
                </a>
              } @else {
                <a
                  class="hero__link"
                  [href]="link"
                  [attr.aria-label]="slide.altText || slide.callToActionText || 'View collection'"
                >
                  <jp-catalog-image
                    class="hero__image"
                    [src]="slide.desktopImageUrl || slide.mobileImageUrl || ''"
                    [alt]="slide.altText"
                    [width]="1440"
                    [height]="280"
                    priority
                  />
                </a>
              }
            } @else {
              <jp-catalog-image
                class="hero__image"
                [src]="slide.desktopImageUrl || slide.mobileImageUrl || ''"
                [alt]="slide.altText"
                [width]="1440"
                [height]="280"
                priority
              />
            }
            <div class="hero__veil" aria-hidden="true"></div>
          </div>
        }
      }
      @if (slides().length > 1) {
        <div class="hero__controls jp-container">
          <button type="button" class="hero__control" (click)="prev()" aria-label="Previous slide">
            <jp-icon name="arrow-left" [size]="20" />
          </button>
          <button type="button" class="hero__control" (click)="next()" aria-label="Next slide">
            <jp-icon name="arrow-right" [size]="20" />
          </button>
        </div>
        <ol class="hero__dots" aria-label="Slide pagination">
          @for (slide of slides(); track slide.id; let i = $index) {
            <li>
              <button
                type="button"
                class="hero__dot"
                [class.hero__dot--active]="i === index()"
                (click)="goTo(i)"
                [attr.aria-label]="'Go to slide ' + (i + 1)"
                [attr.aria-current]="i === index() ? 'true' : null"
              ></button>
            </li>
          }
        </ol>
      }
    </section>
  `,
  styleUrl: './hero-carousel.scss',
})
export class HeroCarousel implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly slides = input.required<readonly Banner[]>();
  readonly ariaLabel = input('Featured collections');
  /** When false, slide titles render as h2 so another h1 can own the page. */
  readonly primaryHeading = input(true);

  protected readonly index = signal(0);
  private timer: ReturnType<typeof setInterval> | null = null;

  ngOnInit(): void {
    if (!this.isBrowser || this.slides().length <= 1) {
      return;
    }
    const reduced = globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    if (reduced) {
      return;
    }
    this.timer = setInterval(() => this.next(), 7000);
    this.destroyRef.onDestroy(() => this.clearTimer());
  }

  protected readonly storefrontLink = parseStorefrontLink;
  protected readonly isInternalStorefrontLink = isInternalStorefrontLink;

  protected prev(): void {
    const len = this.slides().length;
    this.index.update((i) => (i - 1 + len) % len);
    this.restartTimer();
  }

  protected next(): void {
    const len = this.slides().length;
    this.index.update((i) => (i + 1) % len);
    this.restartTimer();
  }

  protected goTo(i: number): void {
    this.index.set(i);
    this.restartTimer();
  }

  private restartTimer(): void {
    if (!this.timer) {
      return;
    }
    clearInterval(this.timer);
    this.timer = setInterval(() => this.next(), 7000);
  }

  private clearTimer(): void {
    if (this.timer) {
      clearInterval(this.timer);
      this.timer = null;
    }
  }
}