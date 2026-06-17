import { AuthConfig } from 'angular-oauth2-oidc';

import { environment } from '../../../environments/environment';

/**
 * OpenID Connect configuration for the Keycloak `fundo` realm.
 *
 * Uses Authorization Code flow with PKCE. `requireHttps` is disabled because the
 * take-home runs entirely over plain HTTP in local development.
 */
export const authCodeFlowConfig: AuthConfig = {
  issuer: environment.keycloak.issuer,
  clientId: environment.keycloak.clientId,
  redirectUri: window.location.origin,
  postLogoutRedirectUri: window.location.origin,
  responseType: 'code',
  scope: 'openid profile email',
  requireHttps: false,
  showDebugInformation: !environment.production,
};
