import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import {
  ListTheoryTestsQueryDto,
  ListTheoryTestsRequest
} from '../../../api-services/theory-tests/theory-tests-api.model';
import { TheoryTestsApiService } from '../../../api-services/theory-tests/theory-tests-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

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
  private destroyRef = inject(DestroyRef);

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
