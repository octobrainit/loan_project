import { inject } from '@angular/core';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';

import { environment } from '../../../environments/environment';
import { extractApiErrorMessages } from './api-error-messages';

const SNACK_BAR_DURATION_MS = 6000;

/**
 * Intercepts failed API responses and surfaces RFC 7807 `errors` messages (or a
 * sensible fallback) through a {@link MatSnackBar}. Shown at the top of the
 * viewport so it stays visible even when a dialog is open. The original error is
 * re-thrown so callers (e.g. dialogs) can still react and render errors inline.
 */
export const apiErrorInterceptor: HttpInterceptorFn = (request, next) => {
  const snackBar = inject(MatSnackBar);

  const isApiRequest = request.url.startsWith(environment.apiUrl);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (isApiRequest && error instanceof HttpErrorResponse) {
        snackBar.open(extractApiErrorMessages(error).join(' '), 'Dismiss', {
          duration: SNACK_BAR_DURATION_MS,
          panelClass: ['app-snackbar', 'app-error-snackbar'],
          verticalPosition: 'top',
        });
      }
      return throwError(() => error);
    }),
  );
};
