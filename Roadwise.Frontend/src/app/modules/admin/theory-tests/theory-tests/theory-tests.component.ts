import { Component, DestroyRef, EventEmitter, inject, OnInit, Output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, FormGroupDirective, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, Observable, switchMap, tap } from 'rxjs';
import { TheoryTestsApiService } from '../../../../api-services/theory-tests/theory-tests-api.service';
import {
  ListTheoryTestsQueryDto,
  ListTheoryTestsRequest,
  SaveTheoryTestCommand,
  THEORY_TEST_CONSTRAINTS,
  TheoryTestStatus
} from '../../../../api-services/theory-tests/theory-tests-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';
import { ConfirmPromptService } from '../../../shared/services/confirm-prompt.service';

interface TheoryTestForm {
  title: FormControl<string>;
  description: FormControl<string>;
  passPercentage: FormControl<number | null>;
  timeLimitMinutes: FormControl<number | null>;
}

const EMPTY_FORM = { title: '', description: '', passPercentage: null, timeLimitMinutes: null };

/** Validators.required lets "   " through; the backend rejects it, so we reject it here too. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;
}

/**
 * Theory tests (/admin/theory-tests): list with search and status filter,
 * one form for creating (always a draft) and editing, delete with confirmation.
 * A published test cannot be edited (the backend returns 409), so its edit button is hidden.
 * Shown as a card of LearningContentComponent.
 */
@Component({
  selector: 'app-theory-tests',
  standalone: false,
  templateUrl: './theory-tests.component.html',
  styleUrls: ['../../../../../styles/portal.scss', './theory-tests.component.scss']
})
export class TheoryTestsComponent
  extends BaseListPagedComponent<ListTheoryTestsQueryDto, ListTheoryTestsRequest>
  implements OnInit
{
  private api = inject(TheoryTestsApiService);
  private confirmPrompt = inject(ConfirmPromptService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly constraints = THEORY_TEST_CONSTRAINTS;

  /** a test was edited, published, unpublished or deleted */
  @Output() changed = new EventEmitter<{ id: number; deleted: boolean }>();

  /** For the filter and the status badge; the translation key is THEORY_TESTS.STATUS_<NAME>. */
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
    }),
    // optional: empty = no time limit
    timeLimitMinutes: new FormControl<number | null>(null, {
      validators: [
        Validators.min(THEORY_TEST_CONSTRAINTS.timeLimitMinutesMin),
        Validators.max(THEORY_TEST_CONSTRAINTS.timeLimitMinutesMax)
      ]
    })
  });

  /** null = creating a new test, a number = editing that test */
  editingId: number | null = null;
  isFormOpen = false;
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

  canEdit(test: ListTheoryTestsQueryDto): boolean {
    return test.status !== TheoryTestStatus.Published;
  }

  /** Fills the form with the row's data; the same form is then sent as PUT. */
  onEdit(test: ListTheoryTestsQueryDto): void {
    this.editingId = test.id;
    this.formError = null;
    this.form.reset({
      title: test.title,
      description: test.description ?? '',
      passPercentage: test.passPercentage,
      timeLimitMinutes: test.timeLimitMinutes
    });
  }

  cancelEdit(formDirective: FormGroupDirective): void {
    this.isFormOpen = false;
    this.editingId = null;
    this.formError = null;
    formDirective.resetForm(EMPTY_FORM);
  }

  /**
   * FormGroupDirective is needed for resetForm(): reset() keeps the "submitted" state,
   * so empty required fields would turn red straight away.
   */
  save(formDirective: FormGroupDirective): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: SaveTheoryTestCommand = {
      title: value.title.trim(),
      description: value.description.trim() || null,
      passPercentage: value.passPercentage!,
      timeLimitMinutes: value.timeLimitMinutes
    };

    const isEdit = this.editingId !== null;
    const request$: Observable<unknown> = isEdit ? this.api.update(this.editingId!, command) : this.api.create(command);

    this.isSaving = true;
    this.formError = null;

    request$.subscribe({
      next: () => {
        this.isSaving = false;
        this.toaster.success(this.translate.instant(isEdit ? 'THEORY_TESTS.UPDATED' : 'THEORY_TESTS.CREATED'));
        if (this.editingId !== null) {
          this.changed.emit({ id: this.editingId, deleted: false });
        }
        this.editingId = null;
        this.isFormOpen = false;
        formDirective.resetForm(EMPTY_FORM);
        this.loadPagedData();
      },
      error: (err) => {
        this.isSaving = false;
        // 400 → errors under the fields; 404 / 409 → message above the form
        this.formError = applyServerErrors(this.form, err);
      }
    });
  }

  /** Draft or unpublished, and has at least one question (the backend checks the same). */
  canPublish(test: ListTheoryTestsQueryDto): boolean {
    return test.status !== TheoryTestStatus.Published && test.questionCount > 0;
  }

  onPublish(test: ListTheoryTestsQueryDto): void {
    this.confirmPrompt
      .confirm({
        titleKey: 'THEORY_TESTS.PUBLISH_TITLE',
        messageKey: 'THEORY_TESTS.PUBLISH_MESSAGE',
        params: { title: test.title },
        confirmKey: 'THEORY_TESTS.PUBLISH'
      })
      .pipe(
        filter((confirmed) => confirmed),
        tap(() => this.startLoading()),
        switchMap(() => this.api.publish(test.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('THEORY_TESTS.PUBLISHED'));
          this.changed.emit({ id: test.id, deleted: false });
          // a published test cannot be edited, so close its form
          if (this.editingId === test.id) {
            this.editingId = null;
            this.form.reset(EMPTY_FORM);
          }
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

  onUnpublish(test: ListTheoryTestsQueryDto): void {
    this.confirmPrompt
      .confirm({
        titleKey: 'THEORY_TESTS.UNPUBLISH_TITLE',
        messageKey: 'THEORY_TESTS.UNPUBLISH_MESSAGE',
        params: { title: test.title },
        confirmKey: 'THEORY_TESTS.UNPUBLISH'
      })
      .pipe(
        filter((confirmed) => confirmed),
        tap(() => this.startLoading()),
        switchMap(() => this.api.unpublish(test.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('THEORY_TESTS.UNPUBLISHED'));
          this.changed.emit({ id: test.id, deleted: false });
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

  onDelete(test: ListTheoryTestsQueryDto): void {
    this.confirmPrompt
      .confirm({
        titleKey: 'THEORY_TESTS.DELETE_TITLE',
        messageKey: 'THEORY_TESTS.DELETE_MESSAGE',
        params: { title: test.title },
        confirmKey: 'COMMON.DELETE',
        danger: true
      })
      .pipe(
        filter((confirmed) => confirmed),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(test.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('THEORY_TESTS.DELETED'));
          this.changed.emit({ id: test.id, deleted: true });
          if (this.editingId === test.id) {
            this.editingId = null;
            this.form.reset(EMPTY_FORM);
          }
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }
}
