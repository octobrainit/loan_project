import { AppEnvironment } from './environment.model';

/**
 * Production environment configuration.
 *
 * The build replaces this file according to the active configuration declared
 * in angular.json (`fileReplacements`). Values mirror the development file so a
 * production build remains functional against the same local infrastructure.
 */
export const environment: AppEnvironment = {
  production: true,
  apiUrl: 'http://localhost:5080',
  keycloak: {
    issuer: 'http://localhost:8080/realms/fundo',
    clientId: 'fundo-spa',
  },
};
