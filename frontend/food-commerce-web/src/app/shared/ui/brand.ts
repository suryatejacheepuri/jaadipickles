import { booleanAttribute, ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Wordmark: a stylised jar ("jaadi" in Telugu) beside the brand name. */
@Component({
  selector: 'jp-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.jp-logo--inverse]': 'inverse()' },
  template: `
    <svg class="jp-logo__mark" viewBox="0 0 40 40" aria-hidden="true" focusable="false">
      <rect x="12" y="4" width="16" height="5" rx="1.5" fill="currentColor" opacity="0.85" />
      <path d="M10.5 10h19l2 4.5V32a4 4 0 0 1-4 4h-15a4 4 0 0 1-4-4V14.5z" fill="none" stroke="currentColor" stroke-width="2" />
      <path d="M12 21.5c3.2-2 6.3 2 9.5 0s5.8-1.8 7 0" fill="none" stroke="var(--jp-color-accent)" stroke-width="2" stroke-linecap="round" />
      <circle cx="16" cy="28" r="1.6" fill="var(--jp-color-accent)" />
      <circle cx="22" cy="29.5" r="1.2" fill="var(--jp-color-accent)" />
      <circle cx="25.5" cy="26.5" r="1" fill="var(--jp-color-accent)" />
    </svg>
    <span class="jp-logo__text">
      <span class="jp-logo__name">Jaadi</span>
      <span class="jp-logo__tag">Pickles</span>
    </span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 10px;
      color: var(--jp-color-primary);
    }
    :host(.jp-logo--inverse) {
      color: var(--jp-cream-50);
    }
    .jp-logo__mark {
      width: 34px;
      height: 34px;
    }
    .jp-logo__text {
      display: grid;
      line-height: 1;
    }
    .jp-logo__name {
      font-family: var(--jp-font-display);
      font-size: 1.5rem;
      font-weight: 600;
      letter-spacing: -0.01em;
      font-variation-settings: 'SOFT' 100, 'opsz' 48;
    }
    .jp-logo__tag {
      margin-top: 3px;
      font-size: 0.625rem;
      font-weight: 700;
      letter-spacing: 0.32em;
      text-transform: uppercase;
      opacity: 0.8;
    }
  `,
})
export class Logo {
  readonly inverse = input(false, { transform: booleanAttribute });
}

/** Bordered content surface. Elevation is expressed with a hairline border, not heavy shadow. */
@Component({
  selector: 'jp-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.jp-card--padded]': 'padded()' },
  template: '<ng-content />',
  styles: `
    :host {
      display: block;
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-lg);
      background: var(--jp-color-surface);
      box-shadow: var(--jp-shadow-xs);
    }
    :host(.jp-card--padded) {
      padding: clamp(1.25rem, 1rem + 1.5vw, 2rem);
    }
  `,
})
export class Card {
  readonly padded = input(true, { transform: booleanAttribute });
}
