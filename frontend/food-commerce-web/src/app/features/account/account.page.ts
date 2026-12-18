import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { API_BASE_URL } from '../../core/api/api';
import { UserProfile } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { SeoService } from '../../core/seo/seo.service';
import { Card } from '../../shared/ui/brand';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';

type LoadState = 'loading' | 'ready' | 'error';

@Component({
  selector: 'jp-account-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Card, Button, Alert, ErrorState, Skeleton, Icon, RouterLink],
  template: `
    <div class="jp-container account">
      <header class="account__head">
        <p class="jp-eyebrow">My account</p>
        <h1 class="jp-h1">Your details</h1>
      </header>

      @switch (state()) {
        @case ('loading') {
          <jp-card aria-busy="true" aria-label="Loading your details">
            <div class="profile">
              @for (row of [1, 2, 3]; track row) {
                <div class="profile__row">
                  <jp-skeleton width="96px" height="14px" />
                  <jp-skeleton width="60%" height="20px" />
                </div>
              }
            </div>
          </jp-card>
        }
        @case ('error') {
          <jp-error-state description="We couldn't load your account details." (retry)="load()" />
        }
        @case ('ready') {
          @if (profile(); as p) {
            @if (!p.emailVerified) {
              <jp-alert tone="warning" heading="Please verify your email">
                We sent a link to {{ p.email }}. Didn't get it?
                <button jpButton variant="ghost" size="sm" type="button" [loading]="resending()" (click)="resend()">Resend link</button>
              </jp-alert>
            }
            <jp-card>
              <dl class="profile">
                <div class="profile__row"><dt>Name</dt><dd>{{ p.fullName }}</dd></div>
                <div class="profile__row">
                  <dt>Email</dt>
                  <dd>
                    {{ p.email }}
                    @if (p.emailVerified) {
                      <span class="badge"><jp-icon name="check" [size]="14" [strokeWidth]="2" /> Verified</span>
                    }
                  </dd>
                </div>
                <div class="profile__row"><dt>Mobile</dt><dd>{{ p.mobileNumber }}</dd></div>
              </dl>
            </jp-card>
          }
        }
      }

      <div class="account__actions">
        <a jpButton routerLink="/account/orders" data-testid="account-orders-link">My orders</a>
        @if (canAccessAdmin()) {
          <a jpButton routerLink="/admin" data-testid="account-admin-link">Administration</a>
        }
        <button jpButton variant="secondary" type="button" [loading]="signingOut()" (click)="signOut()">
          <jp-icon name="log-out" [size]="18" /> Sign out
        </button>
      </div>
    </div>
  `,
  styles: `
    .account {
      display: grid;
      gap: var(--jp-space-6);
      max-width: 720px;
      padding-block: var(--jp-space-12);
    }
    .account__head {
      display: grid;
      gap: var(--jp-space-2);
    }
    .profile {
      display: grid;
      gap: var(--jp-space-5);
      margin: 0;
    }
    .profile__row {
      display: grid;
      gap: var(--jp-space-1);
    }
    dt {
      font-size: var(--jp-text-xs);
      font-weight: var(--jp-weight-semibold);
      letter-spacing: 0.08em;
      text-transform: uppercase;
      color: var(--jp-color-text-muted);
    }
    dd {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--jp-space-2);
      margin: 0;
      font-size: var(--jp-text-body-lg);
    }
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 2px 10px;
      border-radius: var(--jp-radius-pill);
      background: var(--jp-color-success-soft);
      color: var(--jp-color-success);
      font-size: var(--jp-text-xs);
      font-weight: var(--jp-weight-semibold);
    }
  `,
})
export class AccountPage implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toasts = inject(ToastService);

  protected readonly canAccessAdmin = computed(() => {
    const roles = this.profile()?.roles ?? this.auth.user()?.roles ?? [];
    return roles.includes('Admin') || roles.includes('CatalogManager') || roles.includes('OrderManager');
  });

  protected readonly state = signal<LoadState>('loading');
  protected readonly profile = signal<UserProfile | null>(null);
  protected readonly signingOut = signal(false);
  protected readonly resending = signal(false);

  constructor() {
    inject(SeoService).setPage({ title: 'My account', noindex: true });
  }

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.state.set('loading');
    this.http.get<UserProfile>(`${this.api}/account/me`).subscribe({
      next: (profile) => {
        this.profile.set(profile);
        this.state.set('ready');
      },
      error: () => this.state.set('error'),
    });
  }

  protected resend(): void {
    this.resending.set(true);
    this.auth.resendVerification().subscribe({
      next: () => {
        this.resending.set(false);
        this.toasts.success('Verification link sent. Please check your inbox.');
      },
      error: () => {
        this.resending.set(false);
        this.toasts.error('We could not send the link right now. Please try again shortly.');
      },
    });
  }

  protected signOut(): void {
    this.signingOut.set(true);
    this.auth.logout().subscribe(() => {
      this.toasts.show('You have been signed out.');
      void this.router.navigateByUrl('/');
    });
  }
}