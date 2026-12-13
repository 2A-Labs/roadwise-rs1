import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import {
  AttemptQuestionDto,
  GetTestAttemptByIdQueryDto
} from '../../../api-services/test-attempts/test-attempts-api.model';
import { TestAttemptsApiService } from '../../../api-services/test-attempts/test-attempts-api.service';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * An unfinished test attempt (/client/candidate/attempts/:id): one question at a time.
 * Choosing answers (#41), finishing the test (#42) and the time limit (#43) come in their own issues.
 * Leaving the page does not end the attempt: the candidate can continue it from the theory page.
 */
@Component({
  selector: 'app-candidate-test-attempt',
  standalone: false,
  templateUrl: './candidate-test-attempt.component.html',
  styleUrls: ['../../../../styles/portal.scss', './candidate-test-attempt.component.scss'],
})
export class CandidateTestAttemptComponent implements OnInit {
  private api = inject(TestAttemptsApiService);
  private route = inject(ActivatedRoute);
  private destroyRef = inject(DestroyRef);

  /** Letters shown before the answers (a question has at most 4 answers). */
  readonly letters = ['A', 'B', 'C', 'D'];

  attempt: GetTestAttemptByIdQueryDto | null = null;
  /** index in attempt.questions (0-based), the number shown to the candidate is index + 1 */
  currentIndex = 0;
  isLoading = true;
  errorMessage: string | null = null;

  get currentQuestion(): AttemptQuestionDto | null {
    return this.attempt?.questions[this.currentIndex] ?? null;
  }

  get questionCount(): number {
    return this.attempt?.questions.length ?? 0;
  }

  /** width of the progress bar, in percent */
  get progress(): number {
    return this.questionCount === 0 ? 0 : ((this.currentIndex + 1) / this.questionCount) * 100;
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.api
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (attempt) => {
          this.attempt = attempt;
          this.isLoading = false;
        },
        // 404 (not your attempt) or 409 (already finished)
        error: (err) => {
          this.errorMessage = getErrorMessage(err);
          this.isLoading = false;
        }
      });
  }

  goTo(index: number): void {
    if (index >= 0 && index < this.questionCount) {
      this.currentIndex = index;
    }
  }

  previous(): void {
    this.goTo(this.currentIndex - 1);
  }

  next(): void {
    this.goTo(this.currentIndex + 1);
  }
}
