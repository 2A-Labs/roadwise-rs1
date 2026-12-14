import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  GetTestAttemptByIdQueryDto,
  GetTestAttemptResultQueryDto,
  ListMyTestAttemptsRequest,
  ListMyTestAttemptsResponse,
  SaveAttemptAnswerCommand,
  StartTestAttemptCommand
} from './test-attempts-api.model';

/** Attempts of candidates at theory tests. Only candidates use these endpoints, each sees only their own attempts. */
@Injectable({
  providedIn: 'root'
})
export class TestAttemptsApiService {
  private readonly baseUrl = `${environment.apiUrl}/TestAttempts`;
  private http = inject(HttpClient);

  /** GET /TestAttempts?paging... → the candidate's own submitted attempts, newest first (#46) */
  list(request: ListMyTestAttemptsRequest): Observable<ListMyTestAttemptsResponse> {
    return this.http.get<ListMyTestAttemptsResponse>(this.baseUrl, { params: buildHttpParams(request) });
  }

  /** POST /TestAttempts → 201 { id }; 404 if the test is not published. Closes the candidate's other unfinished attempt. */
  start(payload: StartTestAttemptCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** GET /TestAttempts/{id} → the unfinished attempt with its questions; 404 if not yours; 409 if finished */
  getById(id: number): Observable<GetTestAttemptByIdQueryDto> {
    return this.http.get<GetTestAttemptByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** PUT /TestAttempts/{id}/Questions/{questionId} → 204; 409 if the attempt was closed (another test was started) */
  saveAnswer(id: number, questionId: number, payload: SaveAttemptAnswerCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/Questions/${questionId}`, payload);
  }

  /** GET /TestAttempts/{id}/Result → only your own submitted attempt; 404 if not yours; 409 if not submitted */
  getResult(id: number): Observable<GetTestAttemptResultQueryDto> {
    return this.http.get<GetTestAttemptResultQueryDto>(`${this.baseUrl}/${id}/Result`);
  }

  /** POST /TestAttempts/{id}/Submit → 204 (unanswered questions are allowed); 409 if already finished */
  submit(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/Submit`, null);
  }
}
