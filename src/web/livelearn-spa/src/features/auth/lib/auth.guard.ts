import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { SessionService } from '@entities/session';
import { AuthService } from '../model/auth.service';

/** Lets signed-in users in; sends everyone else to Keycloak and back to the URL they asked for. */
export const authGuard: CanMatchFn = () => {
  if (inject(SessionService).isAuthenticated()) {
    return true;
  }
  const router = inject(Router);
  const target = router.currentNavigation()?.extractedUrl;
  return inject(AuthService).login(target ? router.serializeUrl(target) : '/');
};
