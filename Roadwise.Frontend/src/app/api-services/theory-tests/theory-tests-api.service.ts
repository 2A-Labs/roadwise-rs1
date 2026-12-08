import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  GetTheoryTestByIdQueryDto,
  ListTheoryTestsRequest,
  ListTheoryTestsResponse,
  SaveTheoryTestCommand
} from './theory-tests-api.model';

/**
 * Theory tests. Only the owner (Admin) creates, edits and deletes them;
 * the owner (all tests) and candidates (published only) can read them.
 */
@Injectable({
  providedIn: 'root'
})
export class TheoryTestsApiService {
  private readonly baseUrl = `${environment.apiUrl}/TheoryTests`;
  private http = inject(HttpClient);

  /** GET /TheoryTests?search=&status=&paging... */
  list(request?: ListTheoryTestsRequest): Observable<ListTheoryTestsResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListTheoryTestsResponse>(this.baseUrl, { params });
  }

  /** GET /TheoryTests/{id} → 404 if it does not exist (or, for a candidate, is not published) */
  getById(id: number): Observable<GetTheoryTestByIdQueryDto> {
    return this.http.get<GetTheoryTestByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /TheoryTests (Admin) → 201 { id }; a new test is always a draft */
  create(payload: SaveTheoryTestCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /TheoryTests/{id} (Admin) → 204; 404; 409 if the test is published */
  update(id: number, payload: SaveTheoryTestCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** POST /TheoryTests/{id}/Publish (Admin) → 204; 404; 409 if already published or it has no questions */
  publish(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/Publish`, null);
  }

  /** POST /TheoryTests/{id}/Unpublish (Admin) → 204; 404; 409 if the test is not published */
  unpublish(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/Unpublish`, null);
  }

  /** DELETE /TheoryTests/{id} (Admin) → 204 (soft delete, allowed in every status) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
