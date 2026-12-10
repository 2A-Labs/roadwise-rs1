import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import {
  CandidatesApiService,
  GetCandidateByIdQueryDto
} from '../../../api-services/candidates/candidates-api.service';
import { BaseComponent } from '../../../core/components/base-classes/base-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/** Detalji jednog kandidata (/client/instructor/candidates/:id). */
@Component({
  selector: 'app-candidate-details',
  standalone: false,
  templateUrl: './candidate-details.component.html',
  styleUrls: ['../../../../styles/portal.scss', './candidate-details.component.scss'],
})
export class CandidateDetailsComponent extends BaseComponent implements OnInit {
  private api = inject(CandidatesApiService);
  private route = inject(ActivatedRoute);

  candidate: GetCandidateByIdQueryDto | null = null;

  protected readonly maneuvers = ['GEARS', 'CITY', 'ROUNDABOUTS', 'PARALLEL', 'REVERSE', 'HILL', 'HIGHWAY'].map(
    (key) => `INSTRUCTOR.PROFILE.MANEUVER_${key}`
  );
  protected readonly areas = ['SIGNS', 'RIGHT_OF_WAY', 'RULES', 'SAFETY', 'FIRST_AID'].map(
    (key) => `INSTRUCTOR.PROFILE.AREA_${key}`
  );

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.startLoading();
    this.api.getById(id).subscribe({
      next: (candidate) => {
        this.candidate = candidate;
        this.stopLoading();
      },
      // npr. 404 ako kandidat ne postoji
      error: (err) => this.stopLoading(getErrorMessage(err))
    });
  }
}
