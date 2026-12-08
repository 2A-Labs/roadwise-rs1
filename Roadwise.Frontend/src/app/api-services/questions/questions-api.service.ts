import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import { CreateQuestionCommand, ListQuestionsRequest, ListQuestionsResponse } from './questions-api.model';

/** Questions of one theory test, with their answers. Owner (Admin) only. */
@Injectable({
  providedIn: 'root'
})
export class QuestionsApiService {
  private http = inject(HttpClient);

  private url(testId: number): string {
    return `${environment.apiUrl}/TheoryTests/${testId}/Questions`;
  }

  /** GET /TheoryTests/{testId}/Questions?search=&questionCategoryId=&paging... → 404 if the test does not exist */
  list(testId: number, request?: ListQuestionsRequest): Observable<ListQuestionsResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListQuestionsResponse>(this.url(testId), { params });
  }

  /** POST /TheoryTests/{testId}/Questions → { id }; 409 if the test is published or the category is disabled */
  create(testId: number, payload: CreateQuestionCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.url(testId), payload);
  }
}
