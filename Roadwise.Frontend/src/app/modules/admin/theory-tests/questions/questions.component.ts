import { Component, DestroyRef, ElementRef, EventEmitter, inject, OnInit, Output, ViewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormArray,
  FormControl,
  FormGroup,
  FormGroupDirective,
  ValidationErrors,
  Validators
} from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, map, Observable, of, switchMap, tap } from 'rxjs';
import { QuestionsApiService } from '../../../../api-services/questions/questions-api.service';
import {
  ListQuestionsQueryDto,
  ListQuestionsRequest,
  QUESTION_CONSTRAINTS,
  SaveQuestionCommand
} from '../../../../api-services/questions/questions-api.model';
import { QuestionCategoriesApiService } from '../../../../api-services/question-categories/question-categories-api.service';
import {
  ListQuestionCategoriesQueryDto,
  ListQuestionCategoriesRequest
} from '../../../../api-services/question-categories/question-categories-api.model';
import { TheoryTestsApiService } from '../../../../api-services/theory-tests/theory-tests-api.service';
import { GetTheoryTestByIdQueryDto, TheoryTestStatus } from '../../../../api-services/theory-tests/theory-tests-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../../core/services/toaster.service';
import { ConfirmPromptService } from '../../../shared/services/confirm-prompt.service';

interface AnswerForm {
  text: FormControl<string>;
  isCorrect: FormControl<boolean>;
}

interface QuestionForm {
  questionCategoryId: FormControl<number | null>;
  text: FormControl<string>;
  answers: FormArray<FormGroup<AnswerForm>>;
}

/** Validators.required lets "   " through; the backend rejects it, so we reject it here too. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;
}

/** Same rule as the backend validator: at least one answer must be correct. */
function atLeastOneCorrect(control: AbstractControl): ValidationErrors | null {
  const answers = control.value as { isCorrect: boolean }[];
  return answers.some((a) => a.isCorrect) ? null : { noCorrectAnswer: true };
}

/**
 * Questions of one theory test (/admin/theory-tests/:id/questions):
 * list with answers (correct ones marked), search and category filter,
 * one form for adding and editing a question with 2–4 answers (points come from the chosen category),
 * and delete with confirmation.
 * Questions of a published test cannot be changed (the backend returns 409), so the form and actions are hidden.
 */
@Component({
  selector: 'app-questions',
  standalone: false,
  templateUrl: './questions.component.html',
  styleUrls: ['../../../../../styles/portal.scss', './questions.component.scss']
})
export class QuestionsComponent
  extends BaseListPagedComponent<ListQuestionsQueryDto, ListQuestionsRequest>
  implements OnInit
{
  private route = inject(ActivatedRoute);
  private api = inject(QuestionsApiService);
  private testsApi = inject(TheoryTestsApiService);
  private categoriesApi = inject(QuestionCategoriesApiService);
  private toaster = inject(ToasterService);
  private confirmPrompt = inject(ConfirmPromptService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly constraints = QUESTION_CONSTRAINTS;
  readonly TestStatus = TheoryTestStatus;

  /** a question was added, edited or deleted */
  @Output() changed = new EventEmitter<void>();

  readonly testId = Number(this.route.snapshot.paramMap.get('id'));
  test: GetTheoryTestByIdQueryDto | null = null;

  /**
   * All categories for the filter. The form offers only enabled ones,
   * plus the current category of the question being edited (it may stay even if it was disabled).
   */
  categories: ListQuestionCategoriesQueryDto[] = [];
  get enabledCategories(): ListQuestionCategoriesQueryDto[] {
    return this.categories.filter((c) => c.isEnabled || c.id === this.editingCategoryId);
  }

  /** null = adding a new question, a number = editing that question */
  editingId: number | null = null;
  private editingCategoryId: number | null = null;

  /** Image of the question being edited (already on the server), or null. */
  editingImageUrl: string | null = null;
  /** Image chosen in the drop zone; uploaded after the question is saved. */
  imageFile: File | null = null;
  /** true = remove the saved image when the question is saved. */
  removeImage = false;

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly categoryFilter = new FormControl<number | null>(null);

  readonly form = new FormGroup<QuestionForm>({
    questionCategoryId: new FormControl<number | null>(null, { validators: [Validators.required] }),
    text: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, notBlank, Validators.maxLength(QUESTION_CONSTRAINTS.textMaxLength)]
    }),
    answers: new FormArray<FormGroup<AnswerForm>>([], { validators: [atLeastOneCorrect] })
  });

  @ViewChild('formCard') private formCard?: ElementRef<HTMLElement>;
  @ViewChild('formDirective') private formDirective?: FormGroupDirective;

  isSaving = false;
  formError: string | null = null;

  constructor() {
    super();
    this.request = new ListQuestionsRequest();
    this.resetAnswers();
  }

  get answers(): FormArray<FormGroup<AnswerForm>> {
    return this.form.controls.answers;
  }

  get isPublished(): boolean {
    return this.test?.status === TheoryTestStatus.Published;
  }

  ngOnInit(): void {
    this.loadTest();
    this.loadCategories();
    this.initList();

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((search) => {
        this.request.search = search.trim() || null;
        this.request.paging.page = 1;
        this.loadPagedData();
      });

    this.categoryFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((categoryId) => {
        this.request.questionCategoryId = categoryId;
        this.request.paging.page = 1;
        this.loadPagedData();
      });
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .list(this.testId, this.request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.handlePageResult(response);
          this.stopLoading();
        },
        error: (err) => this.stopLoading(getErrorMessage(err))
      });
  }

  private loadTest(): void {
    this.testsApi
      .getById(this.testId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (test) => (this.test = test),
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }

  private loadCategories(): void {
    const request = new ListQuestionCategoriesRequest();
    request.paging = { ...allItemsPaging };

    this.categoriesApi
      .list(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => (this.categories = response.items),
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }

  private createAnswer(): FormGroup<AnswerForm> {
    return new FormGroup<AnswerForm>({
      text: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, notBlank, Validators.maxLength(QUESTION_CONSTRAINTS.answerTextMaxLength)]
      }),
      isCorrect: new FormControl(false, { nonNullable: true })
    });
  }

  /** A new question starts with the minimum number of empty answers. */
  private resetAnswers(): void {
    this.answers.clear();
    for (let i = 0; i < QUESTION_CONSTRAINTS.answersMin; i++) {
      this.answers.push(this.createAnswer());
    }
  }

  addAnswer(): void {
    if (this.answers.length < QUESTION_CONSTRAINTS.answersMax) {
      this.answers.push(this.createAnswer());
    }
  }

  removeAnswer(index: number): void {
    if (this.answers.length > QUESTION_CONSTRAINTS.answersMin) {
      this.answers.removeAt(index);
    }
  }

  /** Fills the form with the row's data (answers included); the same form is then sent as PUT. */
  onEdit(question: ListQuestionsQueryDto): void {
    this.editingId = question.id;
    this.editingCategoryId = question.questionCategoryId;
    this.editingImageUrl = question.imageUrl;
    this.resetImage();
    this.formError = null;

    this.answers.clear();
    question.answers.forEach(() => this.answers.push(this.createAnswer()));
    this.form.reset({
      questionCategoryId: question.questionCategoryId,
      text: question.text,
      answers: question.answers.map((a) => ({ text: a.text, isCorrect: a.isCorrect }))
    });
    // On a narrow screen the form is below the list.
    this.formCard?.nativeElement.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  /** "New question" button: empty form, scrolled into view. */
  onNew(): void {
    if (this.formDirective) {
      this.cancelEdit(this.formDirective);
    }
    this.formCard?.nativeElement.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  cancelEdit(formDirective: FormGroupDirective): void {
    this.editingId = null;
    this.editingCategoryId = null;
    this.editingImageUrl = null;
    this.resetImage();
    this.formError = null;
    this.resetAnswers();
    formDirective.resetForm({ questionCategoryId: null, text: '', answers: this.answers.getRawValue() });
  }

  /**
   * FormGroupDirective is needed for resetForm(): reset() keeps the "submitted" state,
   * so empty required fields would turn red straight away.
   * The category stays selected, because the owner usually adds several similar questions in a row.
   */
  save(formDirective: FormGroupDirective): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: SaveQuestionCommand = {
      questionCategoryId: value.questionCategoryId!,
      text: value.text.trim(),
      answers: value.answers.map((a) => ({ text: a.text.trim(), isCorrect: a.isCorrect }))
    };

    const isEdit = this.editingId !== null;
    const save$: Observable<number> = isEdit
      ? this.api.update(this.testId, this.editingId!, command).pipe(map(() => this.editingId!))
      : this.api.create(this.testId, command).pipe(map((created) => created.id));

    // The image needs the question's id, so it goes in a second request, after the question is saved.
    const imageFile = this.imageFile;
    const removeImage = this.removeImage && this.editingImageUrl !== null;
    const request$ = save$.pipe(
      switchMap((id) => {
        if (imageFile) {
          return this.api.uploadImage(this.testId, id, imageFile);
        }
        return removeImage ? this.api.deleteImage(this.testId, id) : of(null);
      })
    );

    this.isSaving = true;
    this.formError = null;

    request$.subscribe({
      next: () => {
        this.isSaving = false;
        this.toaster.success(this.translate.instant(isEdit ? 'QUESTIONS.UPDATED' : 'QUESTIONS.CREATED'));
        this.editingId = null;
        this.editingCategoryId = null;
        this.editingImageUrl = null;
        this.resetImage();
        this.resetAnswers();
        formDirective.resetForm({
          questionCategoryId: value.questionCategoryId,
          text: '',
          answers: this.answers.getRawValue()
        });
        this.loadPagedData();
        this.changed.emit();
      },
      error: (err) => {
        this.isSaving = false;
        // The question may already be saved when only the image failed, so refresh the list anyway.
        this.loadPagedData();
        // 400 → errors under the fields (also "answers[1].text"); 404 / 409 → message above the form
        this.formError = applyServerErrors(this.form, err);
      }
    });
  }

  onDelete(question: ListQuestionsQueryDto): void {
    this.confirmPrompt
      .confirm({
        titleKey: 'QUESTIONS.DELETE_TITLE',
        messageKey: 'QUESTIONS.DELETE_MESSAGE',
        params: { number: question.orderNumber },
        confirmKey: 'COMMON.DELETE',
        danger: true
      })
      .pipe(
        filter((confirmed) => confirmed),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(this.testId, question.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('QUESTIONS.DELETED'));
          this.changed.emit();
          if (this.editingId === question.id) {
            this.editingId = null;
            this.editingCategoryId = null;
            this.editingImageUrl = null;
            this.resetImage();
            this.resetAnswers();
            this.form.reset({ questionCategoryId: null, text: '', answers: this.answers.getRawValue() });
          }
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

  private resetImage(): void {
    this.imageFile = null;
    this.removeImage = false;
  }
}
