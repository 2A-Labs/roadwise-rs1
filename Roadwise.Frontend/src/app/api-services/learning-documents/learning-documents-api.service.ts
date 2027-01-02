import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  CreateLearningDocumentCommand,
  ListLearningDocumentsRequest,
  ListLearningDocumentsResponse
} from './learning-documents-api.model';

/** PDF documents for learning (#50). Only the owner (Admin) uses these endpoints. */
@Injectable({
  providedIn: 'root'
})
export class LearningDocumentsApiService {
  private readonly baseUrl = `${environment.apiUrl}/LearningDocuments`;
  private http = inject(HttpClient);

  /** GET /LearningDocuments?search=&questionCategoryId=&paging... */
  list(request: ListLearningDocumentsRequest): Observable<ListLearningDocumentsResponse> {
    return this.http.get<ListLearningDocumentsResponse>(this.baseUrl, { params: buildHttpParams(request) });
  }

  /** POST /LearningDocuments (multipart) → { id }; 400 if the file is not a PDF or is too big; 409 if the category is disabled */
  create(payload: CreateLearningDocumentCommand): Observable<CreatedResponse> {
    const body = new FormData();
    body.append('title', payload.title);
    body.append('description', payload.description ?? '');
    body.append('questionCategoryId', String(payload.questionCategoryId));
    body.append('file', payload.file);
    return this.http.post<CreatedResponse>(this.baseUrl, body);
  }
}
