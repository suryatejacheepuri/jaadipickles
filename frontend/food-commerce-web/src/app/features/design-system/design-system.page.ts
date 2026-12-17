import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { SeoService } from '../../core/seo/seo.service';
import { Card, Logo } from '../../shared/ui/brand';
import { Button } from '../../shared/ui/button';
import { Dialog } from '../../shared/ui/dialog';
import { Alert, EmptyState, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input, PasswordToggle } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { PasswordStrength } from '../../shared/ui/password-strength';
import { ToastService } from '../../shared/ui/toast';

/** Living reference for the design system (noindex). Used for visual acceptance reviews. */
@Component({
  selector: 'jp-design-system-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Card, Logo, Button, Dialog, Alert, EmptyState, ErrorState, Skeleton, Field, Input, PasswordToggle, Icon, PasswordStrength],
  templateUrl: './design-system.page.html',
  styleUrl: './design-system.page.scss',
})
export class DesignSystemPage {
  protected readonly toasts = inject(ToastService);
  protected readonly dialogOpen = signal(false);
  protected readonly demoPassword = signal('Mango&Chi');

  protected readonly colors = [
    { name: 'Cream 50 · page', token: '--jp-cream-50' },
    { name: 'Cream 100 · subtle', token: '--jp-cream-100' },
    { name: 'Cream 200', token: '--jp-cream-200' },
    { name: 'Green 800 · primary', token: '--jp-green-800' },
    { name: 'Green 900', token: '--jp-green-900' },
    { name: 'Green 100', token: '--jp-green-100' },
    { name: 'Turmeric 500 · accent', token: '--jp-turmeric-500' },
    { name: 'Turmeric 100', token: '--jp-turmeric-100' },
    { name: 'Chilli 600 · danger', token: '--jp-chilli-600' },
    { name: 'Ink 900 · text', token: '--jp-ink-900' },
    { name: 'Ink 500 · muted', token: '--jp-ink-500' },
    { name: 'Ink 200 · border', token: '--jp-ink-200' },
  ];

  protected readonly typeScale = [
    { label: 'Display', cls: 'jp-display', sample: 'Made slowly, shared generously' },
    { label: 'H1', cls: 'jp-h1', sample: 'Andhra avakaya, sun-ripened' },
    { label: 'H2', cls: 'jp-h2', sample: 'Bestselling podis' },
    { label: 'H3', cls: 'jp-h3', sample: 'Gongura pickle · 500 g' },
  ];

  constructor() {
    inject(SeoService).setPage({ title: 'Design system', noindex: true });
  }
}
