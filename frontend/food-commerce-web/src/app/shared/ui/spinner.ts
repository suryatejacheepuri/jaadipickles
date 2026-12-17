import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'jp-spinner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'progressbar',
    '[attr.aria-label]': 'label()',
    '[attr.aria-hidden]': 'decorative() ? "true" : null',
    '[style.--jp-spinner-size.px]': 'size()',
  },
  template: `<svg viewBox="0 0 24 24" fill="none">
    <circle cx="12" cy="12" r="9" stroke="currentColor" stroke-opacity="0.22" stroke-width="2.5" />
    <path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" />
  </svg>`,
  styles: `
    :host {
      display: inline-flex;
      width: var(--jp-spinner-size, 20px);
      height: var(--jp-spinner-size, 20px);
    }
    svg {
      width: 100%;
      height: 100%;
      animation: jp-spin 0.8s linear infinite;
    }
    @keyframes jp-spin {
      to {
        transform: rotate(360deg);
      }
    }
    @media (prefers-reduced-motion: reduce) {
      svg {
        animation-duration: 2.4s;
      }
    }
  `,
})
export class Spinner {
  readonly size = input(20);
  readonly label = input('Loading');
  /** When the spinner sits inside a control that already announces its busy state. */
  readonly decorative = input(false);
}
