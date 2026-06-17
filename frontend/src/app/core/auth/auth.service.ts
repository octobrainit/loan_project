import { computed, inject, Injectable, signal, Signal } from '@angular/core';
import { OAuthService } from 'angular-oauth2-oidc';

import { authCodeFlowConfig } from './auth-config';

interface KeycloakIdentityClaims {
  readonly name?: string;
  readonly preferred_username?: string;
  readonly email?: string;
}

/**
 * Thin wrapper around {@link OAuthService} exposing the small surface the
 * application needs: an initial silent login sequence, a transparent
 * "Login with Google" entry point, logout, and reactive authentication state.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly oauthService = inject(OAuthService);

  private readonly authenticated = signal<boolean>(false);
  private readonly identityClaims = signal<KeycloakIdentityClaims | null>(null);

  /** Reactive flag reflecting whether a valid access token is currently held. */
  readonly isAuthenticated: Signal<boolean> = this.authenticated.asReadonly();

  /** Best-effort display name derived from the Keycloak identity claims. */
  readonly userName: Signal<string> = computed(() => {
    const claims = this.identityClaims();
    return claims?.name ?? claims?.preferred_username ?? claims?.email ?? '';
  });

  /**
   * Configures the OAuth client and attempts to restore an existing session.
   * Resolves once the login state is known (whether or not the user is signed
   * in) so the bootstrap flow can proceed deterministically.
   */
  async runInitialLoginSequence(): Promise<void> {
    this.oauthService.configure(authCodeFlowConfig);
    this.oauthService.setupAutomaticSilentRefresh();

    try {
      await this.oauthService.loadDiscoveryDocumentAndTryLogin();
    } catch {
      // Discovery may be unreachable in local dev (e.g. Keycloak not running);
      // fall back to an unauthenticated state rather than blocking bootstrap.
      this.syncState();
      return;
    }

    this.syncState();
  }

  /**
   * Starts the login flow, hinting Keycloak to delegate straight to Google so
   * the realm login screen is skipped (transparent login).
   */
  loginWithGoogle(): void {
    this.oauthService.initLoginFlow(undefined, { kc_idp_hint: 'google' });
  }

  /** Ends the Keycloak session and clears local tokens. */
  logout(): void {
    this.oauthService.logOut();
  }

  /** Current bearer access token, or the empty string when not signed in. */
  get accessToken(): string {
    return this.oauthService.getAccessToken() ?? '';
  }

  private syncState(): void {
    const valid = this.oauthService.hasValidAccessToken();
    this.authenticated.set(valid);
    this.identityClaims.set(
      valid ? (this.oauthService.getIdentityClaims() as KeycloakIdentityClaims | null) : null,
    );
  }
}
