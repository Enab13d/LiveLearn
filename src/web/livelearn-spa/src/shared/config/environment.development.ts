import type { IEnvironment } from './environment.token';

// `ng serve` runs on :4200 while nginx (in front of the gateway) runs on :80, so calls are cross-origin.
export const environment: IEnvironment = {
  gatewayUrl: 'http://localhost',
};
