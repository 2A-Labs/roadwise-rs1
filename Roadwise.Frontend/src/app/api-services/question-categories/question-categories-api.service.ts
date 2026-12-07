import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  GetQuestionCategoryByIdQueryDto,
  ListQuestionCategoriesRequest,
  ListQuestionCategoriesResponse,
  SaveQuestionCategoryCommand
} from './question-categories-api.model';

/**
 * Šifarnik kategorija pitanja (Teorija, Raskrsnice, Saobraćajni znakovi, Prva pomoć...).
 * Čitanje: svaki prijavljeni korisnik; izmjene: samo vlasnik (Admin).
 */
@Injectable({
  providedIn: 'root'
})
export class QuestionCategoriesApiService {
  private readonly baseUrl = `${environment.apiUrl}/QuestionCategories`;
  private http = inject(HttpClient);

  /** GET /QuestionCategories?search=&isEnabled=&paging... */
  list(request?: ListQuestionCategoriesRequest): Observable<ListQuestionCategoriesResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListQuestionCategoriesResponse>(this.baseUrl, { params });
  }

  /** GET /QuestionCategories/{id} → 404 ako ne postoji */
  getById(id: number): Observable<GetQuestionCategoryByIdQueryDto> {
    return this.http.get<GetQuestionCategoryByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /QuestionCategories (Admin) → 201 { id }; 409 ako naziv već postoji */
  create(payload: SaveQuestionCategoryCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /QuestionCategories/{id} (Admin) → 204; 404 / 409 */
  update(id: number, payload: SaveQuestionCategoryCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /QuestionCategories/{id} (Admin) → 204 (soft delete) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
