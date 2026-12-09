import { Component, input, output } from '@angular/core';
import { ApiError } from '../core/models/api-error';

/** Bootstrap danger alert for an ApiError, with an optional Retry button and the trace id for support. */
@Component({
  selector: 'app-error-alert',
  template: `
    <div class="alert alert-danger d-flex justify-content-between align-items-start" role="alert">
      <div>
        <strong>{{ error().message }}</strong>
        @if (error().detail) { <div>{{ error().detail }}</div> }
        @if (error().traceId) { <div class="small text-muted">Trace id: {{ error().traceId }}</div> }
      </div>
      @if (showRetry()) {
        <button type="button" class="btn btn-sm btn-outline-danger ms-3" (click)="retry.emit()">{{ retryLabel() }}</button>
      }
    </div>`
})
export class ErrorAlert {
  readonly error = input.required<ApiError>();
  readonly showRetry = input(true);
  readonly retryLabel = input('Retry');
  readonly retry = output<void>();
}
