import { Component, DestroyRef, HostListener, inject, OnInit } from '@angular/core';
import { HttpEventType } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ListQuestionCategoriesQueryDto } from '../../../../api-services/question-categories/question-categories-api.model';
import { QuestionCategoriesApiService } from '../../../../api-services/question-categories/question-categories-api.service';
import {
  ListVideoLessonsQueryDto,
  ListVideoLessonsRequest,
  VIDEO_LESSON_CONSTRAINTS
} from '../../../../api-services/video-lessons/video-lessons-api.model';
import { VideoLessonsApiService } from '../../../../api-services/video-lessons/video-lessons-api.service';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../../core/services/toaster.service';
import { readVideoDuration } from './read-video-duration';

/** Video types the backend accepts (it checks the real type from the file's first bytes). */
const ACCEPTED_TYPES = ['video/mp4', 'video/webm'];
const EMPTY_FORM = { title: '', description: '', questionCategoryId: null };

/** Validators.required lets "   " through; the backend rejects it, so we reject it here too. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return control.value && !control.value.trim() ? { required: true } : null;
}

/**
 * Video lessons of the owner (/admin/materials, #48): list with search and category filter,
 * and a form that uploads a new lesson. Editing and deleting come in #49.
 */
@Component({
  selector: 'app-video-lessons',
  standalone: false,
  templateUrl: './video-lessons.component.html',
  styleUrls: [
    '../../../../../styles/portal.scss',
    '../learning-content/learning-content.component.scss',
    './video-lessons.component.scss'
  ],
})
export class VideoLessonsComponent
  extends BaseListPagedComponent<ListVideoLessonsQueryDto, ListVideoLessonsRequest>
  implements OnInit
{
  private api = inject(VideoLessonsApiService);
  private categoriesApi = inject(QuestionCategoriesApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly constraints = VIDEO_LESSON_CONSTRAINTS;
  readonly accept = ACCEPTED_TYPES.join(',');
  readonly maxMegabytes = VIDEO_LESSON_CONSTRAINTS.videoMaxBytes / (1024 * 1024);

  categories: ListQuestionCategoriesQueryDto[] = [];

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly categoryFilter = new FormControl<number | null>(null);

  readonly form = new FormGroup({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, notBlank, Validators.maxLength(VIDEO_LESSON_CONSTRAINTS.titleMaxLength)]
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(VIDEO_LESSON_CONSTRAINTS.descriptionMaxLength)]
    }),
    questionCategoryId: new FormControl<number | null>(null, { validators: [Validators.required] })
  });

  isFormOpen = false;
  isSaving = false;
  formError: string | null = null;

  /** chosen video; set only after its duration was read */
  file: File | null = null;
  durationSeconds = 0;
  /** translation key of the file error */
  fileErrorKey: string | null = null;
  isReadingFile = false;
  /** a file is being dragged over the page */
  isDragOver = false;
  /** 0–100 while the file is being sent */
  uploadPercent = 0;

  /** the lesson whose video is open under its row */
  openLessonId: number | null = null;

  constructor() {
    super();
    this.request = new ListVideoLessonsRequest();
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

  /** A disabled category cannot be used for new lessons, but old lessons can still be filtered by it. */
  get enabledCategories(): ListQuestionCategoriesQueryDto[] {
    return this.categories.filter((c) => c.isEnabled);
  }

  /** "8:05" */
  formatTime(seconds: number): string {
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
  }

  toggleVideo(lesson: ListVideoLessonsQueryDto): void {
    this.openLessonId = this.openLessonId === lesson.id ? null : lesson.id;
  }

  onFileChosen(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = ''; // so choosing the same file again still fires "change"
    if (file) {
      this.pickFile(file);
    }
  }

  /**
   * A video can be dropped anywhere on the page, not only on the form.
   * preventDefault is needed for every dragged file: without it the browser would leave the page and open the file.
   */
  @HostListener('document:dragover', ['$event'])
  onDragOver(event: DragEvent): void {
    if (event.dataTransfer?.types.includes('Files')) {
      event.preventDefault();
      this.isDragOver = !this.isSaving;
    }
  }

  /** dragleave also fires between elements of the page; without relatedTarget the file has left the window. */
  @HostListener('document:dragleave', ['$event'])
  onDragLeave(event: DragEvent): void {
    if (!event.relatedTarget) {
      this.isDragOver = false;
    }
  }

  @HostListener('document:drop', ['$event'])
  onDrop(event: DragEvent): void {
    const file = event.dataTransfer?.files[0];
    if (!file) {
      return; // e.g. dragged text
    }
    event.preventDefault();
    this.isDragOver = false;
    if (this.isSaving || this.isReadingFile) {
      return;
    }
    if (!this.isFormOpen) {
      this.toggleForm();
    }
    this.pickFile(file);
  }

  /** Checks the file like the backend does and reads its duration, before anything is sent. */
  private async pickFile(file: File): Promise<void> {
    this.file = null;
    this.fileErrorKey = null;
    if (!ACCEPTED_TYPES.includes(file.type)) {
      this.fileErrorKey = 'VIDEO_LESSONS.WRONG_TYPE';
      return;
    }
    if (file.size > this.constraints.videoMaxBytes) {
      this.fileErrorKey = 'VIDEO_LESSONS.TOO_LARGE';
      return;
    }

    this.isReadingFile = true;
    try {
      const duration = await readVideoDuration(file);
      if (duration > this.constraints.durationSecondsMax) {
        this.fileErrorKey = 'VIDEO_LESSONS.TOO_LONG';
        return;
      }
      this.durationSeconds = duration;
      this.file = file;
    } catch {
      this.fileErrorKey = 'VIDEO_LESSONS.UNREADABLE';
    } finally {
      this.isReadingFile = false;
    }
  }

  /** Opens or collapses the form. Collapsing keeps what was typed; only Cancel and a saved lesson clear it. */
  toggleForm(): void {
    if (this.isSaving) {
      return; // the upload progress must stay visible
    }
    this.isFormOpen = !this.isFormOpen;
    if (this.isFormOpen) {
      this.form.markAsUntouched(); // no red fields before the user tries to save again
    }
  }

  /** Cancel, and after a lesson is saved: collapses the form and clears it. */
  closeForm(): void {
    this.isFormOpen = false;
    this.form.reset(EMPTY_FORM);
    this.formError = null;
    this.file = null;
    this.fileErrorKey = null;
  }

  save(): void {
    if (this.isSaving || this.isReadingFile) {
      return;
    }
    if (!this.file && !this.fileErrorKey) {
      this.fileErrorKey = 'VIDEO_LESSONS.FILE_REQUIRED';
    }
    if (this.form.invalid || !this.file) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.isSaving = true;
    this.uploadPercent = 0;
    this.formError = null;

    this.api
      .create({
        title: value.title.trim(),
        description: value.description.trim() || null,
        questionCategoryId: value.questionCategoryId!,
        durationSeconds: this.durationSeconds,
        file: this.file
      })
      // leaving the page cancels the upload
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (event) => {
          if (event.type === HttpEventType.UploadProgress && event.total) {
            this.uploadPercent = Math.round((event.loaded / event.total) * 100);
          } else if (event.type === HttpEventType.Response) {
            this.isSaving = false;
            this.closeForm();
            this.toaster.success(this.translate.instant('VIDEO_LESSONS.CREATED'));
            this.reloadFromFirstPage(); // the new lesson is the first one
          }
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

  private reloadFromFirstPage(): void {
    this.openLessonId = null;
    this.request.paging.page = 1;
    this.loadPagedData();
  }
}
