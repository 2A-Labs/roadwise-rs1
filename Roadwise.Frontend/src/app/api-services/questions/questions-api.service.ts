import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  ListQuestionsRequest,
  ListQuestionsResponse,
  SaveQuestionCommand,
  UploadQuestionImageResponse
} from './questions-api.model';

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
  create(testId: number, payload: SaveQuestionCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.url(testId), payload);
  }

  /** PUT /TheoryTests/{testId}/Questions/{id} → 204; replaces the answers; 409 if the test is published */
  update(testId: number, id: number, payload: SaveQuestionCommand): Observable<void> {
    return this.http.put<void>(`${this.url(testId)}/${id}`, payload);
  }

  /** DELETE /TheoryTests/{testId}/Questions/{id} → 204 (soft delete, the rest are renumbered); 409 if published */
  delete(testId: number, id: number): Observable<void> {
    return this.http.delete<void>(`${this.url(testId)}/${id}`);
  }

  /** PUT /TheoryTests/{testId}/Questions/{id}/Image (multipart, field "file") → { imageUrl }; replaces the old image */
  uploadImage(testId: number, id: number, file: File): Observable<UploadQuestionImageResponse> {
    const body = new FormData();
    body.append('file', file);
    return this.http.put<UploadQuestionImageResponse>(`${this.url(testId)}/${id}/Image`, body);
  }

  /** DELETE /TheoryTests/{testId}/Questions/{id}/Image → 204 (the file is deleted too) */
  deleteImage(testId: number, id: number): Observable<void> {
    return this.http.delete<void>(`${this.url(testId)}/${id}/Image`);
  }
}
