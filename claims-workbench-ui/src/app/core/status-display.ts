import { ClaimStatus } from './models/claim.models';

// Display-only helpers for statuses. The workflow rules (which moves are allowed) live on the server.
// These only decide how a status looks.

const LABELS: Record<ClaimStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under review',
  AwaitingDocuments: 'Awaiting documents',
  Approved: 'Approved',
  AwaitingPayment: 'Awaiting payment',
  Closed: 'Closed',
  Rejected: 'Rejected'
};

/** Bootstrap badge colour classes. */
const BADGES: Record<ClaimStatus, string> = {
  Submitted: 'text-bg-secondary',
  UnderReview: 'text-bg-primary',
  AwaitingDocuments: 'text-bg-warning',
  Approved: 'text-bg-info',
  AwaitingPayment: 'text-bg-info',
  Closed: 'text-bg-success',
  Rejected: 'text-bg-danger'
};

/** Statuses where the server requires a comment (it mirrors ClaimStatusRules.CommentRequired, and the server still enforces it). */
export const COMMENT_REQUIRED: readonly ClaimStatus[] = ['Rejected', 'AwaitingDocuments'];

export const statusLabel = (s: ClaimStatus): string => LABELS[s] ?? s;
export const statusBadgeClass = (s: ClaimStatus): string => BADGES[s] ?? 'text-bg-light';
