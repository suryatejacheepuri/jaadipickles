import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { EmptyState } from '../../shared/ui/feedback';

@Component({
  selector: 'jp-not-found-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [EmptyState, Button, RouterLink],
  template: `
    <div class="jp-container" style="max-width: 640px; padding-block: 4rem">
      <jp-empty-state heading="We couldn't find that page" description="The link may be broken or the page may have moved.">
        <a jpButton routerLink="/">Back to home</a>
      </jp-empty-state>
    </div>
  `,
})
export class NotFoundPage {
  constructor() {
    inject(SeoService).setPage({ title: 'Page not found', noindex: true });
  }
}
