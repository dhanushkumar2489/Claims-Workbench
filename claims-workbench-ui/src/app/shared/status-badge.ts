import { Component, computed, input } from '@angular/core';
import { ClaimStatus } from '../core/models/claim.models';
import { statusBadgeClass, statusLabel } from '../core/status-display';

/** A coloured Bootstrap badge for a claim status. Usage: <app-status-badge [status]="claim.status" /> */
@Component({
  selector: 'app-status-badge',
  template: `<span [class]="cssClass()">{{ label() }}</span>`
})
export class StatusBadge {
  readonly status = input.required<ClaimStatus>();
  protected readonly label = computed(() => statusLabel(this.status()));
  protected readonly cssClass = computed(() => 'badge ' + statusBadgeClass(this.status()));
}
