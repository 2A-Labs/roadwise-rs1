import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Query for GET /Candidates */
export class ListCandidatesRequest extends BasePagedQuery {
  /** part of the first name, last name or email */
  search?: string | null;
}

/** Row of GET /Candidates */
export interface ListCandidatesQueryDto {
  id: number;
  firstname: string;
  lastname: string;
  email: string;
  city: string | null;
  isEnabled: boolean;
}

/** GET /Candidates/{id} */
export interface GetCandidateByIdQueryDto {
  id: number;
  firstname: string;
  lastname: string;
  email: string;
  address: string | null;
  city: string | null;
  isEnabled: boolean;
  createdAtUtc: string;
}

/** Body for POST /Candidates (same fields as registration). */
export interface CreateCandidateCommand {
  firstname: string;
  lastname: string;
  email: string;
  password: string;
  address: string | null;
  city: string | null;
}

/** Candidates of the driving school. Only instructors can call these endpoints. */
@Injectable({
  providedIn: 'root'
})
export class CandidatesApiService {
  private readonly baseUrl = `${environment.apiUrl}/Candidates`;
  private http = inject(HttpClient);

  /** GET /Candidates?search=&paging... */
  list(request: ListCandidatesRequest): Observable<PageResult<ListCandidatesQueryDto>> {
    return this.http.get<PageResult<ListCandidatesQueryDto>>(this.baseUrl, { params: buildHttpParams(request) });
  }

  /** GET /Candidates/{id} → 404 if it is not a candidate */
  getById(id: number): Observable<GetCandidateByIdQueryDto> {
    return this.http.get<GetCandidateByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /Candidates → 201 { id }; 409 if the email is already registered */
  create(payload: CreateCandidateCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }
}
