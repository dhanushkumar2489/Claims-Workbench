import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { ClaimsApiService } from '../../core/api/claims-api.service';
import { DashboardApiService } from '../../core/api/dashboard-api.service';
import { ApiError } from '../../core/models/api-error';
import { CLAIM_STATUSES, CLAIM_TYPES, ClaimListItem, ClaimQuery, ClaimStatus, PagedResult } from '../../core/models/claim.models';
import { statusLabel } from '../../core/status-display';
import { StatusBadge } from '../../shared/status-badge';
import { ErrorAlert } from '../../shared/error-alert';

type SortKey = NonNullable<ClaimQuery['sortBy']>;

/**
 * Claims list: status chips, search and filters, sortable columns, and server-side paging.
 * The server does all the filtering, sorting and paging. This component only holds the current query.
 */
@Component({
  selector: 'app-claims-list-page',
  imports: [CurrencyPipe, DatePipe, FormsModule, StatusBadge, ErrorAlert],
  templateUrl: './claims-list-page.html',
  styleUrl: './claims-list-page.scss'
})
export class ClaimsListPage implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly dashboardApi = inject(DashboardApiService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly search$ = new Subject<string>();

  protected readonly statuses = CLAIM_STATUSES;
  protected readonly types = CLAIM_TYPES;
  protected readonly statusLabel = statusLabel;

  protected readonly query = signal<ClaimQuery>({ page: 1, pageSize: 10, sortBy: 'reportedAt', sortDir: 'desc', status: '', type: '', market: '' });
  protected readonly result = signal<PagedResult<ClaimListItem> | null>(null);
  protected readonly markets = signal<string[]>([]);
  protected readonly statusCounts = signal<Partial<Record<ClaimStatus, number>>>({});
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly totalAll = computed(() => Object.values(this.statusCounts()).reduce((a, b) => a + (b ?? 0), 0));
  protected readonly pages = computed(() => Array.from({ length: this.result()?.totalPages ?? 0 }, (_, i) => i + 1));

  ngOnInit(): void {
    this.api.getMarkets().subscribe({ next: m => this.markets.set(m), error: () => {} });
    // The chip counts reuse the dashboard summary's per-status counts, so no extra endpoint is needed.
    this.dashboardApi.getSummary().subscribe({
      next: s => this.statusCounts.set(Object.fromEntries(s.byStatus.map(x => [x.status, x.count]))),
      error: () => {}
    });

    // Debounced search: one request after the user stops typing for 300 ms.
    this.search$.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(search => this.update({ search, page: 1 }));

    this.load();
  }

  protected onSearch(value: string): void { this.search$.next(value.trim()); }

  /** Changes the query (filters reset to page 1 at the call site) and reloads. */
  protected update(patch: Partial<ClaimQuery>): void {
    this.query.update(q => ({ ...q, ...patch }));
    this.load();
  }

  protected sort(by: SortKey): void {
    const q = this.query();
    const sortDir = q.sortBy === by && q.sortDir === 'desc' ? 'asc' : 'desc';
    this.update({ sortBy: by, sortDir, page: 1 });
  }

  protected sortIcon(by: SortKey): string {
    const q = this.query();
    return q.sortBy !== by ? '' : q.sortDir === 'asc' ? '▲' : '▼';
  }

  protected open(claim: ClaimListItem): void {
    this.router.navigate(['/claims', claim.id]);
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.search(this.query()).subscribe({
      next: r => { this.result.set(r); this.loading.set(false); },
      error: (e: ApiError) => { this.error.set(e); this.loading.set(false); }
    });
  }
}
