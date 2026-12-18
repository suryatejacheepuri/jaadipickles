import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon } from './icon';

@Component({
  selector: 'jp-section-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon],
  template: `
    <header class="section-header">
      @if (eyebrow()) {
        <p class="jp-eyebrow">{{ eyebrow() }}</p>
      }
      <div class="section-header__row">
        <h2 class="section-header__title jp-h2">{{ title() }}</h2>
        @if (linkUrl(); as url) {
          <a class="section-header__link" [routerLink]="url">
            <span>{{ linkLabel() ?? 'View all' }}</span>
            <jp-icon name="arrow-right" [size]="16" />
          </a>
        }
      </div>
      @if (description()) {
        <p class="section-header__desc jp-lead">{{ description() }}</p>
      }
    </header>
  `,
  styles: `
    .section-header {
      display: grid;
      gap: var(--jp-space-2);
      margin-bottom: var(--jp-space-6);
    }
    .section-header__row {
      display: flex;
      flex-wrap: wrap;
      align-items: baseline;
      justify-content: space-between;
      gap: var(--jp-space-3);
    }
    .section-header__title {
      margin: 0;
    }
    .section-header__link {
      display: inline-flex;
      align-items: center;
      gap: var(--jp-space-1);
      font-size: var(--jp-text-sm);
      font-weight: var(--jp-weight-semibold);
      text-decoration: none;
      color: var(--jp-color-primary);
      min-height: 44px;
      padding-inline: var(--jp-space-1);
    }
    .section-header__desc {
      max-width: 60ch;
      margin: 0;
    }
  `,
})
export class SectionHeader {
  readonly eyebrow = input<string | null>(null);
  readonly title = input.required<string>();
  readonly description = input<string | null>(null);
  readonly linkUrl = input<string | string[] | null>(null);
  readonly linkLabel = input<string | null>(null);
}