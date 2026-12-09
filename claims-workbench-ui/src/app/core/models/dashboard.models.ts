// Mirrors of ClaimsWorkbench.Api/Data/Dtos/DashboardDtos.cs.
import { ClaimStatus } from './claim.models';

export interface CurrencyAmount {
  currency: string;
  amount: number;
}

export interface StatusCount {
  status: ClaimStatus;
  count: number;
}

export interface DashboardSummary {
  totalClaims: number;
  openClaims: number;
  underReview: number;
  awaitingDocuments: number;
  byStatus: StatusCount[];
  /** Converted into the reporting currency (EUR). */
  outstandingExposure: CurrencyAmount;
  /** The same exposure before conversion, one entry per original currency. */
  outstandingByCurrency: CurrencyAmount[];
}

export interface MarketExposure {
  market: string;
  currency: string;
  openClaims: number;
  totalEstimated: number;
  totalPaid: number;
  outstanding: number;
  outstandingReporting: CurrencyAmount;
}

export interface AttentionClaim {
  id: number;
  claimNumber: string;
  claimantName: string;
  market: string;
  status: ClaimStatus;
  outstanding: number;
  currency: string;
  outstandingReporting: CurrencyAmount;
  daysInStatus: number;
  reasons: string[];
}
