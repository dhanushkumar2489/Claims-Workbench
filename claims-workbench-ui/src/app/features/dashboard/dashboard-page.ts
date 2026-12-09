import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { DashboardApiService } from '../../core/api/dashboard-api.service';
import { ApiError } from '../../core/models/api-error';
import { AttentionClaim, DashboardSummary, MarketExposure } from '../../core/models/dashboard.models';
import { StatusBadge } from '../../shared/status-badge';
import { ErrorAlert } from '../../shared/error-alert';

/** Dashboard: KPI cards, claims needing attention, and exposure by market. Read-only, loaded in one go. */
@Component({
  selector: 'app-dashboard-page',
  imports: [CurrencyPipe, DecimalPipe, RouterLink, StatusBadge, ErrorAlert],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.scss'
})
export class DashboardPage implements OnInit {
  private readonly api = inject(DashboardApiService);

  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly summary = signal<DashboardSummary | null>(null);
  protected readonly attention = signal<AttentionClaim[]>([]);
  protected readonly exposure = signal<MarketExposure[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({
      summary: this.api.getSummary(),
      attention: this.api.getAttention(),
      exposure: this.api.getExposure()
    }).subscribe({
      next: r => {
        this.summary.set(r.summary);
        this.attention.set(r.attention);
        this.exposure.set(r.exposure);
        this.loading.set(false);
      },
      error: (e: ApiError) => {
        this.error.set(e);
        this.loading.set(false);
      }
    });
  }
}
