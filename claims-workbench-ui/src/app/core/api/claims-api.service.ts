import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ChangeStatusRequest, ClaimDetail, ClaimDocument, ClaimListItem, ClaimQuery, Communication,
  CreateCommunicationRequest, PagedResult, Repairer
} from '../models/claim.models';

/** Typed client for api/claims/*. One method per endpoint, and no state is cached. */
@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/claims`;

  search(query: ClaimQuery): Observable<PagedResult<ClaimListItem>> {
    return this.http.get<PagedResult<ClaimListItem>>(this.baseUrl, { params: toParams(query) });
  }

  getById(id: number): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(`${this.baseUrl}/${id}`);
  }

  changeStatus(id: number, request: ChangeStatusRequest): Observable<ClaimDetail> {
    return this.http.patch<ClaimDetail>(`${this.baseUrl}/${id}/status`, request);
  }

  getMarkets(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/markets`);
  }

  getRepairers(market?: string): Observable<Repairer[]> {
    const params = market ? new HttpParams().set('market', market) : undefined;
    return this.http.get<Repairer[]>(`${this.baseUrl}/repairers`, { params });
  }

  // ---- documents ----

  getDocuments(claimId: number): Observable<ClaimDocument[]> {
    return this.http.get<ClaimDocument[]>(`${this.baseUrl}/${claimId}/documents`);
  }

  uploadDocument(claimId: number, file: File): Observable<ClaimDocument> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<ClaimDocument>(`${this.baseUrl}/${claimId}/documents`, form);
  }

  /** Downloads a document as a Blob, with the file name from the Content-Disposition header (CORS exposes it). */
  downloadDocument(claimId: number, documentId: number): Observable<{ blob: Blob; fileName: string }> {
    return this.http
      .get(`${this.baseUrl}/${claimId}/documents/${documentId}`, { responseType: 'blob', observe: 'response' })
      .pipe(map((res: HttpResponse<Blob>) => ({
        blob: res.body as Blob,
        fileName: fileNameFrom(res.headers.get('Content-Disposition')) ?? `document-${documentId}`
      })));
  }

  // ---- communications ----

  getCommunications(claimId: number): Observable<Communication[]> {
    return this.http.get<Communication[]>(`${this.baseUrl}/${claimId}/communications`);
  }

  createCommunication(claimId: number, request: CreateCommunicationRequest): Observable<Communication> {
    return this.http.post<Communication>(`${this.baseUrl}/${claimId}/communications`, request);
  }
}

/** Leaves out empty values, so the API applies its defaults. */
function toParams(query: ClaimQuery): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== '') params = params.set(key, String(value));
  }
  return params;
}

/** Reads the file name from Content-Disposition, preferring the RFC 5987 filename* form (handles non-ASCII names). */
function fileNameFrom(header: string | null): string | null {
  if (!header) return null;
  const star = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (star) return decodeURIComponent(star[1]);
  const plain = /filename="?([^";]+)"?/i.exec(header);
  return plain ? plain[1] : null;
}
