import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import {
  CandidatesApiService,
  ListCandidatesQueryDto,
  ListCandidatesRequest
} from '../../../api-services/candidates/candidates-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * Lista kandidata za instruktora (/client/instructor/candidates): pretraga po imenu,
 * prezimenu ili emailu, straničenje, klik na red otvara detalje kandidata.
 * Isti obrazac kao QuestionCategoriesComponent (BaseListPagedComponent).
 */
@Component({
  selector: 'app-candidates-list',
  standalone: false,
  templateUrl: './candidates-list.component.html',
  styleUrl: './candidates-list.component.scss',
})
export class CandidatesListComponent
  extends BaseListPagedComponent<ListCandidatesQueryDto, ListCandidatesRequest>
  implements OnInit
{
  private api = inject(CandidatesApiService);
  private destroyRef = inject(DestroyRef);

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly displayedColumns = ['name', 'email', 'city'];

  constructor() {
    super();
    this.request = new ListCandidatesRequest();
  }

  ngOnInit(): void {
    this.initList();

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((search) => {
        this.request.search = search.trim() || null;
        this.request.paging.page = 1;
        this.loadPagedData();
      });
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
