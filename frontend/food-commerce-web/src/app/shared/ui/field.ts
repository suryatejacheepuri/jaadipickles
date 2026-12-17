import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  Directive,
  ElementRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { Icon } from './icon';

let nextId = 0;

/**
 * Form field shell: label, optional hint, error message and prefix/suffix adornments around a
 * projected native control marked with `jpInput`. Wires up `id`, `aria-describedby` and
 * `aria-invalid` so screen readers announce hints and errors.
 */
@Component({
  selector: 'jp-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  host: { class: 'jp-field', '[class.jp-field--invalid]': '!!error()' },
  template: `
    <div class="jp-field__label-row">
      <label class="jp-field__label" [attr.for]="controlId">
        {{ label() }}
        @if (optional()) {
          <span class="jp-field__optional">Optional</span>
        }
      </label>
      <ng-content select="[jpFieldAction]" />
    </div>
    <div class="jp-field__control" [class.jp-field__control--prefixed]="hasPrefix()">
      <ng-content select="[jpPrefix]" />
      <ng-content />
      <ng-content select="[jpSuffix]" />
    </div>
    @if (error(); as message) {
      <p class="jp-field__error" [id]="errorId" role="alert">
        <jp-icon name="alert-circle" [size]="16" />
        <span>{{ message }}</span>
      </p>
    } @else if (hint()) {
      <p class="jp-field__hint" [id]="hintId">{{ hint() }}</p>
    }
    <ng-content select="[jpFieldFooter]" />
  `,
  styleUrl: './field.scss',
})
export class Field {
  readonly label = input.required<string>();
  readonly hint = input<string | null>(null);
  readonly error = input<string | null>(null);
  readonly optional = input(false, { transform: booleanAttribute });
  readonly hasPrefix = input(false, { transform: booleanAttribute });

  readonly controlId = `jp-field-${nextId++}`;
  readonly hintId = `${this.controlId}-hint`;
  readonly errorId = `${this.controlId}-error`;

  readonly describedBy = computed(() => (this.error() ? this.errorId : this.hint() ? this.hintId : null));
}

@Directive({
  selector: 'input[jpInput], textarea[jpInput], select[jpInput]',
  host: {
    class: 'jp-input',
    '[id]': 'field?.controlId ?? null',
    '[attr.aria-describedby]': 'field?.describedBy() ?? null',
    '[attr.aria-invalid]': 'field?.error() ? "true" : null',
  },
})
export class Input {
  protected readonly field = inject(Field, { optional: true });
  readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
}

/** Toggles a password input between masked and visible text. */
@Component({
  selector: 'button[jpPasswordToggle]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  host: {
    type: 'button',
    class: 'jp-password-toggle',
    '[attr.aria-label]': 'visible() ? "Hide password" : "Show password"',
    '[attr.aria-pressed]': 'visible()',
    '(click)': 'toggle()',
  },
  template: `<jp-icon [name]="visible() ? 'eye-off' : 'eye'" [size]="20" />`,
  styles: `
    :host {
      position: absolute;
      inset-block: 0;
      right: 4px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 44px;
      border: 0;
      border-radius: var(--jp-radius-sm);
      background: transparent;
      color: var(--jp-color-text-muted);
      cursor: pointer;
    }
    :host(:hover) {
      color: var(--jp-color-text);
    }
    :host(:focus-visible) {
      outline: none;
      box-shadow: var(--jp-shadow-focus);
    }
  `,
})
export class PasswordToggle {
  readonly target = input.required<HTMLInputElement>({ alias: 'jpPasswordToggle' });
  protected readonly visible = signal(false);

  protected toggle(): void {
    this.visible.update((v) => !v);
    this.target().type = this.visible() ? 'text' : 'password';
  }
}
