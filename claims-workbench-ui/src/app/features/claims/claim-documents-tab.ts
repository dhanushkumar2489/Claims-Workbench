import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ClaimsApiService } from '../../core/api/claims-api.service';
import { ApiError } from '../../core/models/api-error';
import { ClaimDocument } from '../../core/models/claim.models';
import { ErrorAlert } from '../../shared/error-alert';

/** Documents tab: list, upload (one file at a time) and download. Size and type rules are enforced by the API. */
@Component({
  selector: 'app-claim-documents-tab',
  imports: [DatePipe, DecimalPipe, ErrorAlert],
  template: `
    <div class="d-flex flex-wrap gap-2 align-items-center mb-3">
      <input #file type="file" class="form-control w-auto" accept=".pdf,.jpg,.jpeg,.png,.doc,.docx,.txt"
             [disabled]="uploading()" (change)="selected.set($any($event.target).files?.[0] ?? null)" />
      <button class="btn btn-primary" [disabled]="!selected() || uploading()" (click)="upload(file)">
        @if (uploading()) { <span class="spinner-border spinner-border-sm me-1"></span> } Upload
      </button>
      <span class="small text-muted">PDF, images, Word or text · max 10 MB</span>
    </div>

    @if (error(); as err) { <app-error-alert [error]="err" [showRetry]="false" /> }

    @if (loading()) {
      <div class="spinner-border spinner-border-sm" role="status"></div>
    } @else if (docs().length === 0) {
      <p class="text-muted mb-0">No documents yet.</p>
    } @else {
      <table class="table table-sm align-middle mb-0">
        <thead><tr><th>File</th><th>Type</th><th class="text-end">Size</th><th>Uploaded</th><th></th></tr></thead>
        <tbody>
          @for (d of docs(); track d.id) {
            <tr>
              <td>{{ d.fileName }}</td>
              <td class="small text-muted">{{ d.contentType }}</td>
              <td class="text-end">{{ d.sizeBytes / 1024 | number: '1.0-1' }} KB</td>
              <td class="small">{{ d.uploadedAt | date: 'short' }} · {{ d.uploadedBy }}</td>
              <td class="text-end"><button class="btn btn-sm btn-outline-secondary" (click)="download(d)">Download</button></td>
            </tr>
          }
        </tbody>
      </table>
    }`
})
export class ClaimDocumentsTab implements OnInit {
  private readonly api = inject(ClaimsApiService);

  readonly claimId = input.required<number>();
  /** Emitted after a successful upload, so the parent can refresh the timeline. */
  readonly saved = output<void>();

  protected readonly docs = signal<ClaimDocument[]>([]);
  protected readonly selected = signal<File | null>(null);
  protected readonly loading = signal(true);
  protected readonly uploading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  ngOnInit(): void { this.load(); }

  private load(): void {
    this.loading.set(true);
    this.api.getDocuments(this.claimId()).subscribe({
      next: d => { this.docs.set(d); this.loading.set(false); },
      error: (e: ApiError) => { this.error.set(e); this.loading.set(false); }
    });
  }

  protected upload(input: HTMLInputElement): void {
    const file = this.selected();
    if (!file) return;
    this.uploading.set(true);
    this.error.set(null);
    this.api.uploadDocument(this.claimId(), file).subscribe({
      next: () => {
        this.uploading.set(false);
        this.selected.set(null);
        input.value = '';
        this.load();
        this.saved.emit();
      },
      error: (e: ApiError) => { this.error.set(e); this.uploading.set(false); }
    });
  }

  protected download(doc: ClaimDocument): void {
    this.api.downloadDocument(this.claimId(), doc.id).subscribe({
      next: ({ blob, fileName }) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        a.click();
        URL.revokeObjectURL(url);
      },
      error: (e: ApiError) => this.error.set(e)
    });
  }
}
