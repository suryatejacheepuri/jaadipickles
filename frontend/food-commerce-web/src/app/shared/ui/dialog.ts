import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  input,
  model,
  PLATFORM_ID,
  viewChild,
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Icon } from './icon';

let nextDialogId = 0;

/**
 * Modal dialog built on the native `<dialog>` element: focus trapping, Escape to close, inert
 * background and top-layer stacking come from the platform instead of custom code.
 */
@Component({
  selector: 'jp-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <dialog #dialog class="jp-dialog" [attr.aria-labelledby]="titleId" (close)="open.set(false)" (click)="onBackdropClick($event)">
      <div class="jp-dialog__panel">
        <header class="jp-dialog__header">
          <h2 class="jp-dialog__title" [id]="titleId">{{ heading() }}</h2>
          <button type="button" class="jp-dialog__close" aria-label="Close dialog" (click)="open.set(false)">
            <jp-icon name="x" [size]="20" />
          </button>
        </header>
        <div class="jp-dialog__body"><ng-content /></div>
        <footer class="jp-dialog__footer"><ng-content select="[jpDialogActions]" /></footer>
      </div>
    </dialog>
  `,
  styleUrl: './dialog.scss',
})
export class Dialog {
  readonly heading = input.required<string>();
  readonly open = model(false);

  protected readonly titleId = `jp-dialog-title-${nextDialogId++}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  constructor() {
    effect(() => {
      if (!this.isBrowser) {
        return;
      }

      const el = this.dialog().nativeElement;
      if (this.open() && !el.open) {
        el.showModal();
      } else if (!this.open() && el.open) {
        el.close();
      }
    });
  }

  protected onBackdropClick(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) {
      this.open.set(false);
    }
  }
}
