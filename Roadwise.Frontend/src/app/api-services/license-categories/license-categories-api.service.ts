import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  GetLicenseCategoryByIdQueryDto,
  ListLicenseCategoriesRequest,
  ListLicenseCategoriesResponse,
  SaveLicenseCategoryCommand
} from './license-categories-api.model';

/**
 * License categories codebook (AM, A, B, C, D...).
 * Read: any signed-in user; changes: only the owner (Admin).
 */
@Injectable({
  providedIn: 'root'
})
export class LicenseCategoriesApiService {
  private readonly baseUrl = `${environment.apiUrl}/LicenseCategories`;
  private http = inject(HttpClient);

  /** GET /LicenseCategories?search=&isEnabled=&paging... */
  list(request?: ListLicenseCategoriesRequest): Observable<ListLicenseCategoriesResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListLicenseCategoriesResponse>(this.baseUrl, { params });
  }

  /** GET /LicenseCategories/{id} → 404 if it does not exist */
  getById(id: number): Observable<GetLicenseCategoryByIdQueryDto> {
    return this.http.get<GetLicenseCategoryByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /LicenseCategories (Admin) → 201 { id }; 409 if the name already exists */
  create(payload: SaveLicenseCategoryCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /LicenseCategories/{id} (Admin) → 204; 404 / 409 */
  update(id: number, payload: SaveLicenseCategoryCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /LicenseCategories/{id} (Admin) → 204 (soft delete) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
