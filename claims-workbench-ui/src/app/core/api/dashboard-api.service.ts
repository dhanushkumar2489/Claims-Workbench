import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AttentionClaim, DashboardSummary, MarketExposure } from '../models/dashboard.models';

/** Typed client for api/dashboard/*. Mirrors the single DashboardController on the API. */
@Injectable({ providedIn: 'root' })
export class DashboardApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/dashboard`;

  getSummary(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.baseUrl}/summary`);
  }

  getExposure(): Observable<MarketExposure[]> {
    return this.http.get<MarketExposure[]>(`${this.baseUrl}/exposure`);
  }

  getAttention(): Observable<AttentionClaim[]> {
    return this.http.get<AttentionClaim[]>(`${this.baseUrl}/attention`);
  }
}
