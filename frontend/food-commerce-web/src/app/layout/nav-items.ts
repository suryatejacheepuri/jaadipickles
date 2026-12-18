import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NavigationItem } from '../core/catalog/catalog.models';

@Component({
  selector: 'jp-nav-item',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    @if (item().children.length) {
      <div class="nav-flyout">
        <a class="header__nav-link" [routerLink]="categoryLink()" (click)="navigate.emit()">{{ item().name }}</a>
        <div class="nav-flyout__panel" role="group" [attr.aria-label]="item().name + ' subcategories'">
          @for (child of item().children; track child.id) {
            <a class="nav-flyout__link" [routerLink]="['/categories', child.slug]" (click)="navigate.emit()">{{ child.name }}</a>
          }
        </div>
      </div>
    } @else {
      <a class="header__nav-link" [routerLink]="categoryLink()" (click)="navigate.emit()">{{ item().name }}</a>
    }
  `,
  styles: `
    :host {
      display: contents;
    }
    .nav-flyout {
      position: relative;
      display: inline-flex;
    }
    .nav-flyout__panel {
      position: absolute;
      top: calc(100% + 0.35rem);
      left: 0;
      display: none;
      min-width: 12rem;
      padding: var(--jp-space-2);
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-md);
      background: var(--jp-color-surface);
      box-shadow: var(--jp-shadow-sm);
      z-index: var(--jp-z-overlay);
    }
    .nav-flyout:hover .nav-flyout__panel,
    .nav-flyout:focus-within .nav-flyout__panel {
      display: grid;
      gap: var(--jp-space-1);
    }
    .nav-flyout__link {
      padding: var(--jp-space-2) var(--jp-space-3);
      border-radius: var(--jp-radius-sm);
      color: var(--jp-color-text);
      text-decoration: none;
      font-size: var(--jp-text-sm);
      &:hover {
        background: var(--jp-color-bg-subtle);
      }
    }
    .header__nav-link {
      padding: var(--jp-space-2) var(--jp-space-3);
      border-radius: var(--jp-radius-pill);
      color: var(--jp-color-text-secondary);
      font-size: var(--jp-text-sm);
      font-weight: var(--jp-weight-semibold);
      text-decoration: none;
    }
  `,
})
export class NavItem {
  readonly item = input.required<NavigationItem>();
  readonly navigate = output<void>();

  protected categoryLink(): string[] {
    return ['/categories', this.item().slug];
  }
}

@Component({
  selector: 'jp-mobile-nav-item',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    <a [routerLink]="['/categories', item().slug]" (click)="navigate.emit()">{{ item().name }}</a>
    @if (item().children.length) {
      <div class="drawer__children">
        @for (child of item().children; track child.id) {
          <a [routerLink]="['/categories', child.slug]" (click)="navigate.emit()">{{ child.name }}</a>
        }
      </div>
    }
  `,
  styles: `
    :host {
      display: grid;
      gap: var(--jp-space-2);
    }
    .drawer__children {
      display: grid;
      gap: var(--jp-space-1);
      padding-left: var(--jp-space-4);
      font-size: var(--jp-text-sm);
    }
    a {
      min-height: 44px;
      display: flex;
      align-items: center;
      color: var(--jp-color-text);
      text-decoration: none;
      font-weight: var(--jp-weight-semibold);
    }
  `,
})
export class MobileNavItem {
  readonly item = input.required<NavigationItem>();
  readonly navigate = output<void>();
}