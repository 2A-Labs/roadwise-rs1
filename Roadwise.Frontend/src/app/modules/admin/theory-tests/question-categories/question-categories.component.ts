import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, FormGroupDirective, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, Observable, switchMap, tap } from 'rxjs';
import { QuestionCategoriesApiService } from '../../../../api-services/question-categories/question-categories-api.service';
import {
  ListQuestionCategoriesQueryDto,
  ListQuestionCategoriesRequest,
  QUESTION_CATEGORY_CONSTRAINTS,
  SaveQuestionCategoryCommand
} from '../../../../api-services/question-categories/question-categories-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';
import { ConfirmPromptService } from '../../../shared/services/confirm-prompt.service';

interface QuestionCategoryForm {
  name: FormControl<string>;
  description: FormControl<string>;
  points: FormControl<number | null>;
  isEnabled: FormControl<boolean>;
}

/** Validators.required lets "   " through; the backend rejects it, so we reject it here too. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;
}

/**
 * Question categories (/admin/question-categories): list with search and filter,
 * one form for adding and editing, delete with confirmation.
 */
@Component({
  selector: 'app-question-categories',
  standalone: false,
  templateUrl: './question-categories.component.html',
  styleUrl: './question-categories.component.scss'
})
export class QuestionCategoriesComponent
  extends BaseListPagedComponent<ListQuestionCategoriesQueryDto, ListQuestionCategoriesRequest>
  implements OnInit
{
  private api = inject(QuestionCategoriesApiService);
  private confirmPrompt = inject(ConfirmPromptService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly constraints = QUESTION_CATEGORY_CONSTRAINTS;
  readonly displayedColumns = ['name', 'description', 'points', 'isEnabled', 'actions'];

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly enabledFilter = new FormControl<boolean | null>(null);

  readonly form = new FormGroup<QuestionCategoryForm>({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, notBlank, Validators.maxLength(QUESTION_CATEGORY_CONSTRAINTS.nameMaxLength)]
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(QUESTION_CATEGORY_CONSTRAINTS.descriptionMaxLength)]
    }),
    points: new FormControl<number | null>(null, {
      validators: [
        Validators.required,
        Validators.min(QUESTION_CATEGORY_CONSTRAINTS.pointsMin),
        Validators.max(QUESTION_CATEGORY_CONSTRAINTS.pointsMax)
      ]
    }),
    isEnabled: new FormControl(true, { nonNullable: true })
  });

  /** null = adding a new category, a number = editing that category */
  editingId: number | null = null;
  isSaving = false;
  formError: string | null = null;

  constructor() {
    super();
    this.request = new ListQuestionCategoriesRequest();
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

    this.enabledFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((isEnabled) => {
        this.request.isEnabled = isEnabled;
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

  /** Fills the form with the row's data; the same form is then sent as PUT. */
  onEdit(category: ListQuestionCategoriesQueryDto): void {
    this.editingId = category.id;
    this.formError = null;
    this.form.reset({
      name: category.name,
      description: category.description ?? '',
      points: category.points,
      isEnabled: category.isEnabled
    });
  }

  cancelEdit(formDirective: FormGroupDirective): void {
    this.editingId = null;
    this.formError = null;
    formDirective.resetForm({ name: '', description: '', points: null, isEnabled: true });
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
    const command: SaveQuestionCategoryCommand = {
      name: value.name.trim(),
      description: value.description.trim() || null,
      points: value.points!,
      isEnabled: value.isEnabled
    };

    const isEdit = this.editingId !== null;
    const request$: Observable<unknown> = isEdit ? this.api.update(this.editingId!, command) : this.api.create(command);

    this.isSaving = true;
    this.formError = null;

    request$.subscribe({
      next: () => {
        this.isSaving = false;
        this.toaster.success(this.translate.instant(isEdit ? 'QUESTION_CATEGORIES.UPDATED' : 'QUESTION_CATEGORIES.CREATED'));
        this.editingId = null;
        formDirective.resetForm({ name: '', description: '', points: null, isEnabled: true });
        this.loadPagedData();
      },
      error: (err) => {
        this.isSaving = false;
        // 400 → errors under the fields; 404 / 409 → message above the form
        this.formError = applyServerErrors(this.form, err);
      }
    });
  }

  onDelete(category: ListQuestionCategoriesQueryDto): void {
    this.confirmPrompt
      .confirm({
        titleKey: 'QUESTION_CATEGORIES.DELETE_TITLE',
        messageKey: 'QUESTION_CATEGORIES.DELETE_MESSAGE',
        params: { name: category.name },
        confirmKey: 'COMMON.DELETE',
        danger: true
      })
      .pipe(
        filter((confirmed) => confirmed),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(category.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('QUESTION_CATEGORIES.DELETED'));
          if (this.editingId === category.id) {
            this.editingId = null;
            this.form.reset({ name: '', description: '', points: null, isEnabled: true });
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
