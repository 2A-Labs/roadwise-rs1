import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpEvent } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import { ListVideoLessonsRequest, ListVideoLessonsResponse, SaveVideoLessonCommand } from './video-lessons-api.model';

/** Video lessons (#48, #49). Only the owner (Admin) uses these endpoints. */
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
  create(payload: SaveVideoLessonCommand): Observable<HttpEvent<CreatedResponse>> {
    return this.http.post<CreatedResponse>(this.baseUrl, this.toFormData(payload), { reportProgress: true, observe: 'events' });
  }

  /** PUT /VideoLessons/{id} (multipart) → 204; without a file the video stays the same; 404 / 409 as for create */
  update(id: number, payload: SaveVideoLessonCommand): Observable<HttpEvent<void>> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, this.toFormData(payload), { reportProgress: true, observe: 'events' });
  }

  /** DELETE /VideoLessons/{id} → 204 (the video file is deleted too) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  private toFormData(payload: SaveVideoLessonCommand): FormData {
    const body = new FormData();
    body.append('title', payload.title);
    body.append('description', payload.description ?? '');
    body.append('questionCategoryId', String(payload.questionCategoryId));
    body.append('durationSeconds', String(payload.durationSeconds));
    if (payload.file) {
      body.append('file', payload.file);
    }
    return body;
  }
}
