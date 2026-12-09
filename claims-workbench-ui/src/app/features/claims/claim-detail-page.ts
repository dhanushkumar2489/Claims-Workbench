import { Component, input } from '@angular/core';

/** Claim detail screen. Placeholder: built in step 10. The route's :id is bound to this input. */
@Component({
  selector: 'app-claim-detail-page',
  template: `<h1 class="h3">Claim {{ id() }}</h1><p class="text-muted">Coming in step 10.</p>`
})
export class ClaimDetailPage {
  readonly id = input.required<string>();
}
