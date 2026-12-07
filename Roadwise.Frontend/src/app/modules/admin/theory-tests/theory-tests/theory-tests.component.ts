import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, FormGroupDirective, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { TheoryTestsApiService } from '../../../../api-services/theory-tests/theory-tests-api.service';
import {
  CreateTheoryTestCommand,
  ListTheoryTestsQueryDto,
  ListTheoryTestsRequest,
  THEORY_TEST_CONSTRAINTS,
  TheoryTestStatus
} from '../../../../api-services/theory-tests/theory-tests-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';

interface TheoryTestForm {
  title: FormControl<string>;
  description: FormControl<string>;
  passPercentage: FormControl<number | null>;
}

/** Validators.required propušta "   "; backend ga odbija, pa ga odbijamo i ovdje. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;
}

/**
 * Teorijski testovi (/admin/theory-tests): lista sa pretragom i filterom po statusu,
 * forma za novi test (uvijek nastaje kao nacrt). Izmjena i brisanje dolaze u #33.
 */
@Component({
  selector: 'app-theory-tests',
  standalone: false,
  templateUrl: './theory-tests.component.html',
  styleUrl: './theory-tests.component.scss'
})
export class TheoryTestsComponent
  extends BaseListPagedComponent<ListTheoryTestsQueryDto, ListTheoryTestsRequest>
  implements OnInit
{
  private api = inject(TheoryTestsApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly constraints = THEORY_TEST_CONSTRAINTS;
  readonly displayedColumns = ['title', 'passPercentage', 'status', 'createdAtUtc'];

  /** Za filter i oznaku statusa; ključ prevoda je THEORY_TESTS.STATUS_<NAZIV>. */
  readonly statuses = [
    { value: TheoryTestStatus.Draft, key: 'THEORY_TESTS.STATUS_DRAFT', css: 'draft' },
    { value: TheoryTestStatus.Published, key: 'THEORY_TESTS.STATUS_PUBLISHED', css: 'published' },
    { value: TheoryTestStatus.Unpublished, key: 'THEORY_TESTS.STATUS_UNPUBLISHED', css: 'unpublished' }
  ];

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly statusFilter = new FormControl<TheoryTestStatus | null>(null);

  readonly form = new FormGroup<TheoryTestForm>({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, notBlank, Validators.maxLength(THEORY_TEST_CONSTRAINTS.titleMaxLength)]
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(THEORY_TEST_CONSTRAINTS.descriptionMaxLength)]
    }),
    passPercentage: new FormControl<number | null>(null, {
      validators: [
        Validators.required,
        Validators.min(THEORY_TEST_CONSTRAINTS.passPercentageMin),
        Validators.max(THEORY_TEST_CONSTRAINTS.passPercentageMax)
      ]
    })
  });

  isSaving = false;
  formError: string | null = null;

  constructor() {
    super();
    this.request = new ListTheoryTestsRequest();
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

    this.statusFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((status) => {
        this.request.status = status;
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

  statusOf(status: TheoryTestStatus) {
    return this.statuses.find((s) => s.value === status) ?? this.statuses[0];
  }

  /**
   * FormGroupDirective je potreban za resetForm(): reset() ne briše "submitted" stanje,
   * pa bi prazna obavezna polja odmah bila crvena.
   */
  save(formDirective: FormGroupDirective): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: CreateTheoryTestCommand = {
      title: value.title.trim(),
      description: value.description.trim() || null,
      passPercentage: value.passPercentage!
    };

    this.isSaving = true;
    this.formError = null;

    this.api.create(command).subscribe({
      next: () => {
        this.isSaving = false;
        this.toaster.success(this.translate.instant('THEORY_TESTS.CREATED'));
        formDirective.resetForm({ title: '', description: '', passPercentage: null });
        this.loadPagedData();
      },
      error: (err) => {
        this.isSaving = false;
        // 400 → greške ispod polja; ostalo → poruka iznad forme
        this.formError = applyServerErrors(this.form, err);
      }
    });
  }
}
