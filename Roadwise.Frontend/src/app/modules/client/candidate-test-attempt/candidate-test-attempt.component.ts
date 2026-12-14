import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import {
  AttemptQuestionDto,
  GetTestAttemptByIdQueryDto
} from '../../../api-services/test-attempts/test-attempts-api.model';
import { TestAttemptsApiService } from '../../../api-services/test-attempts/test-attempts-api.service';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';
import { ConfirmPromptComponent } from '../../shared/components/confirm-prompt/confirm-prompt.component';
import { ConfirmPromptService } from '../../shared/services/confirm-prompt.service';

/**
 * An unfinished test attempt (/client/candidate/attempts/:id): one question at a time.
 * The candidate marks one or more answers (#41); the selection is saved when they move to another question
 * or leave the test. "Finish test" hands it in (#42). With a time limit, a countdown hands it in at zero (#43).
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
  private confirmPrompt = inject(ConfirmPromptService);
  private destroyRef = inject(DestroyRef);

  /** Letters shown before the answers (a question has at most 4 answers). */
  readonly letters = ['A', 'B', 'C', 'D'];

  attempt: GetTestAttemptByIdQueryDto | null = null;
  /** index in attempt.questions (0-based), the number shown to the candidate is index + 1 */
  currentIndex = 0;
  /** true while the attempt is being handed in, so "Finish test" cannot be clicked twice */
  isSubmitting = false;
  /** the open "hand in the test?" prompt, so the countdown can close it when time is up */
  private finishPrompt: MatDialogRef<ConfirmPromptComponent, boolean> | null = null;
  errorMessage: string | null = null;

  /** seconds left on the countdown, or null if the test has no time limit */
  secondsLeft: number | null = null;
  /** the last 5 minutes are shown in red */
  readonly warningSeconds = 5 * 60;
  private timerId: ReturnType<typeof setInterval> | null = null;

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
          this.startCountdown(attempt.secondsLeft);
        },
        // 404 (not your attempt) or 409 (already finished)
        error: (err) => (this.errorMessage = getErrorMessage(err))
      });
  }

  /** "mm:ss" for the countdown, e.g. 32:15 (hours are shown as minutes, e.g. 90:00) */
  get timeLeftText(): string {
    const seconds = this.secondsLeft ?? 0;
    const minutes = Math.floor(seconds / 60);
    return `${minutes}:${String(seconds % 60).padStart(2, '0')}`;
  }

  /**
   * Counts down from the server's number of seconds (not from the computer's clock).
   * The server checks the deadline again on every save and on submit, so changing this number in the browser does not help.
   */
  private startCountdown(secondsLeft: number | null): void {
    this.secondsLeft = secondsLeft;
    if (secondsLeft === null) {
      return;
    }

    this.timerId = setInterval(() => {
      this.secondsLeft = Math.max(0, this.secondsLeft! - 1);
      if (this.secondsLeft === 0) {
        this.stopCountdown();
        this.submit(true);
      }
    }, 1000);
    this.destroyRef.onDestroy(() => this.stopCountdown());
  }

  private stopCountdown(): void {
    if (this.timerId !== null) {
      clearInterval(this.timerId);
      this.timerId = null;
    }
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

  /** "Finish test": always asks first, and says how many questions are not answered. */
  openFinishPrompt(): void {
    if (!this.attempt || this.isSubmitting || this.finishPrompt) {
      return;
    }

    this.finishPrompt = this.confirmPrompt.open({
      titleKey: 'CANDIDATE.ATTEMPT.FINISH_TITLE',
      messageKey: 'CANDIDATE.ATTEMPT.FINISH_MESSAGE',
      warning:
        this.unansweredCount > 0
          ? this.translate.instant('CANDIDATE.ATTEMPT.FINISH_UNANSWERED', { count: this.unansweredCount })
          : undefined,
      confirmKey: 'CANDIDATE.ATTEMPT.FINISH'
    });

    this.finishPrompt.afterClosed().subscribe((confirmed) => {
      this.finishPrompt = null;
      if (confirmed) {
        this.submit();
      }
    });
  }

  /**
   * Saves the current question first, then hands in the attempt.
   * timeIsUp: called by the countdown at zero, without the prompt.
   */
  submit(timeIsUp = false): void {
    if (!this.attempt || this.isSubmitting) {
      return;
    }
    const attemptId = this.attempt.id;
    this.isSubmitting = true;
    // time is up while the prompt is open: close it, the test is handed in anyway
    this.finishPrompt?.close(false);
    this.stopCountdown();

    this.saveCurrent(() => {
      this.api.submit(attemptId).subscribe({
        next: () => {
          // straight to the result (#45); when time ran out, say why the test ended
          if (timeIsUp) {
            this.toaster.success(this.translate.instant('CANDIDATE.ATTEMPT.TIME_UP'));
          }
          this.router.navigate(['/client/candidate/attempts', attemptId, 'result']);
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

    if (err.status === 409) {
      this.toaster.error(this.translate.instant('CANDIDATE.ATTEMPT.CLOSED'));
      this.router.navigate(['/client/candidate/theory']);
      return;
    }
    this.toaster.error(getErrorMessage(err));
  }
}
