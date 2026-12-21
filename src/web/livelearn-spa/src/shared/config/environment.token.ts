import { InjectionToken } from '@angular/core';
import { environment } from './environment';

// The app's deployment settings, one environment file per build (angular.json fileReplacements).
export interface IEnvironment {
  // the gateway's origin; empty for the app's own origin (nginx serves both in production)
  readonly gatewayUrl: string;
}

// Inject this, never the environment constant, so a test or a provider in app.config can replace
// it, e.g. with settings loaded at startup.
export const ENVIRONMENT = new InjectionToken<IEnvironment>('Environment', {
  providedIn: 'root',
  factory: () => environment,
});
