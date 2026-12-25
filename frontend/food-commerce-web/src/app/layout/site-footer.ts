import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { toApiProblem } from '../core/api/api';
import { CatalogService } from '../core/catalog/catalog.service';
import { emailAddress } from '../shared/validation/validators';
import { Alert } from '../shared/ui/feedback';
import { Button } from '../shared/ui/button';
import { Logo } from '../shared/ui/brand';
import { Field, Input } from '../shared/ui/field';

/** Global commerce footer: navigation, newsletter, editorial photography. */
@Component({
  selector: 'jp-site-footer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, ReactiveFormsModule, Logo, Button, Field, Input, Alert],
  template: `
    <footer class="site-footer">
      <div class="jp-container site-footer__grid">
        <div class="site-footer__brand">
          <jp-logo inverse />
          <p class="site-footer__tagline jp-small">Small-batch pickles, podis and snacks from South India.</p>
          <div class="site-footer__photo" aria-hidden="true">
            <img
              src="/images/brand/spice-spoons-1200.jpg"
              alt=""
              width="640"
              height="420"
              loading="lazy"
              decoding="async"
            />
          </div>
        </div>
        <div class="site-footer__links">
          <h2 class="site-footer__heading">Shop</h2>
          <ul>
            <li><a routerLink="/shop">All products</a></li>
            @for (item of catalog.navigation(); track item.id) {
              <li><a [routerLink]="['/categories', item.slug]">{{ item.name }}</a></li>
            }
          </ul>
        </div>
        <div class="site-footer__links">
          <h2 class="site-footer__heading">Company</h2>
          <ul>
            <li><a routerLink="/about">About us</a></li>
            <li><a routerLink="/contact">Contact</a></li>
            <li><a routerLink="/auth/login">Sign in</a></li>
            <li><a routerLink="/account">My account</a></li>
          </ul>
        </div>
        <div class="site-footer__newsletter">
          <h2 class="site-footer__heading">Newsletter</h2>
          <p class="jp-small">New batches, seasonal drops and recipes in your inbox.</p>
          <form [formGroup]="newsletter" (ngSubmit)="submitNewsletter()">
            <jp-field label="Email address" [error]="newsletterError()">
              <input jpInput type="email" formControlName="email" autocomplete="email" />
            </jp-field>
            <button jpButton type="submit" [loading]="newsletterBusy()" [disabled]="newsletterBusy()">Subscribe</button>
          </form>
          @if (newsletterSuccess()) {
            <jp-alert tone="success" heading="You are on the list">We will write when the next batch is ready.</jp-alert>
          }
        </div>
      </div>
      <div class="jp-container site-footer__bottom">
        <p class="jp-small">&copy; {{ year }} Jaadi Pickles. All rights reserved.</p>
        <p class="jp-small site-footer__credit">
          Photography via <a href="https://unsplash.com/license" rel="noopener noreferrer">Unsplash</a>
        </p>
      </div>
    </footer>
  `,
  styleUrl: './site-footer.scss',
})
export class SiteFooter {
  protected readonly catalog = inject(CatalogService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly year = new Date().getFullYear();

  protected readonly newsletter = this.fb.nonNullable.group({
    email: ['', [Validators.required, emailAddress]],
  });
  protected readonly newsletterBusy = signal(false);
  protected readonly newsletterError = signal<string | null>(null);
  protected readonly newsletterSuccess = signal(false);

  protected submitNewsletter(): void {
    this.newsletter.markAllAsTouched();
    this.newsletterError.set(null);
    if (this.newsletter.invalid) {
      const email = this.newsletter.controls.email;
      this.newsletterError.set(email.errors?.['email'] ? 'Enter a valid email address.' : 'Email is required.');
      return;
    }
    this.newsletterBusy.set(true);
    this.catalog
      .subscribeNewsletter({ email: this.newsletter.controls.email.value.trim() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.newsletterBusy.set(false);
          this.newsletterSuccess.set(true);
          this.newsletter.reset();
        },
        error: (err) => {
          this.newsletterBusy.set(false);
          const problem = toApiProblem(err);
          this.newsletterError.set(problem.fieldErrors['email']?.[0] ?? problem.title);
        },
      });
  }
}