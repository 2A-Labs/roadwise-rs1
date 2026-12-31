import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpEvent } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import { CreateVideoLessonCommand, ListVideoLessonsRequest, ListVideoLessonsResponse } from './video-lessons-api.model';

/** Video lessons (#48). Only the owner (Admin) uses these endpoints. */
@Injectable({
  providedIn: 'root'
})
export class VideoLessonsApiService {
  private readonly baseUrl = `${environment.apiUrl}/VideoLessons`;
  private http = inject(HttpClient);

  /** GET /VideoLessons?search=&questionCategoryId=&paging... */
  list(request: ListVideoLessonsRequest): Observable<ListVideoLessonsResponse> {
    return this.http.get<ListVideoLessonsResponse>(this.baseUrl, { params: buildHttpParams(request) });
  }

  /**
   * POST /VideoLessons (multipart) → { id }; 400 if the file is not MP4/WEBM or is too big; 409 if the category is disabled.
   * Returns HTTP events instead of only the answer, so the page can show how much of the file is uploaded.
   */
  create(payload: CreateVideoLessonCommand): Observable<HttpEvent<CreatedResponse>> {
    const body = new FormData();
    body.append('title', payload.title);
    body.append('description', payload.description ?? '');
    body.append('questionCategoryId', String(payload.questionCategoryId));
    body.append('durationSeconds', String(payload.durationSeconds));
    body.append('file', payload.file);
    return this.http.post<CreatedResponse>(this.baseUrl, body, { reportProgress: true, observe: 'events' });
  }
}
