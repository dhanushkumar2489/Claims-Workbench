// TypeScript mirrors of the API DTOs in ClaimsWorkbench.Api/Data/Dtos.
// Enums are string unions, because the API sends enum names ("UnderReview"), not numbers.
// Dates arrive as ISO strings (UTC, with a "Z" suffix); format them with Angular's DatePipe.

export type ClaimStatus =
  | 'Submitted'
  | 'UnderReview'
  | 'AwaitingDocuments'
  | 'Approved'
  | 'AwaitingPayment'
  | 'Closed'
  | 'Rejected';

export type ClaimType = 'Motor' | 'Property' | 'Travel';
export type LiabilityDecision = 'Pending' | 'Accepted' | 'Partial' | 'Denied';
export type ClaimEventType = 'Created' | 'StatusChanged' | 'DocumentUploaded' | 'CommunicationLogged';
export type CommunicationDirection = 'Outbound' | 'Inbound';
export type RecipientType = 'Claimant' | 'Repairer';

export const CLAIM_STATUSES: readonly ClaimStatus[] = [
  'Submitted', 'UnderReview', 'AwaitingDocuments', 'Approved', 'AwaitingPayment', 'Closed', 'Rejected'
];
export const CLAIM_TYPES: readonly ClaimType[] = ['Motor', 'Property', 'Travel'];

// ---- list ----

export interface ClaimQuery {
  search?: string;
  status?: ClaimStatus | '';
  type?: ClaimType | '';
  market?: string;
  sortBy?: 'claimNumber' | 'reportedAt' | 'updatedAt' | 'status' | 'claimant' | 'market' | 'estimatedAmount';
  sortDir?: 'asc' | 'desc';
  page?: number;
  pageSize?: number;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  /** Claims per status for the current filters, ignoring the status filter. Used by the claims-list chips. */
  statusCounts?: { status: ClaimStatus; count: number }[];
}

export interface ClaimListItem {
  id: number;
  claimNumber: string;
  claimantName: string;
  policyNumber: string;
  market: string;
  claimType: ClaimType;
  status: ClaimStatus;
  reportedAt: string;
  estimatedAmount: number;
  paidAmount: number;
  currency: string;
  assignedAdjuster: string | null;
  updatedAt: string;
}

// ---- detail ----

export interface Claimant {
  id: number;
  fullName: string;
  email: string | null;
  phone: string | null;
  addressLine: string | null;
  city: string | null;
  country: string | null;
}

export interface Policy {
  id: number;
  policyNumber: string;
  market: string;
  productType: ClaimType;
  currency: string;
  coverageLimit: number;
  excess: number;
  startDate: string;   // DateOnly -> "yyyy-MM-dd"
  endDate: string;
}

export interface Liability {
  decision: LiabilityDecision;
  percent: number | null;
  notes: string | null;
}

export interface ClaimEvent {
  id: number;
  eventType: ClaimEventType;
  fromStatus: ClaimStatus | null;
  toStatus: ClaimStatus | null;
  comment: string | null;
  performedBy: string;
  occurredAt: string;
}

export interface ClaimDetail {
  id: number;
  claimNumber: string;
  claimType: ClaimType;
  status: ClaimStatus;
  description: string;
  incidentDate: string;
  incidentLocation: string | null;
  reportedAt: string;
  estimatedAmount: number;
  paidAmount: number;
  assignedAdjuster: string | null;
  updatedAt: string;
  /** Send this back on PATCH /status. A mismatch returns 409 StaleVersion. */
  version: number;
  claimant: Claimant;
  policy: Policy;
  liability: Liability;
  events: ClaimEvent[];
  /** From the server's ClaimStatusRules. The UI never has its own copy of the workflow. */
  allowedNextStatuses: ClaimStatus[];
}

export interface ChangeStatusRequest {
  newStatus: ClaimStatus;
  comment?: string;
  version: number;
}

// ---- documents & communications ----

export interface ClaimDocument {
  id: number;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedBy: string;
  uploadedAt: string;
}

export interface Communication {
  id: number;
  direction: CommunicationDirection;
  recipientType: RecipientType;
  recipient: string;
  subject: string;
  body: string;
  sentBy: string;
  sentAt: string;
}

export interface CreateCommunicationRequest {
  direction?: CommunicationDirection;
  recipientType: RecipientType;
  repairerName?: string;
  subject: string;
  body: string;
}

export interface Repairer {
  name: string;
  market: string;
  email: string;
  phone: string;
}
