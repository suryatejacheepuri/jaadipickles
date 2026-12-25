import { booleanAttribute, ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Icon } from './icon';
import { passwordRequirements } from '../validation/validators';

/** Password policy meter with an optional compact disclosure UI for signup. */
@Component({
  selector: 'jp-password-strength',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="meter" aria-hidden="true">
      @for (step of [1, 2, 3, 4]; track step) {
        <span class="meter__bar" [class.meter__bar--on]="score() >= step" [attr.data-level]="level()"></span>
      }
    </div>
    @if (compact()) {
      <p class="meter__label" aria-live="polite">
        @if (score() === 0) {
          At least 10 characters with upper, lower, number and symbol.
        } @else if (remaining() === 0) {
          Password strength: <strong>ready to use</strong>
        } @else {
          Password strength: <strong>{{ label() }}</strong> &mdash; {{ remaining() }} more
          {{ remaining() === 1 ? 'requirement' : 'requirements' }}
        }
      </p>
      <details class="rules-disclosure">
        <summary>View password requirements</summary>
        <ul class="rules">
          @for (rule of rules(); track rule.label) {
            <li [class.rules__item--met]="rule.met">
              <jp-icon [name]="rule.met ? 'check' : 'x'" [size]="14" [strokeWidth]="2" />
              <span>{{ rule.label }}<span class="jp-visually-hidden">{{ rule.met ? ' (met)' : ' (not met)' }}</span></span>
            </li>
          }
        </ul>
      </details>
    } @else {
      <p class="meter__label" aria-live="polite">
        Password strength: <strong>{{ label() }}</strong>
      </p>
      <ul class="rules rules--grid">
        @for (rule of rules(); track rule.label) {
          <li [class.rules__item--met]="rule.met">
            <jp-icon [name]="rule.met ? 'check' : 'x'" [size]="14" [strokeWidth]="2" />
            <span>{{ rule.label }}<span class="jp-visually-hidden">{{ rule.met ? ' (met)' : ' (not met)' }}</span></span>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host {
      display: grid;
      gap: var(--jp-space-2);
    }
    .meter {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 4px;
    }
    .meter__bar {
      height: 4px;
      border-radius: 2px;
      background: var(--jp-color-border);
      transition: background-color var(--jp-duration-base) var(--jp-ease-out);
    }
    .meter__bar--on[data-level='weak'] {
      background: var(--jp-color-danger);
    }
    .meter__bar--on[data-level='fair'] {
      background: var(--jp-color-accent);
    }
    .meter__bar--on[data-level='strong'] {
      background: var(--jp-color-success);
    }
    .meter__label {
      margin: 0;
      font-size: var(--jp-text-xs);
      line-height: var(--jp-leading-snug);
      color: var(--jp-color-text-muted);
    }
    .rules-disclosure {
      font-size: var(--jp-text-xs);
      color: var(--jp-color-text-muted);

      summary {
        cursor: pointer;
        font-weight: var(--jp-weight-semibold);
        color: var(--jp-color-primary);
        list-style: none;

        &::-webkit-details-marker {
          display: none;
        }
      }
    }
    .rules {
      display: grid;
      gap: 4px;
      margin: var(--jp-space-2) 0 0;
      padding: 0;
      list-style: none;
      font-size: var(--jp-text-xs);
      color: var(--jp-color-text-muted);
    }
    .rules--grid {
      grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
      gap: 4px var(--jp-space-4);
      margin: 0;
    }
    .rules li {
      display: flex;
      align-items: center;
      gap: 6px;
    }
    .rules__item--met {
      color: var(--jp-color-success);
    }
  `,
})
export class PasswordStrength {
  readonly password = input<string>('');
  readonly compact = input(false, { transform: booleanAttribute });

  protected readonly rules = computed(() => passwordRequirements(this.password() ?? ''));
  protected readonly remaining = computed(() => this.rules().filter((r) => !r.met).length);
  protected readonly score = computed(() => {
    const met = this.rules().filter((r) => r.met).length;
    const len = (this.password() ?? '').length;
    if (len === 0) return 0;
    if (met <= 2) return 1;
    if (met <= 4) return 2;
    return len >= 14 ? 4 : 3;
  });
  protected readonly level = computed(() => (this.score() <= 1 ? 'weak' : this.score() === 2 ? 'fair' : 'strong'));
  protected readonly label = computed(() =>
    this.score() === 0 ? 'not set' : ['', 'weak', 'fair', 'good', 'strong'][this.score()],
  );
}