import { HttpInterceptorFn } from '@angular/common/http';
import { DOCUMENT, inject } from '@angular/core';
import { SessionService } from '@entities/session';
import { ENVIRONMENT } from '@shared/config';

// Gateway APIs live under /{service}/api/... at ENVIRONMENT's gatewayUrl (empty: the app's own origin).
const gatewayApiPath = /^\/[a-z]+\/api\//;

/** Attaches the access token to gateway requests only, never to Keycloak or third parties. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const accessToken = inject(SessionService).current()?.accessToken;
  const document = inject(DOCUMENT);
  const url = new URL(request.url, document.baseURI);
  const gatewayOrigin = new URL(inject(ENVIRONMENT).gatewayUrl, document.baseURI).origin;
  const isGatewayRequest = url.origin === gatewayOrigin && gatewayApiPath.test(url.pathname);

  return accessToken && isGatewayRequest
    ? next(request.clone({ setHeaders: { Authorization: `Bearer ${accessToken}` } }))
    : next(request);
};
