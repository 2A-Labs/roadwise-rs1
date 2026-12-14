import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  ListMyTestAttemptsQueryDto,
  ListMyTestAttemptsRequest
} from '../../../api-services/test-attempts/test-attempts-api.model';
import { TestAttemptsApiService } from '../../../api-services/test-attempts/test-attempts-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * Test history (#46), shown under the practice tests on the theory page:
 * the candidate's own submitted attempts, newest first, paged. Statistics go to "My progress".
 * A row opens the result page (#45).
 */
@Component({
  selector: 'app-candidate-test-history',
  standalone: false,
  templateUrl: './candidate-test-history.component.html',
  styleUrls: ['../../../../styles/portal.scss', './candidate-test-history.component.scss'],
})
export class CandidateTestHistoryComponent
  extends BaseListPagedComponent<ListMyTestAttemptsQueryDto, ListMyTestAttemptsRequest>
  implements OnInit
{
  private api = inject(TestAttemptsApiService);
  private destroyRef = inject(DestroyRef);

  constructor() {
    super();
    this.request = new ListMyTestAttemptsRequest();
  }

  ngOnInit(): void {
    this.initList();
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
