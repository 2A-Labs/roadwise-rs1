import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import {
  CategoryResultDto,
  GetTestAttemptResultQueryDto
} from '../../../api-services/test-attempts/test-attempts-api.model';
import { TestAttemptsApiService } from '../../../api-services/test-attempts/test-attempts-api.service';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';

/**
 * Result of a submitted attempt (/client/candidate/attempts/:id/result, #45):
 * score, pass status and result per category. The backend only returns the candidate's own result (404 otherwise).
 * The list of wrong answers and "Review all answers" belong to #47.
 */
@Component({
  selector: 'app-candidate-test-result',
  standalone: false,
  templateUrl: './candidate-test-result.component.html',
  styleUrls: ['../../../../styles/portal.scss', './candidate-test-result.component.scss'],
})
export class CandidateTestResultComponent implements OnInit {
  private api = inject(TestAttemptsApiService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private toaster = inject(ToasterService);
  private destroyRef = inject(DestroyRef);

  /** Circumference of the result circle (radius 52), for the SVG stroke. */
  readonly circleLength = 2 * Math.PI * 52;

  result: GetTestAttemptResultQueryDto | null = null;
  errorMessage: string | null = null;
  isStarting = false;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.api
      .getResult(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => (this.result = result),
        // 404: not your attempt (or it does not exist); 409: not submitted
        error: (err) => (this.errorMessage = getErrorMessage(err))
      });
  }

  /** Length of the green part of the circle. */
  get circleFilled(): number {
    return ((this.result?.percentage ?? 0) / 100) * this.circleLength;
  }

  /** The category with the lowest percentage, shown only when it is not perfect and there is more than one. */
  get weakestCategory(): CategoryResultDto | null {
    const categories = this.result?.categories ?? [];
    if (categories.length < 2) {
      return null;
    }
    const weakest = categories.reduce((a, b) => (this.percentOf(b) < this.percentOf(a) ? b : a));
    return this.percentOf(weakest) < 100 ? weakest : null;
  }

  percentOf(category: CategoryResultDto): number {
    return category.maxScore === 0 ? 0 : (category.score / category.maxScore) * 100;
  }

  /** Below the pass threshold → amber bar, otherwise green. */
  isBelowPass(category: CategoryResultDto): boolean {
    return this.percentOf(category) < (this.result?.passPercentage ?? 0);
  }

  /** "31:05" */
  formatTime(seconds: number): string {
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
  }

  /** "Retake test": starts a new attempt of the same test. */
  retake(): void {
    if (!this.result || this.isStarting) {
      return;
    }
    this.isStarting = true;
    this.api.start({ theoryTestId: this.result.theoryTestId }).subscribe({
      next: (response) => this.router.navigate(['/client/candidate/attempts', response.id]),
      // e.g. 404 when the test was unpublished in the meantime
      error: (err: HttpErrorResponse) => {
        this.isStarting = false;
        this.toaster.error(getErrorMessage(err));
      }
    });
  }
}
