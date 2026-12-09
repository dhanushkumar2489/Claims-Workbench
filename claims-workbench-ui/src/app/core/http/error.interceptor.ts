import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ApiError } from '../models/api-error';

/**
 * Turns every failed HTTP call into an {@link ApiError}, so components never need to understand
 * HttpErrorResponse or ProblemDetails. It doesn't show anything itself: each screen decides how to
 * display the error (an alert, an inline message, or a "reload" prompt for a stale version).
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) =>
  next(req).pipe(catchError((err: unknown) => throwError(() => toApiError(err))));

export function toApiError(err: unknown): ApiError {
  if (!(err instanceof HttpErrorResponse)) {
    return { status: -1, message: 'Unexpected error.', detail: String(err) };
  }

  if (err.status === 0) {
    return {
      status: 0,
      message: 'Cannot reach the Claims API.',
      detail: 'Check that the backend is running (dotnet run in ClaimsWorkbench.Api) on the URL in environment.ts.'
    };
  }

  // ProblemDetails (application/problem+json), from the API's handlers.
  const body = err.error as Partial<{
    title: string; detail: string; code: string; traceId: string; errors: Record<string, string[]>;
  }> | null;

  if (body && typeof body === 'object' && (body.title || body.detail)) {
    return {
      status: err.status,
      message: body.title ?? defaultMessage(err.status),
      detail: body.detail ?? (body.errors ? flattenErrors(body.errors) : undefined),
      code: body.code,
      fieldErrors: body.errors,
      traceId: body.traceId
    };
  }

  return { status: err.status, message: defaultMessage(err.status), detail: err.message };
}

function defaultMessage(status: number): string {
  switch (status) {
    case 400: return 'The request was not valid.';
    case 404: return 'Not found.';
    case 409: return 'The claim was changed by someone else.';
    case 413: return 'The file is too large.';
    case 503: return 'The service is temporarily unavailable.';
    default:  return status >= 500 ? 'Something went wrong on the server.' : `Request failed (${status}).`;
  }
}

function flattenErrors(errors: Record<string, string[]>): string {
  return Object.values(errors).flat().join(' ');
}
