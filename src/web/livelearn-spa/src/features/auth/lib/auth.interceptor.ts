import { HttpInterceptorFn } from '@angular/common/http';
import { DOCUMENT, inject } from '@angular/core';
import { SessionService } from '@entities/session';

// The gateway is served from the app's own origin (nginx) under /{service}/api/...
const gatewayApiPath = /^\/[a-z]+\/api\//;

/** Attaches the access token to gateway requests only, never to Keycloak or third parties. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const accessToken = inject(SessionService).current()?.accessToken;
  const document = inject(DOCUMENT);
  const url = new URL(request.url, document.baseURI);
  const isGatewayRequest = url.origin === document.location.origin && gatewayApiPath.test(url.pathname);

  return accessToken && isGatewayRequest
    ? next(request.clone({ setHeaders: { Authorization: `Bearer ${accessToken}` } }))
    : next(request);
};
