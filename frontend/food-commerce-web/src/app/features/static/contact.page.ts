import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CatalogService } from '../../core/catalog/catalog.service';
import { toApiProblem } from '../../core/api/api';
import { SeoService } from '../../core/seo/seo.service';
import { emailAddress } from '../../shared/validation/validators';
import { Alert } from '../../shared/ui/feedback';
import { Button } from '../../shared/ui/button';
import { Card } from '../../shared/ui/brand';
import { Field, Input } from '../../shared/ui/field';

@Component({
  selector: 'jp-contact-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Button, Card, Field, Input, Alert],
  template: `
    <article class="jp-container static-page">
      <p class="jp-eyebrow">Contact</p>
      <h1 class="jp-h1">Talk to our kitchen team</h1>
      <p class="jp-lead">
        Questions about ingredients, bulk orders or delivery? Send a note and we respond within two business days.
      </p>
      <jp-card>
        <form [formGroup]="form" (ngSubmit)="submit()" class="contact-form" data-testid="contact-form">
          <jp-field label="Your name" [error]="fieldError('name')">
            <input jpInput formControlName="name" autocomplete="name" data-testid="contact-name" />
          </jp-field>
          <jp-field label="Email" [error]="fieldError('email')">
            <input jpInput type="email" formControlName="email" autocomplete="email" data-testid="contact-email" />
          </jp-field>
          <jp-field label="Message" [error]="fieldError('message')">
            <textarea
              class="jp-textarea"
              rows="5"
              formControlName="message"
              data-testid="contact-message"
            ></textarea>
          </jp-field>
          @if (submitError()) {
            <jp-alert tone="danger" [heading]="submitError()!" />
          }
          <button jpButton type="submit" [loading]="busy()" data-testid="contact-submit">Send message</button>
        </form>
        @if (sent()) {
          <jp-alert tone="success" heading="Message received" data-testid="contact-success">
            We will reply to your email shortly.
          </jp-alert>
        }
      </jp-card>
      <p class="jp-small jp-muted static-page__meta">
        Prefer WhatsApp? Message us at <strong>+91 90000 00000</strong> (demo number for Phase 2; replace before launch).
      </p>
    </article>
  `,
  styles: `
    .static-page {
      padding-block: var(--jp-space-10) var(--jp-space-16);
      max-width: 40rem;
    }
    .contact-form {
      display: grid;
      gap: var(--jp-space-4);
    }
    .static-page__meta {
      margin-top: var(--jp-space-6);
    }
    .jp-textarea {
      width: 100%;
      padding: var(--jp-space-3);
      border: 1px solid var(--jp-color-border-strong);
      border-radius: var(--jp-radius-sm);
      font: inherit;
      background: var(--jp-color-surface);
      min-height: 120px;
      resize: vertical;
    }
  `,
})
export class ContactPage {
  private readonly fb = inject(FormBuilder);
  private readonly catalog = inject(CatalogService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly busy = signal(false);
  protected readonly sent = signal(false);
  protected readonly submitError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    email: ['', [Validators.required, emailAddress]],
    message: ['', [Validators.required, Validators.minLength(10)]],
  });

  constructor() {
    inject(SeoService).setPage({
      title: 'Contact',
      description: 'Contact Jaadi Pickles for orders, bulk requests and product questions.',
      canonicalPath: '/contact',
    });
  }

  protected fieldError(control: 'name' | 'email' | 'message'): string | null {
    const c = this.form.controls[control];
    if (!c.touched && !c.dirty) {
      return null;
    }
    if (c.hasError('required')) {
      return 'This field is required.';
    }
    if (c.hasError('email')) {
      return 'Enter a valid email address.';
    }
    if (c.hasError('minlength')) {
      return 'Please add a little more detail.';
    }
    return null;
  }

  protected submit(): void {
    this.form.markAllAsTouched();
    this.submitError.set(null);
    if (this.form.invalid) {
      return;
    }
    this.busy.set(true);
    this.sent.set(false);
    const value = this.form.getRawValue();
    this.catalog
      .submitContact({
        name: value.name.trim(),
        email: value.email.trim(),
        message: value.message.trim(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.sent.set(true);
          this.form.reset();
        },
        error: (err) => {
          this.busy.set(false);
          const problem = toApiProblem(err);
          const fieldMessages = Object.values(problem.fieldErrors).flat();
          this.submitError.set(fieldMessages[0] ?? problem.title);
        },
      });
  }
}