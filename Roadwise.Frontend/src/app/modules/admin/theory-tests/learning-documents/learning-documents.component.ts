import { Component, DestroyRef, ElementRef, inject, Input, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import {
  LEARNING_DOCUMENT_CONSTRAINTS,
  ListLearningDocumentsQueryDto,
  ListLearningDocumentsRequest
} from '../../../../api-services/learning-documents/learning-documents-api.model';
import { LearningDocumentsApiService } from '../../../../api-services/learning-documents/learning-documents-api.service';
import { ListQuestionCategoriesQueryDto } from '../../../../api-services/question-categories/question-categories-api.model';
import { QuestionCategoriesApiService } from '../../../../api-services/question-categories/question-categories-api.service';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../../core/services/toaster.service';

/** The backend also checks the real type from the file's first bytes. */
const PDF_TYPE = 'application/pdf';
const EMPTY_FORM = { title: '', description: '', questionCategoryId: null };

/** Validators.required lets "   " through; the backend rejects it, so we reject it here too. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return control.value && !control.value.trim() ? { required: true } : null;
}

/**
 * Documents of the owner, on the materials page under the video lessons (#50):
 * list with search and category filter, and a form that uploads a new PDF. Editing and deleting come in #51.
 */
@Component({
  selector: 'app-learning-documents',
  standalone: false,
  templateUrl: './learning-documents.component.html',
  // the two cards look the same, so they share their styles
  styleUrls: ['../../../../../styles/portal.scss', '../video-lessons/video-lessons.component.scss'],
})
export class LearningDocumentsComponent
  extends BaseListPagedComponent<ListLearningDocumentsQueryDto, ListLearningDocumentsRequest>
  implements OnInit
{
  private api = inject(LearningDocumentsApiService);
  private categoriesApi = inject(QuestionCategoriesApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private host = inject<ElementRef<HTMLElement>>(ElementRef);
  private destroyRef = inject(DestroyRef);

  /** a PDF is being dragged over the page */
  @Input() isDragOver = false;

  readonly constraints = LEARNING_DOCUMENT_CONSTRAINTS;
  readonly accept = PDF_TYPE;
  readonly maxMegabytes = LEARNING_DOCUMENT_CONSTRAINTS.fileMaxBytes / (1024 * 1024);

  categories: ListQuestionCategoriesQueryDto[] = [];

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly categoryFilter = new FormControl<number | null>(null);

  readonly form = new FormGroup({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, notBlank, Validators.maxLength(LEARNING_DOCUMENT_CONSTRAINTS.titleMaxLength)]
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(LEARNING_DOCUMENT_CONSTRAINTS.descriptionMaxLength)]
    }),
    questionCategoryId: new FormControl<number | null>(null, { validators: [Validators.required] })
  });

  isFormOpen = false;
  isSaving = false;
  formError: string | null = null;
  file: File | null = null;
  /** translation key of the file error */
  fileErrorKey: string | null = null;

  constructor() {
    super();
    this.request = new ListLearningDocumentsRequest();
  }

  ngOnInit(): void {
    this.initList();

    this.categoriesApi
      .list({ paging: allItemsPaging })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((response) => (this.categories = response.items));

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((search) => {
        this.request.search = search.trim() || null;
        this.reloadFromFirstPage();
      });

    this.categoryFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((categoryId) => {
      this.request.questionCategoryId = categoryId;
      this.reloadFromFirstPage();
    });
  }

  /** A disabled category cannot be used for new documents, but old ones can still be filtered by it. */
  get enabledCategories(): ListQuestionCategoriesQueryDto[] {
    return this.categories.filter((c) => c.isEnabled);
  }

  /** "850 KB" or "1.2 MB" */
  formatSize(bytes: number): string {
    const megabytes = bytes / (1024 * 1024);
    return megabytes >= 1 ? `${megabytes.toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;
  }

  /** Opens or collapses the form. Collapsing keeps what was typed; only Cancel and a saved document clear it. */
  toggleForm(): void {
    if (this.isSaving) {
      return;
    }
    this.isFormOpen = !this.isFormOpen;
    if (this.isFormOpen) {
      this.form.markAsUntouched(); // no red fields before the user tries to save again
    }
  }

  /** Cancel, and after a document is saved: collapses the form and clears it. */
  closeForm(): void {
    this.isFormOpen = false;
    this.form.reset(EMPTY_FORM);
    this.formError = null;
    this.clearFile();
  }

  clearFile(): void {
    this.file = null;
    this.fileErrorKey = null;
  }

  onFileChosen(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = ''; // so choosing the same file again still fires "change"
    if (file) {
      this.pickFile(file);
    }
  }

  /** Called by the materials page when a PDF is dropped anywhere on it. */
  dropFile(file: File): void {
    if (this.isSaving) {
      return;
    }
    if (!this.isFormOpen) {
      this.toggleForm();
    }
    this.pickFile(file);
    // This card is the last on the page, so scroll only after the form has opened (0.25 s):
    // before that the page is too short to bring the card to the top.
    setTimeout(() => this.host.nativeElement.scrollIntoView({ behavior: 'smooth' }), 300);
  }

  save(): void {
    if (this.isSaving) {
      return;
    }
    if (!this.file && !this.fileErrorKey) {
      this.fileErrorKey = 'LEARNING_DOCUMENTS.FILE_REQUIRED';
    }
    if (this.form.invalid || !this.file) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.isSaving = true;
    this.formError = null;

    this.api
      .create({
        title: value.title.trim(),
        description: value.description.trim() || null,
        questionCategoryId: value.questionCategoryId!,
        file: this.file
      })
      // leaving the page cancels the upload
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.isSaving = false;
          this.closeForm();
          this.toaster.success(this.translate.instant('LEARNING_DOCUMENTS.CREATED'));
          this.reloadFromFirstPage(); // the new document is the first one
        },
        error: (err) => {
          this.isSaving = false;
          // 400 → errors under the fields; 404 / 409 → message above the form
          this.formError = applyServerErrors(this.form, err);
        }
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

  /** Same checks as the backend (type and size), so the user sees the error before anything is sent. */
  private pickFile(file: File): void {
    this.clearFile();
    if (file.type !== PDF_TYPE) {
      this.fileErrorKey = 'LEARNING_DOCUMENTS.WRONG_TYPE';
    } else if (file.size > this.constraints.fileMaxBytes) {
      this.fileErrorKey = 'LEARNING_DOCUMENTS.TOO_LARGE';
    } else {
      this.file = file;
    }
  }

  private reloadFromFirstPage(): void {
    this.request.paging.page = 1;
    this.loadPagedData();
  }
}
