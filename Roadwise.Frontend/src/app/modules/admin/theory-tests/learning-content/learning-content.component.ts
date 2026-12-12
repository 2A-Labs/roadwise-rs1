import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';

/**
 * Learning content of the owner: question bank of the chosen test + list of tests.
 * Routes: /admin/theory-tests (no test chosen) and /admin/theory-tests/:id/questions.
 */
@Component({
  selector: 'app-learning-content',
  standalone: false,
  templateUrl: './learning-content.component.html',
  styleUrls: ['../../../../../styles/portal.scss', './learning-content.component.scss'],
})
export class LearningContentComponent {
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  protected testId = toSignal(this.route.paramMap.pipe(map((params) => params.get('id'))), {
    initialValue: null,
  });

  // A new key makes the template create the child component again, so it reloads its data.
  private questionsVersion = signal(0);
  protected questionsKey = computed(() => `${this.testId()}-${this.questionsVersion()}`);
  protected testsKey = signal(0);

  /** The number of questions decides whether a test can be published. */
  protected onQuestionsChanged(): void {
    this.testsKey.update((v) => v + 1);
  }

  /** The status of the chosen test decides whether its questions can be edited. */
  protected onTestChanged(change: { id: number; deleted: boolean }): void {
    if (String(change.id) !== this.testId()) {
      return;
    }
    if (change.deleted) {
      this.router.navigate(['/admin/theory-tests']);
    } else {
      this.questionsVersion.update((v) => v + 1);
    }
  }
}
