import { AppEnvironment } from './environment.model';

/**
 * Development environment configuration. Selected by the `development` build
 * configuration via the `fileReplacements` entry in angular.json.
 */
export const environment: AppEnvironment = {
  production: false,
  apiUrl: 'http://localhost:5080',
  keycloak: {
    issuer: 'http://localhost:8080/realms/fundo',
    clientId: 'fundo-spa',
  },
};
