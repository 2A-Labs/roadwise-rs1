import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';

/** Row of GET /DrivingSlots/mine */
export interface ListMyDrivingSlotsQueryDto {
  id: number;
  startsAtUtc: string;
  endsAtUtc: string;
}

/** Body for POST /DrivingSlots (Date is sent as UTC) */
export interface CreateDrivingSlotCommand {
  startsAtUtc: Date;
  endsAtUtc: Date;
}

/** Available driving slots. Only instructors can call these endpoints. */
@Injectable({
  providedIn: 'root'
})
export class DrivingSlotsApiService {
  private readonly baseUrl = `${environment.apiUrl}/DrivingSlots`;
  private http = inject(HttpClient);

  /** GET /DrivingSlots/mine?fromUtc=&toUtc= → own slots that start in the period (toUtc is not included) */
  listMine(fromUtc: Date, toUtc: Date): Observable<ListMyDrivingSlotsQueryDto[]> {
    return this.http.get<ListMyDrivingSlotsQueryDto[]>(`${this.baseUrl}/mine`, {
      params: buildHttpParams({ fromUtc, toUtc })
    });
  }

  /** POST /DrivingSlots → 201 { id }; 409 if the slot is in the past */
  create(payload: CreateDrivingSlotCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }
}
