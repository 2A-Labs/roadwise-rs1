import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Router } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { TestAttemptsApiService } from '../../../api-services/test-attempts/test-attempts-api.service';
import {
  ListTheoryTestsQueryDto,
  ListTheoryTestsRequest
} from '../../../api-services/theory-tests/theory-tests-api.model';
import { TheoryTestsApiService } from '../../../api-services/theory-tests/theory-tests-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';

/** Tabs at the top of the theory page. Only 'tests' has content for now. */
export type TheoryTab = 'videos' | 'documents' | 'tests';

/**
 * Theory page for candidates (/client/candidate/theory).
 * The design puts video lessons, documents and practice tests on one page with tabs.
 * Video lessons and documents are placeholders until their issues; the tests tab lists published tests (#39).
 */
@Component({
  selector: 'app-candidate-theory',
  standalone: false,
  templateUrl: './candidate-theory.component.html',
  styleUrls: ['../../../../styles/portal.scss', './candidate-theory.component.scss'],
})
export class CandidateTheoryComponent
  extends BaseListPagedComponent<ListTheoryTestsQueryDto, ListTheoryTestsRequest>
  implements OnInit
{
  private api = inject(TheoryTestsApiService);
  private attemptsApi = inject(TestAttemptsApiService);
  private toaster = inject(ToasterService);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);

  /** true while a start request is running, so a double click does not send two requests */
  isStarting = false;

  readonly tabs: { value: TheoryTab; key: string }[] = [
    { value: 'videos', key: 'CANDIDATE.THEORY.TAB_VIDEOS' },
    { value: 'documents', key: 'CANDIDATE.THEORY.TAB_DOCUMENTS' },
    { value: 'tests', key: 'CANDIDATE.THEORY.TAB_TESTS' }
  ];

  // Tests is the default tab because it is the only one with content so far.
  activeTab: TheoryTab = 'tests';

  readonly searchControl = new FormControl<string>('', { nonNullable: true });

  constructor() {
    super();
    this.request = new ListTheoryTestsRequest();
  }

  ngOnInit(): void {
    // No status filter is sent: the backend always returns only published tests to a candidate.
    this.initList();

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((search) => {
        this.request.search = search.trim() || null;
        this.request.paging.page = 1;
        this.loadPagedData();
      });
  }

  selectTab(tab: TheoryTab): void {
    this.activeTab = tab;
  }

  /**
   * Click on a test: starts a new attempt and opens it.
   * The backend closes the candidate's other unfinished attempt, so there is nothing to ask here.
   */
  openTest(test: ListTheoryTestsQueryDto): void {
    if (this.isStarting) {
      return;
    }
    this.startAttempt(test.id);
  }

  private startAttempt(testId: number): void {
    this.isStarting = true;
    this.attemptsApi.start({ theoryTestId: testId }).subscribe({
      next: (response) => this.goToAttempt(response.id),
      error: (err) => this.onStartError(err)
    });
  }

  private goToAttempt(attemptId: number): void {
    this.router.navigate(['/client/candidate/attempts', attemptId]);
  }

  /** e.g. 404 when the test was unpublished in the meantime: show the message and reload the list. */
  private onStartError(err: HttpErrorResponse): void {
    this.isStarting = false;
    this.toaster.error(getErrorMessage(err));
    this.loadPagedData();
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .list(this.request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.handlePageResult(response);
          this.stopLoading();
        },
        error: (err) => this.stopLoading(getErrorMessage(err))
      });
  }
}
