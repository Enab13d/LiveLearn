import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { SessionService } from '@entities/session';

/** Lets signed-out visitors in; sends signed-in users to the catalog. */
export const onlyAnonymousGuard: CanMatchFn = () =>
  !inject(SessionService).isAuthenticated() || inject(Router).parseUrl('/courses');
