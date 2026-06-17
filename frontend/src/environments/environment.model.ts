/**
 * Shared environment type definitions.
 *
 * Kept in a dedicated module (never swapped by `fileReplacements`) so both the
 * production and development environment files can import the contract without
 * a circular self-import after the build-time file replacement.
 */
export interface KeycloakEnvironment {
  readonly issuer: string;
  readonly clientId: string;
}

export interface AppEnvironment {
  readonly production: boolean;
  readonly apiUrl: string;
  readonly keycloak: KeycloakEnvironment;
}
