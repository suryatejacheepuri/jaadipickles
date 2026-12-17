import { booleanAttribute, ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Spinner } from './spinner';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'accent' | 'danger';
export type ButtonSize = 'sm' | 'md' | 'lg';

/**
 * Button styles for native `<button>` and `<a>` elements, keeping native semantics and keyboard
 * behaviour. `loading` disables the control and announces the busy state.
 */
@Component({
  selector: 'button[jpButton], a[jpButton]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Spinner],
  host: {
    class: 'jp-button',
    '[class.jp-button--primary]': 'variant() === "primary"',
    '[class.jp-button--secondary]': 'variant() === "secondary"',
    '[class.jp-button--ghost]': 'variant() === "ghost"',
    '[class.jp-button--accent]': 'variant() === "accent"',
    '[class.jp-button--danger]': 'variant() === "danger"',
    '[class.jp-button--sm]': 'size() === "sm"',
    '[class.jp-button--lg]': 'size() === "lg"',
    '[class.jp-button--block]': 'block()',
    '[class.jp-button--loading]': 'loading()',
    '[attr.aria-busy]': 'loading() || null',
    '[attr.aria-disabled]': 'loading() || null',
  },
  template: `
    @if (loading()) {
      <jp-spinner class="jp-button__spinner" [size]="18" [decorative]="true" />
    }
    <span class="jp-button__label"><ng-content /></span>
  `,
  styleUrl: './button.scss',
})
export class Button {
  readonly variant = input<ButtonVariant>('primary');
  readonly size = input<ButtonSize>('md');
  readonly block = input(false, { transform: booleanAttribute });
  readonly loading = input(false, { transform: booleanAttribute });
}
