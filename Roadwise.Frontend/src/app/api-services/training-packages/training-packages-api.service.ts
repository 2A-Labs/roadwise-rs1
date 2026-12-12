import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Query for GET /TrainingPackages */
export class ListTrainingPackagesRequest extends BasePagedQuery {
  /** part of the name */
  search?: string | null;
  /** only packages of this license category */
  licenseCategoryId?: number | null;
}

/** Row of GET /TrainingPackages */
export interface ListTrainingPackagesQueryDto {
  id: number;
  name: string;
  licenseCategoryId: number;
  licenseCategoryName: string;
  price: number;
  currencyCode: string;
  drivingLessons: number;
  theoryLessons: number;
  isEnabled: boolean;
}

/** Body for POST /TrainingPackages */
export interface CreateTrainingPackageCommand {
  name: string;
  licenseCategoryId: number;
  price: number;
  /** e.g. "BAM" */
  currencyCode: string;
  drivingLessons: number;
  theoryLessons: number;
  isEnabled: boolean;
}

/** Training packages. Read: any signed-in user; create: only instructors. */
@Injectable({
  providedIn: 'root'
})
export class TrainingPackagesApiService {
  private readonly baseUrl = `${environment.apiUrl}/TrainingPackages`;
  private http = inject(HttpClient);

  /** GET /TrainingPackages?search=&licenseCategoryId=&paging... */
  list(request: ListTrainingPackagesRequest): Observable<PageResult<ListTrainingPackagesQueryDto>> {
    return this.http.get<PageResult<ListTrainingPackagesQueryDto>>(this.baseUrl, { params: buildHttpParams(request) });
  }

  /** POST /TrainingPackages (instructor) → 201 { id }; 409 if the name exists or the category/currency is not active */
  create(payload: CreateTrainingPackageCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }
}
