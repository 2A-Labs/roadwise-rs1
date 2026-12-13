import { Component, DestroyRef, HostListener, inject, OnInit } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import {
  AttemptQuestionDto,
  GetTestAttemptByIdQueryDto
} from '../../../api-services/test-attempts/test-attempts-api.model';
import { TestAttemptsApiService } from '../../../api-services/test-attempts/test-attempts-api.service';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';

/**
 * An unfinished test attempt (/client/candidate/attempts/:id): one question at a time.
 * The candidate marks one or more answers (#41); the selection is saved when they move to another question
 * or leave the test. "Finish test" hands it in (#42). The time limit (#43) comes in its own issue.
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
  private router = inject(Router);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  /** Letters shown before the answers (a question has at most 4 answers). */
  readonly letters = ['A', 'B', 'C', 'D'];

  attempt: GetTestAttemptByIdQueryDto | null = null;
  /** index in attempt.questions (0-based), the number shown to the candidate is index + 1 */
  currentIndex = 0;
  /** true while the attempt is being handed in, so "Finish test" cannot be clicked twice */
  isSubmitting = false;
  /** the "hand in the test?" prompt is open */
  isFinishPromptOpen = false;
  errorMessage: string | null = null;

  /** marked answers per question id (what the candidate sees, saved or not yet) */
  private selected = new Map<number, Set<number>>();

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

  get answeredCount(): number {
    return this.attempt?.questions.filter((q) => this.isAnswered(q.id)).length ?? 0;
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.api
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (attempt) => {
          this.attempt = attempt;
          // start from what is already saved, e.g. after a refresh
          for (const q of attempt.questions) {
            this.selected.set(q.id, new Set(q.selectedAnswerIds));
          }
        },
        // 404 (not your attempt) or 409 (already finished)
        error: (err) => (this.errorMessage = getErrorMessage(err))
      });
  }

  isSelected(questionId: number, answerId: number): boolean {
    return this.selected.get(questionId)?.has(answerId) ?? false;
  }

  isAnswered(questionId: number): boolean {
    return (this.selected.get(questionId)?.size ?? 0) > 0;
  }

  /** Marks or unmarks an answer; more than one answer can be marked. */
  toggleAnswer(answerId: number): void {
    const question = this.currentQuestion;
    if (!question) {
      return;
    }

    const answers = this.selected.get(question.id)!;
    if (answers.has(answerId)) {
      answers.delete(answerId);
    } else {
      answers.add(answerId);
    }
  }

  goTo(index: number): void {
    if (index < 0 || index >= this.questionCount || index === this.currentIndex) {
      return;
    }
    this.saveCurrent();
    this.currentIndex = index;
  }

  previous(): void {
    this.goTo(this.currentIndex - 1);
  }

  next(): void {
    this.goTo(this.currentIndex + 1);
  }

  /** Saves the current question first, so leaving does not lose the last selection. */
  leave(): void {
    this.saveCurrent(() => this.router.navigate(['/client/candidate/theory']));
  }

  /** number of questions without a marked answer, shown in the prompt */
  get unansweredCount(): number {
    return this.questionCount - this.answeredCount;
  }

  /** "Finish test": always asks first. Unanswered questions are allowed. */
  openFinishPrompt(): void {
    if (this.attempt && !this.isSubmitting) {
      this.isFinishPromptOpen = true;
    }
  }

  closeFinishPrompt(): void {
    if (!this.isSubmitting) {
      this.isFinishPromptOpen = false;
    }
  }

  /** Escape closes the prompt, like a normal dialog. */
  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.closeFinishPrompt();
  }

  /** Saves the current question first, then hands in the attempt. */
  submit(): void {
    if (!this.attempt || this.isSubmitting) {
      return;
    }
    const attemptId = this.attempt.id;
    this.isSubmitting = true;

    this.saveCurrent(() => {
      this.api.submit(attemptId).subscribe({
        next: () => {
          // the result page comes in #45; until then back to the list
          this.toaster.success(this.translate.instant('CANDIDATE.ATTEMPT.SUBMITTED'));
          this.router.navigate(['/client/candidate/theory']);
        },
        error: (err: HttpErrorResponse) => this.onSaveError(err)
      });
    });
  }

  /**
   * Sends the current question's selection on every move, also when it did not change:
   * saving the same selection again does nothing on the server, but a closed attempt (old tab) is noticed
   * in either direction. Not cancelled when the page closes, so the save still finishes after "Leave test".
   */
  private saveCurrent(done?: () => void): void {
    const question = this.currentQuestion;
    if (!this.attempt || !question) {
      done?.();
      return;
    }

    const answerIds = [...this.selected.get(question.id)!];

    this.api.saveAnswer(this.attempt.id, question.id, { answerIds }).subscribe({
      next: () => done?.(),
      error: (err: HttpErrorResponse) => this.onSaveError(err)
    });
  }

  /** 409: the attempt is not open anymore (submitted, or another test was started, e.g. in another tab) → back to the theory page. */
  private onSaveError(err: HttpErrorResponse): void {
    this.isSubmitting = false;
    this.isFinishPromptOpen = false;

    if (err.status === 409) {
      this.toaster.error(this.translate.instant('CANDIDATE.ATTEMPT.CLOSED'));
      this.router.navigate(['/client/candidate/theory']);
      return;
    }
    this.toaster.error(getErrorMessage(err));
  }
}
