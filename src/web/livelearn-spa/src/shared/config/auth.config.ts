// Keycloak realm and the public SPA client from src/infrastructure/keycloak/livelearn-realm.json.
export const authConfig = {
  issuer: 'http://localhost:8080/realms/livelearn',
  clientId: 'livelearn-spa',
  scope: 'openid profile email',
  callbackPath: '/auth/callback',
} as const;
