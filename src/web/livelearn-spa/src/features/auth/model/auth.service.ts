import { DOCUMENT, inject, Service } from '@angular/core';
import { SessionService } from '@entities/session';
import { UserStore } from '@entities/user';
import { authConfig } from '@shared/config';
import * as oidc from 'openid-client';

// Survives the redirect to Keycloak and back; holds no tokens.
interface PendingLogin {
  codeVerifier: string;
  state: string;
  returnUrl: string;
  silent: boolean;
}

const pendingLoginKey = 'livelearn.auth.pending-login';
// Set while signed in, so a reload knows to restore the session silently; holds no tokens.
const signedInKey = 'livelearn.auth.signed-in';
const refreshLeadMs = 30_000;

@Service()
export class AuthService {
  private readonly session = inject(SessionService);
  private readonly user = inject(UserStore);
  private readonly location = inject(DOCUMENT).location;
  private configuration?: Promise<oidc.Configuration>;
  private refreshTimer?: ReturnType<typeof setTimeout>;

  /**
   * Redirects to Keycloak (Authorization Code + PKCE); the callback page returns to `returnUrl`.
   * Never resolves: the page is leaving, so callers (guards, initializers) keep waiting instead of rendering.
   */
  async login(returnUrl: string, silent = false): Promise<never> {
    const config = await this.config();
    const codeVerifier = oidc.randomPKCECodeVerifier();
    const state = oidc.randomState();
    const pending: PendingLogin = { codeVerifier, state, returnUrl, silent };
    sessionStorage.setItem(pendingLoginKey, JSON.stringify(pending));

    this.location.assign(
      oidc.buildAuthorizationUrl(config, {
        redirect_uri: this.location.origin + authConfig.callbackPath,
        scope: authConfig.scope,
        code_challenge: await oidc.calculatePKCECodeChallenge(codeVerifier),
        code_challenge_method: 'S256',
        state,
        ...(silent && { prompt: 'none' }),
      }),
    );
    return new Promise<never>(() => {});
  }

  /** On startup, restores the session of a user who was signed in before the reload, without a login form. */
  async restore(): Promise<void> {
    if (
      !sessionStorage.getItem(signedInKey) ||
      this.location.pathname === authConfig.callbackPath
    ) {
      return;
    }
    try {
      await this.login(this.location.pathname + this.location.search + this.location.hash, true);
    } catch (error) {
      // Keycloak is unreachable: start signed out rather than fail the app's startup
      console.error('Session restore failed', error);
      sessionStorage.removeItem(signedInKey);
    }
  }

  /** Exchanges the code Keycloak redirected back with and returns the URL the login started from. */
  async completeLogin(callbackUrl: URL): Promise<string> {
    const pending = this.takePendingLogin();
    if (!pending) {
      throw new Error('No login is in progress.');
    }

    let tokens: Awaited<ReturnType<typeof oidc.authorizationCodeGrant>>;
    try {
      tokens = await oidc.authorizationCodeGrant(await this.config(), callbackUrl, {
        pkceCodeVerifier: pending.codeVerifier,
        expectedState: pending.state,
        idTokenExpected: true,
      });
    } catch (error) {
      if (!pending.silent) {
        throw error;
      }
      // the Keycloak session is gone (login_required): continue signed out; a protected page asks to sign in
      sessionStorage.removeItem(signedInKey);
      return pending.returnUrl;
    }

    const claims = tokens.claims();
    if (!claims || !tokens.id_token) {
      throw new Error('Keycloak returned no ID token.');
    }
    this.startSession(claims.sub, tokens, tokens.id_token, tokens.refresh_token);
    sessionStorage.setItem(signedInKey, 'true');
    void this.user.load(); // once per sign-in, not per refresh; the store keeps its own error state
    return pending.returnUrl;
  }

  /** Clears the session and ends the Keycloak SSO session, which redirects back to the app root. */
  async logout(): Promise<void> {
    // clear first, so the user is signed out of the app even if Keycloak is unreachable
    const idToken = this.session.current()?.idToken;
    this.clearSession();
    const config = await this.config();

    this.location.assign(
      oidc.buildEndSessionUrl(config, {
        post_logout_redirect_uri: this.location.origin + '/',
        ...(idToken && { id_token_hint: idToken }),
      }),
    );
  }

  private async refresh(): Promise<void> {
    const current = this.session.current();
    try {
      if (!current?.refreshToken) {
        throw new Error('Keycloak issued no refresh token.');
      }
      const tokens = await oidc.refreshTokenGrant(await this.config(), current.refreshToken);
      if (this.session.current() !== current) {
        return; // signed out while the refresh was in flight
      }
      // Keycloak may omit tokens it does not rotate; the previous ones stay valid then
      this.startSession(
        current.userId,
        tokens,
        tokens.id_token ?? current.idToken,
        tokens.refresh_token ?? current.refreshToken,
      );
    } catch (error) {
      if (this.session.current() !== current) {
        return; // signed out while the refresh was in flight
      }
      console.error('Token refresh failed', error);
      this.clearSession();
      await this.login(this.location.pathname + this.location.search + this.location.hash);
    }
  }

  private startSession(
    userId: string,
    tokens: oidc.TokenEndpointResponseHelpers & { access_token: string },
    idToken: string,
    refreshToken: string | undefined,
  ): void {
    const expiresAt = Date.now() + (tokens.expiresIn() ?? 0) * 1000;
    this.session.start({
      userId,
      accessToken: tokens.access_token,
      idToken,
      refreshToken,
      expiresAt,
    });

    clearTimeout(this.refreshTimer);
    // halfway through at the latest, so a short-lived token can't make refreshes run back to back
    const lifetimeMs = expiresAt - Date.now();
    this.refreshTimer = setTimeout(
      () => this.refresh(),
      Math.max(lifetimeMs - refreshLeadMs, lifetimeMs / 2),
    );
  }

  private clearSession(): void {
    clearTimeout(this.refreshTimer);
    sessionStorage.removeItem(signedInKey);
    this.session.clear();
    this.user.clear();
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
