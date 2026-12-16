import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  computed,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideNgIconsConfig } from '@ng-icons/core';
import { SessionService } from '@entities/session';
import { authInterceptor, AuthService } from '@features/auth';
import { HUB_ACCESS_TOKEN } from '@shared/config';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideAppInitializer(() => inject(AuthService).restore()),
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor])),
    provideNgIconsConfig({ size: 'var(--app-icon-size)' }),
    {
      provide: HUB_ACCESS_TOKEN,
      useFactory: () => {
        const session = inject(SessionService);
        return computed(() => session.current()?.accessToken);
      },
    },
  ],
};
