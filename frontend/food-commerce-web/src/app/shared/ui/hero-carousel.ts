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
import { Button } from './button';
import { Icon } from './icon';

@Component({
  selector: 'jp-hero-carousel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Icon],
  template: `
    <section class="hero" [attr.aria-label]="ariaLabel()" [attr.aria-roledescription]="slides().length > 1 ? 'carousel' : null">
      @for (slide of slides(); track slide.id; let i = $index) {
        @if (i === index()) {
          <div class="hero__slide" [attr.aria-hidden]="false">
            <picture>
              @if (slide.mobileImageUrl; as mobile) {
                <source media="(max-width: 767px)" [srcset]="mobile" />
              }
              <img
                class="hero__image"
                [src]="slide.desktopImageUrl"
                [alt]="slide.altText"
                width="1440"
                height="560"
                fetchpriority="high"
                decoding="async"
              />
            </picture>
            <div class="hero__veil" aria-hidden="true"></div>
            <div class="hero__copy jp-container">
              @if (primaryHeading()) {
                <h1 class="hero__title jp-display">{{ slide.title }}</h1>
              } @else {
                <h2 class="hero__title jp-display">{{ slide.title }}</h2>
              }
              @if (slide.subtitle) {
                <p class="hero__subtitle jp-lead">{{ slide.subtitle }}</p>
              }
              @if (slide.callToActionText && slide.linkUrl; as link) {
                @if (isInternal(link)) {
                  <a jpButton size="lg" [routerLink]="internalPath(link)" [queryParams]="internalQuery(link)">
                    {{ slide.callToActionText }}
                    <jp-icon name="arrow-right" [size]="18" />
                  </a>
                } @else {
                  <a jpButton size="lg" [href]="link">{{ slide.callToActionText }}</a>
                }
              }
            </div>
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

  protected isInternal(url: string): boolean {
    return url.startsWith('/');
  }

  protected internalPath(url: string): string {
    return url.split('?')[0];
  }

  protected internalQuery(url: string): Record<string, string> | undefined {
    if (!url.includes('?')) {
      return undefined;
    }
    const qs = url.split('?')[1];
    const params: Record<string, string> = {};
    for (const part of qs.split('&')) {
      const [key, value] = part.split('=');
      if (key) {
        params[decodeURIComponent(key)] = decodeURIComponent(value ?? '');
      }
    }
    return params;
  }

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