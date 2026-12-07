import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import { CreateTheoryTestCommand, ListTheoryTestsRequest, ListTheoryTestsResponse } from './theory-tests-api.model';

/**
 * Teorijski testovi. Kreira samo vlasnik (Admin);
 * čitaju vlasnik (svi testovi) i kandidati (samo objavljeni).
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

  /** POST /TheoryTests (Admin) → 201 { id }; novi test je uvijek nacrt */
  create(payload: CreateTheoryTestCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }
}
