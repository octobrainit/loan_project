import { inject } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';

import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

/**
 * Attaches the Keycloak bearer token to requests targeting the application API
 * only. Requests to other origins (e.g. the Keycloak discovery/token endpoints,
 * which the OAuth library handles itself) are left untouched.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const token = authService.accessToken;

  const isApiRequest = request.url.startsWith(environment.apiUrl);
  if (!isApiRequest || !token) {
    return next(request);
  }

  const authorizedRequest = request.clone({
    setHeaders: { Authorization: `Bearer ${token}` },
  });
  return next(authorizedRequest);
};
