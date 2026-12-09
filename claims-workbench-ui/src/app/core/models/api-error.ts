/**
 * The one error shape every component deals with. The error interceptor turns every failed HTTP call
 * (an API ProblemDetails body, a network failure or an unexpected body) into this.
 */
export interface ApiError {
  /** HTTP status. 0 means the API couldn't be reached at all. */
  status: number;
  /** Short, user-facing message. */
  message: string;
  /** Longer explanation from ProblemDetails.detail, if any. */
  detail?: string;
  /** Machine-readable reason from ProblemDetails.code, e.g. 'StaleVersion', 'InvalidTransition', 'DatabaseUnavailable'. */
  code?: string;
  /** Field-level validation messages from a 400 ValidationProblemDetails. */
  fieldErrors?: Record<string, string[]>;
  /** Matches the server log entry. Shown so users can quote it. */
  traceId?: string;
}

export function isApiError(value: unknown): value is ApiError {
  return typeof value === 'object' && value !== null && 'status' in value && 'message' in value;
}

/** True when the claim changed on the server since we loaded it, so the UI should offer a reload. */
export function isStaleVersion(error: ApiError): boolean {
  return error.status === 409 && error.code === 'StaleVersion';
}
