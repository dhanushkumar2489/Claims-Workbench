import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ClaimsApiService } from '../../core/api/claims-api.service';
import { ApiError } from '../../core/models/api-error';
import { Communication, CommunicationDirection, Repairer, RecipientType } from '../../core/models/claim.models';
import { ErrorAlert } from '../../shared/error-alert';

/** Communications tab: message history, plus a form to log a message to or from the claimant or a partner repairer. */
@Component({
  selector: 'app-claim-communications-tab',
  imports: [DatePipe, FormsModule, ErrorAlert],
  template: `
    <form class="row g-2 mb-4" (ngSubmit)="send()">
      <div class="col-md-2">
        <select class="form-select" name="direction" aria-label="Direction" [(ngModel)]="direction" [disabled]="sending()">
          <option value="Outbound">Sent</option>
          <option value="Inbound">Received</option>
        </select>
      </div>
      <div class="col-md-3">
        <select class="form-select" name="recipientType" aria-label="Recipient type" [(ngModel)]="recipientType" [disabled]="sending()">
          <option value="Claimant">Claimant</option>
          <option value="Repairer">Partner repairer</option>
        </select>
      </div>
      <div class="col-md-7">
        @if (recipientType === 'Repairer') {
          <select class="form-select" name="repairer" aria-label="Partner repairer" [(ngModel)]="repairerName" [disabled]="sending()">
            <option value="">Select a repairer in {{ market() }}…</option>
            @for (r of repairers(); track r.name) { <option [value]="r.name">{{ r.name }} · {{ r.email }}</option> }
          </select>
        }
      </div>
      <div class="col-12">
        <input class="form-control" name="subject" placeholder="Subject" maxlength="200" [(ngModel)]="subject" [disabled]="sending()" />
      </div>
      <div class="col-12">
        <textarea class="form-control" name="body" rows="3" placeholder="Message" maxlength="4000" [(ngModel)]="body" [disabled]="sending()"></textarea>
      </div>
      <div class="col-12 d-flex align-items-center gap-2">
        <button type="submit" class="btn btn-primary" [disabled]="!canSend()">
          @if (sending()) { <span class="spinner-border spinner-border-sm me-1"></span> } Log message
        </button>
        <span class="small text-muted">Messages are recorded on the claim (not emailed).</span>
      </div>
    </form>

    @if (error(); as err) { <app-error-alert [error]="err" [showRetry]="false" /> }

    @if (loading()) {
      <div class="spinner-border spinner-border-sm" role="status"></div>
    } @else if (items().length === 0) {
      <p class="text-muted mb-0">No communications yet.</p>
    } @else {
      @for (m of items(); track m.id) {
        <div class="border rounded p-2 mb-2" [class.bg-light]="m.direction === 'Inbound'">
          <div class="small text-muted">
            {{ m.sentAt | date: 'medium' }} · {{ m.direction === 'Outbound' ? 'To' : 'From' }} {{ m.recipient }} ({{ m.recipientType }}) · logged by {{ m.sentBy }}
          </div>
          <div class="fw-semibold">{{ m.subject }}</div>
          <div class="text-pre-wrap">{{ m.body }}</div>
        </div>
      }
    }`,
  styles: [`.text-pre-wrap { white-space: pre-wrap; }`]
})
export class ClaimCommunicationsTab implements OnInit {
  private readonly api = inject(ClaimsApiService);

  readonly claimId = input.required<number>();
  readonly market = input.required<string>();
  /** Emitted after a message is logged, so the parent can refresh the timeline. */
  readonly saved = output<void>();

  protected readonly items = signal<Communication[]>([]);
  protected readonly repairers = signal<Repairer[]>([]);
  protected readonly loading = signal(true);
  protected readonly sending = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected direction: CommunicationDirection = 'Outbound';
  protected recipientType: RecipientType = 'Claimant';
  protected repairerName = '';
  protected subject = '';
  protected body = '';

  ngOnInit(): void {
    this.load();
    // Only partners in the claim's market can be chosen. The API enforces the same rule.
    this.api.getRepairers(this.market()).subscribe({ next: r => this.repairers.set(r), error: () => {} });
  }

  protected canSend(): boolean {
    return !this.sending() && !!this.subject.trim() && !!this.body.trim()
      && (this.recipientType !== 'Repairer' || !!this.repairerName);
  }

  private load(): void {
    this.loading.set(true);
    this.api.getCommunications(this.claimId()).subscribe({
      next: m => { this.items.set(m); this.loading.set(false); },
      error: (e: ApiError) => { this.error.set(e); this.loading.set(false); }
    });
  }

  protected send(): void {
    if (!this.canSend()) return;
    this.sending.set(true);
    this.error.set(null);
    this.api.createCommunication(this.claimId(), {
      direction: this.direction,
      recipientType: this.recipientType,
      repairerName: this.recipientType === 'Repairer' ? this.repairerName : undefined,
      subject: this.subject.trim(),
      body: this.body.trim()
    }).subscribe({
      next: () => {
        this.sending.set(false);
        this.subject = '';
        this.body = '';
        this.load();
        this.saved.emit();
      },
      error: (e: ApiError) => { this.error.set(e); this.sending.set(false); }
    });
  }
}
