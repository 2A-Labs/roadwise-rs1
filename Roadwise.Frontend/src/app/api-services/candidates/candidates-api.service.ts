import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreatedResponse } from '../../core/models/created-response';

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

  /** POST /Candidates → 201 { id }; 409 if the email is already registered */
  create(payload: CreateCandidateCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }
}
