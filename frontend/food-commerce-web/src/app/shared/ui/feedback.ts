import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Button } from './button';
import { Icon, IconName } from './icon';

export type AlertTone = 'info' | 'success' | 'warning' | 'danger';

const TONE_ICON: Record<AlertTone, IconName> = {
  info: 'info',
  success: 'check-circle',
  warning: 'alert',
  danger: 'alert-circle',
};

/** Inline message banner. Danger alerts use role="alert" so they are announced immediately. */
@Component({
  selector: 'jp-alert',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  host: {
    class: 'jp-alert',
    '[class]': '"jp-alert jp-alert--" + tone()',
    '[attr.role]': 'tone() === "danger" ? "alert" : "status"',
  },
  template: `
    <jp-icon class="jp-alert__icon" [name]="icon()" [size]="20" />
    <div class="jp-alert__body">
      @if (heading()) {
        <p class="jp-alert__title">{{ heading() }}</p>
      }
      <div class="jp-alert__content"><ng-content /></div>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      gap: var(--jp-space-3);
      padding: var(--jp-space-3) var(--jp-space-4);
      border: 1px solid transparent;
      border-radius: var(--jp-radius-md);
      font-size: var(--jp-text-sm);
      line-height: var(--jp-leading-snug);
    }
    .jp-alert__icon {
      margin-top: 1px;
    }
    .jp-alert__body {
      display: grid;
      gap: 2px;
    }
    .jp-alert__title {
      font-weight: var(--jp-weight-semibold);
    }
    :host(.jp-alert--info) {
      background: var(--jp-color-info-soft);
      border-color: var(--jp-cream-300);
      color: var(--jp-color-text);
    }
    :host(.jp-alert--success) {
      background: var(--jp-color-success-soft);
      border-color: #c5dbcb;
      color: var(--jp-green-900);
    }
    :host(.jp-alert--warning) {
      background: var(--jp-color-accent-soft);
      border-color: var(--jp-turmeric-200);
      color: #5c3f0c;
    }
    :host(.jp-alert--danger) {
      background: var(--jp-color-danger-soft);
      border-color: #efc5be;
      color: var(--jp-chilli-700);
    }
  `,
})
export class Alert {
  readonly tone = input<AlertTone>('info');
  readonly heading = input<string | null>(null);
  protected readonly icon = computed(() => TONE_ICON[this.tone()]);
}

/** Placeholder block shown while content loads. Matches final layout to avoid layout shift. */
@Component({
  selector: 'jp-skeleton',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    'aria-hidden': 'true',
    '[style.width]': 'width()',
    '[style.height]': 'height()',
    '[style.border-radius]': 'radius()',
  },
  template: '',
  styles: `
    :host {
      display: block;
      background: linear-gradient(90deg, var(--jp-cream-100) 0%, var(--jp-cream-200) 50%, var(--jp-cream-100) 100%);
      background-size: 200% 100%;
      animation: jp-shimmer 1.4s ease-in-out infinite;
    }
    @keyframes jp-shimmer {
      from {
        background-position: 100% 0;
      }
      to {
        background-position: -100% 0;
      }
    }
    @media (prefers-reduced-motion: reduce) {
      :host {
        animation: none;
      }
    }
  `,
})
export class Skeleton {
  readonly width = input('100%');
  readonly height = input('1rem');
  readonly radius = input('var(--jp-radius-sm)');
}

/** Friendly "nothing here yet" state with an optional call to action slot. */
@Component({
  selector: 'jp-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="jp-state__icon"><jp-icon [name]="icon()" [size]="28" /></div>
    <h3 class="jp-state__title">{{ heading() }}</h3>
    @if (description()) {
      <p class="jp-state__text">{{ description() }}</p>
    }
    <div class="jp-state__actions"><ng-content /></div>
  `,
  styleUrl: './state.scss',
})
export class EmptyState {
  readonly heading = input.required<string>();
  readonly description = input<string | null>(null);
  readonly icon = input<IconName>('jar');
}

/** Recoverable failure state with a retry action. */
@Component({
  selector: 'jp-error-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, Button],
  host: { role: 'alert', class: 'jp-state--error' },
  template: `
    <div class="jp-state__icon"><jp-icon name="alert-circle" [size]="28" /></div>
    <h3 class="jp-state__title">{{ heading() }}</h3>
    <p class="jp-state__text">{{ description() }}</p>
    <div class="jp-state__actions">
      <button jpButton variant="secondary" size="sm" type="button" (click)="retry.emit()">
        <span>Try again</span>
      </button>
      <ng-content />
    </div>
  `,
  styleUrl: './state.scss',
})
export class ErrorState {
  readonly heading = input('Something went wrong');
  readonly description = input('We could not load this right now. Please check your connection and try again.');
  readonly retry = output<void>();
}
