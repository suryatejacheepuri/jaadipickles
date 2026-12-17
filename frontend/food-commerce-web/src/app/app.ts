import { afterNextRender, ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { ToastHost } from './shared/ui/toast';

@Component({
  selector: 'jp-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, ToastHost],
  template: `
    <a class="jp-skip-link" href="#main">Skip to content</a>
    <router-outlet />
    <jp-toast-host />
  `,
})
export class App {
  constructor() {
    const auth = inject(AuthService);
    // Restores a returning visitor's session without blocking the first paint or hydration.
    afterNextRender(() => void auth.ensureInitialized());
  }
}
