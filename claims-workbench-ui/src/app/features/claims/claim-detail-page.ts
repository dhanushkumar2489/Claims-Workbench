import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { CurrencyPipe, DatePipe, LowerCasePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClaimsApiService } from '../../core/api/claims-api.service';
import { ApiError, isStaleVersion } from '../../core/models/api-error';
import { ClaimDetail, ClaimStatus } from '../../core/models/claim.models';
import { COMMENT_REQUIRED, statusLabel } from '../../core/status-display';
import { StatusBadge } from '../../shared/status-badge';
import { ErrorAlert } from '../../shared/error-alert';
import { ClaimDocumentsTab } from './claim-documents-tab';
import { ClaimCommunicationsTab } from './claim-communications-tab';

type Tab = 'timeline' | 'documents' | 'communications';

/** The main path through the workflow, shown as a stepper. Side statuses are mapped onto it in stepIndex(). */
const STEPS: ClaimStatus[] = ['Submitted', 'UnderReview', 'Approved', 'AwaitingPayment', 'Closed'];

/**
 * Claim detail: header with a workflow stepper, a status change form, info cards, and three tabs.
 * The server is the source of truth. After every write the page uses what the server returns,
 * or reloads, and never patches the claim locally.
 */
@Component({
  selector: 'app-claim-detail-page',
  imports: [CurrencyPipe, DatePipe, LowerCasePipe, FormsModule, RouterLink, StatusBadge, ErrorAlert, ClaimDocumentsTab, ClaimCommunicationsTab],
  templateUrl: './claim-detail-page.html',
  styleUrl: './claim-detail-page.scss'
})
export class ClaimDetailPage {
  private readonly api = inject(ClaimsApiService);

  /** Route parameter :id (bound by withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly steps = STEPS;
  protected readonly statusLabel = statusLabel;

  protected readonly claim = signal<ClaimDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<ApiError | null>(null);
  protected readonly tab = signal<Tab>('timeline');

  // status change form
  protected newStatus: ClaimStatus | '' = '';
  protected comment = '';
  protected readonly saving = signal(false);
  protected readonly saveError = signal<ApiError | null>(null);
  protected readonly saved = signal(false);

  protected readonly claimId = computed(() => Number(this.id()));

  /** Position on the stepper. AwaitingDocuments and Rejected both sit at the review step. */
  protected readonly stepIndex = computed(() => {
    const s = this.claim()?.status;
    if (!s) return 0;
    if (s === 'AwaitingDocuments' || s === 'Rejected') return 1;
    return STEPS.indexOf(s);
  });

  constructor() {
    // Reload whenever the route id changes.
    effect(() => this.load(this.claimId()));
  }

  protected commentRequired(): boolean {
    return !!this.newStatus && COMMENT_REQUIRED.includes(this.newStatus);
  }

  protected canSave(): boolean {
    return !!this.newStatus && !this.saving() && (!this.commentRequired() || this.comment.trim().length > 0);
  }

  protected isStale(e: ApiError): boolean { return isStaleVersion(e); }

  load(id = this.claimId()): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.api.getById(id).subscribe({
      next: c => { this.claim.set(c); this.loading.set(false); },
      error: (e: ApiError) => { this.loadError.set(e); this.loading.set(false); }
    });
  }

  protected changeStatus(): void {
    const c = this.claim();
    if (!c || !this.newStatus || !this.canSave()) return;

    this.saving.set(true);
    this.saveError.set(null);
    this.saved.set(false);
    this.api.changeStatus(c.id, { newStatus: this.newStatus, comment: this.comment.trim() || undefined, version: c.version })
      .subscribe({
        next: updated => {
          this.claim.set(updated);   // the server's fresh state: new status, version and timeline
          this.newStatus = '';
          this.comment = '';
          this.saving.set(false);
          this.saved.set(true);
        },
        error: (e: ApiError) => { this.saveError.set(e); this.saving.set(false); }
      });
  }

  /** After a stale-version 409: fetch the latest claim and clear the error, so the user can decide again. */
  protected reloadAfterConflict(): void {
    this.saveError.set(null);
    this.newStatus = '';
    this.load();
  }

  /** Documents and messages add timeline events, so refresh the claim after a child tab saves. */
  protected onChildSaved(): void { this.load(); }
}
