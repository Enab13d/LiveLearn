import { DOCUMENT, inject, Service } from '@angular/core';
import { SessionService } from '@entities/session';
import { authConfig } from '@shared/config';
import * as oidc from 'openid-client';

// Survives the redirect to Keycloak and back; holds no tokens.
interface PendingLogin {
  codeVerifier: string;
  state: string;
  returnUrl: string;
}

const pendingLoginKey = 'livelearn.auth.pending-login';

@Service()
export class AuthService {
  private readonly session = inject(SessionService);
  private readonly location = inject(DOCUMENT).location;
  private configuration?: Promise<oidc.Configuration>;

  /** Redirects to Keycloak (Authorization Code + PKCE); the callback page returns to `returnUrl`. */
  async login(returnUrl: string): Promise<void> {
    const config = await this.config();
    const codeVerifier = oidc.randomPKCECodeVerifier();
    const state = oidc.randomState();
    const pending: PendingLogin = { codeVerifier, state, returnUrl };
    sessionStorage.setItem(pendingLoginKey, JSON.stringify(pending));

    this.location.assign(
      oidc.buildAuthorizationUrl(config, {
        redirect_uri: this.location.origin + authConfig.callbackPath,
        scope: authConfig.scope,
        code_challenge: await oidc.calculatePKCECodeChallenge(codeVerifier),
        code_challenge_method: 'S256',
        state,
      }),
    );
  }

  /** Exchanges the code Keycloak redirected back with and returns the URL the login started from. */
  async completeLogin(callbackUrl: URL): Promise<string> {
    const pending = this.takePendingLogin();
    if (!pending) {
      throw new Error('No login is in progress.');
    }

    const tokens = await oidc.authorizationCodeGrant(await this.config(), callbackUrl, {
      pkceCodeVerifier: pending.codeVerifier,
      expectedState: pending.state,
      idTokenExpected: true,
    });
    const claims = tokens.claims();
    if (!claims || !tokens.id_token) {
      throw new Error('Keycloak returned no ID token.');
    }

    this.session.start({
      userId: claims.sub,
      accessToken: tokens.access_token,
      idToken: tokens.id_token,
      refreshToken: tokens.refresh_token,
      expiresAt: Date.now() + (tokens.expiresIn() ?? 0) * 1000,
    });
    return pending.returnUrl;
  }

  /** Clears the session and ends the Keycloak SSO session, which redirects back to the app root. */
  async logout(): Promise<void> {
    // clear first, so the user is signed out of the app even if Keycloak is unreachable
    const idToken = this.session.current()?.idToken;
    this.session.clear();
    const config = await this.config();

    this.location.assign(
      oidc.buildEndSessionUrl(config, {
        post_logout_redirect_uri: this.location.origin + '/',
        ...(idToken && { id_token_hint: idToken }),
      }),
    );
  }

  private config(): Promise<oidc.Configuration> {
    const issuer = new URL(authConfig.issuer);
    this.configuration ??= oidc
      .discovery(issuer, authConfig.clientId, undefined, oidc.None(), {
        // the local Keycloak is plain HTTP
        execute: issuer.protocol === 'http:' ? [oidc.allowInsecureRequests] : [],
      })
      .catch((error: unknown) => {
        this.configuration = undefined;
        throw error;
      });
    return this.configuration;
  }

  private takePendingLogin(): PendingLogin | null {
    const value = sessionStorage.getItem(pendingLoginKey);
    sessionStorage.removeItem(pendingLoginKey);
    return value ? (JSON.parse(value) as PendingLogin) : null;
  }
}
