import { HttpErrorResponse } from '@angular/common/http';

import { ProblemDetails } from './problem-details.model';

const GENERIC_ERROR = 'Something went wrong. Please try again.';
const OFFLINE_ERROR =
  'Unable to reach the server. Please check your connection and try again.';

/**
 * Extracts user-facing messages from a failed API response. Prefers the RFC 7807
 * `errors` array (domain/validation messages such as
 * "Payment exceeds the current balance."), then falls back to `detail`, then
 * `title`, then a sensible generic message. Always returns at least one message.
 */
export function extractApiErrorMessages(error: HttpErrorResponse): readonly string[] {
  const problem = error.error as ProblemDetails | string | null | undefined;

  if (problem && typeof problem === 'object') {
    const errors = problem.errors?.filter((message): message is string => Boolean(message));
    if (errors && errors.length > 0) {
      return errors;
    }
    if (problem.detail) {
      return [problem.detail];
    }
    if (problem.title) {
      return [problem.title];
    }
  }

  if (typeof problem === 'string' && problem.trim().length > 0) {
    return [problem];
  }

  if (error.status === 0) {
    return [OFFLINE_ERROR];
  }

  return [GENERIC_ERROR];
}
