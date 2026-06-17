import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideZoneChangeDetection,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideAnimations } from '@angular/platform-browser/animations';
import { provideOAuthClient } from 'angular-oauth2-oidc';

import { routes } from './app.routes';
import { AuthService } from './core/auth/auth.service';
import { authInterceptor } from './core/auth/auth.interceptor';
import { apiErrorInterceptor } from './core/http/api-error.interceptor';

/**
 * Root application configuration. Runs the initial OAuth login sequence before
 * the app stabilises so route guards observe the correct authentication state,
 * and registers the auth + error HTTP interceptors.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes),
    provideAnimations(),
    provideHttpClient(withInterceptors([authInterceptor, apiErrorInterceptor])),
    provideOAuthClient({
      resourceServer: {
        allowedUrls: [],
        sendAccessToken: false,
      },
    }),
    provideAppInitializer(() => inject(AuthService).runInitialLoginSequence()),
  ],
};
