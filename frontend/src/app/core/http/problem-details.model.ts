/**
 * RFC 7807 Problem Details payload as returned by the backend. The API augments
 * the standard shape with an `errors` array carrying human-readable validation
 * or domain messages that should be surfaced to the user.
 */
export interface ProblemDetails {
  readonly type?: string;
  readonly title?: string;
  readonly status?: number;
  readonly detail?: string;
  readonly instance?: string;
  readonly errors?: readonly string[];
}
