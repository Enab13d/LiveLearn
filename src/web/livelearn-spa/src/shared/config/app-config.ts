import { InjectionToken } from '@angular/core';
import { environment } from './environment';

export interface AppConfig {
  // the gateway's origin; empty for the app's own origin (nginx serves both in production)
  readonly gatewayUrl: string;
}

// The app's deployment settings. Defaults to the build's environment file; a test or a provider in
// app.config can replace it, e.g. with settings loaded at startup.
export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG', {
  providedIn: 'root',
  factory: () => environment,
});
