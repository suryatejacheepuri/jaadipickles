import { ChangeDetectionStrategy, Component, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Icon, IconName } from './icon';

export type ToastTone = 'info' | 'success' | 'danger';

export interface Toast {
  readonly id: number;
  readonly tone: ToastTone;
  readonly message: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private nextId = 1;
  private readonly _toasts = signal<readonly Toast[]>([]);
  readonly toasts = this._toasts.asReadonly();

  show(message: string, tone: ToastTone = 'info', durationMs = 5000): void {
    if (!this.isBrowser) {
      return;
    }

    const toast: Toast = { id: this.nextId++, tone, message };
    this._toasts.update((list) => [...list.slice(-2), toast]);
    setTimeout(() => this.dismiss(toast.id), durationMs);
  }

  success(message: string): void {
    this.show(message, 'success');
  }

  error(message: string): void {
    this.show(message, 'danger', 7000);
  }

  dismiss(id: number): void {
    this._toasts.update((list) => list.filter((t) => t.id !== id));
  }
}

const TOAST_ICON: Record<ToastTone, IconName> = { info: 'info', success: 'check-circle', danger: 'alert-circle' };

/** Renders queued toasts in a polite live region (bottom-centre on mobile, bottom-right on desktop). */
@Component({
  selector: 'jp-toast-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="jp-toasts" aria-live="polite" aria-relevant="additions">
      @for (toast of toasts.toasts(); track toast.id) {
        <div class="jp-toast" [class]="'jp-toast jp-toast--' + toast.tone" role="status">
          <jp-icon [name]="icon[toast.tone]" [size]="20" />
          <p>{{ toast.message }}</p>
          <button type="button" class="jp-toast__close" aria-label="Dismiss notification" (click)="toasts.dismiss(toast.id)">
            <jp-icon name="x" [size]="16" />
          </button>
        </div>
      }
    </div>
  `,
  styles: `
    .jp-toasts {
      position: fixed;
      z-index: var(--jp-z-toast);
      inset-inline: var(--jp-space-4);
      bottom: max(var(--jp-space-4), env(safe-area-inset-bottom));
      display: grid;
      gap: var(--jp-space-2);
      justify-items: center;
      pointer-events: none;
    }
    @media (min-width: 768px) {
      .jp-toasts {
        inset-inline: auto var(--jp-space-6);
        bottom: var(--jp-space-6);
        justify-items: end;
      }
    }
    .jp-toast {
      display: flex;
      align-items: center;
      gap: var(--jp-space-3);
      width: min(100%, 400px);
      padding: var(--jp-space-3) var(--jp-space-3) var(--jp-space-3) var(--jp-space-4);
      border-radius: var(--jp-radius-md);
      background: var(--jp-green-900);
      color: var(--jp-cream-50);
      box-shadow: var(--jp-shadow-md);
      font-size: var(--jp-text-sm);
      pointer-events: auto;
      animation: jp-toast-in var(--jp-duration-slow) var(--jp-ease-out);
    }
    .jp-toast p {
      flex: 1;
    }
    .jp-toast--success jp-icon {
      color: #9fd3ad;
    }
    .jp-toast--danger {
      background: var(--jp-chilli-700);
    }
    .jp-toast__close {
      display: grid;
      place-items: center;
      width: 32px;
      height: 32px;
      border: 0;
      border-radius: 50%;
      background: transparent;
      color: inherit;
      cursor: pointer;
    }
    .jp-toast__close:hover {
      background: rgb(255 255 255 / 12%);
    }
    @keyframes jp-toast-in {
      from {
        opacity: 0;
        transform: translateY(8px);
      }
    }
  `,
})
export class ToastHost {
  protected readonly toasts = inject(ToastService);
  protected readonly icon = TOAST_ICON;
}
