import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreatedResponse } from '../../core/models/created-response';

/** Body for POST /Payments */
export interface CreatePaymentCommand {
  enrollmentId: number;
  /** in KM */
  amount: number;
}

/** Payments of candidates. Only instructors can call these endpoints. */
@Injectable({
  providedIn: 'root'
})
export class PaymentsApiService {
  private readonly baseUrl = `${environment.apiUrl}/Payments`;
  private http = inject(HttpClient);

  /** POST /Payments → 201 { id }; 409 if the amount is more than what is left to pay or the package is not in KM */
  create(payload: CreatePaymentCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }
}
