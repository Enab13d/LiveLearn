import type { IEnvironment } from './environment.token';

// Production: nginx serves the app and the gateway from one origin, so API URLs stay relative.
// `ng serve` swaps in environment.development.ts (angular.json fileReplacements).
export const environment: IEnvironment = {
  gatewayUrl: '',
};
