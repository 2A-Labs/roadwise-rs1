import { Component, DestroyRef, ElementRef, HostListener, inject, OnInit } from '@angular/core';
import { HttpEvent, HttpEventType } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, Observable, switchMap, tap } from 'rxjs';
import { ListQuestionCategoriesQueryDto } from '../../../../api-services/question-categories/question-categories-api.model';
import { QuestionCategoriesApiService } from '../../../../api-services/question-categories/question-categories-api.service';
import {
  ListVideoLessonsQueryDto,
  ListVideoLessonsRequest,
  SaveVideoLessonCommand,
  VIDEO_LESSON_CONSTRAINTS
} from '../../../../api-services/video-lessons/video-lessons-api.model';
import { VideoLessonsApiService } from '../../../../api-services/video-lessons/video-lessons-api.service';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../../core/services/toaster.service';
import { ConfirmPromptService } from '../../../shared/services/confirm-prompt.service';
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
 * and a form that uploads a new lesson or edits an existing one (#49).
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
  private confirmPrompt = inject(ConfirmPromptService);
  private host = inject<ElementRef<HTMLElement>>(ElementRef);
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
  /** null = the form adds a new lesson, otherwise it edits this one */
  editing: ListVideoLessonsQueryDto | null = null;
  isSaving = false;
  formError: string | null = null;

  /** chosen video; set only after its duration was read */
  file: File | null = null;
  durationSeconds = 0;
  /** translation key of the file error */
  fileErrorKey: string | null = null;
  isReadingFile = false;
  /** number of the last chosen file; a slower, older one is ignored */
  private pickId = 0;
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

  /** Disabled categories cannot be chosen, except the one the edited lesson already has (the backend allows the same). */
  get formCategories(): ListQuestionCategoriesQueryDto[] {
    return this.categories.filter((c) => c.isEnabled || c.id === this.editing?.questionCategoryId);
  }

  /** "8:05" */
  formatTime(seconds: number): string {
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
  }

  toggleVideo(lesson: ListVideoLessonsQueryDto): void {
    this.openLessonId = this.openLessonId === lesson.id ? null : lesson.id;
  }

  /**
   * Closes the open player and stops its download. Windows cannot delete a file that is still being sent,
   * so this is done before a video is deleted or replaced.
   */
  private closeVideo(): void {
    const video = this.host.nativeElement.querySelector('video');
    if (video) {
      video.pause();
      video.removeAttribute('src');
      video.load();
    }
    this.openLessonId = null;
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
    this.clearFile();
    const id = this.pickId;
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
      if (id !== this.pickId) {
        return; // the form was closed or opened for another lesson in the meantime
      }
      if (duration > this.constraints.durationSecondsMax) {
        this.fileErrorKey = 'VIDEO_LESSONS.TOO_LONG';
        return;
      }
      this.durationSeconds = duration;
      this.file = file;
    } catch {
      if (id === this.pickId) {
        this.fileErrorKey = 'VIDEO_LESSONS.UNREADABLE';
      }
    } finally {
      if (id === this.pickId) {
        this.isReadingFile = false;
      }
    }
  }

  /** Opens or collapses the form. Collapsing keeps what was typed; only Cancel and a saved lesson clear it. */
  toggleForm(): void {
    if (this.isSaving) {
      return; // the upload progress must stay visible
    }
    if (this.editing) {
      this.closeForm(); // "New lesson" while editing: start with an empty form
    }
    this.isFormOpen = !this.isFormOpen;
    if (this.isFormOpen) {
      this.form.markAsUntouched(); // no red fields before the user tries to save again
    }
  }

  /** A click on the title of the form: collapses it; an edit is cancelled, like with the Cancel button. */
  onFormTitleClick(): void {
    if (this.editing && !this.isSaving) {
      this.closeForm();
    } else {
      this.toggleForm();
    }
  }

  /** Opens the form with the data of the lesson. */
  onEdit(lesson: ListVideoLessonsQueryDto): void {
    this.editing = lesson;
    this.formError = null;
    this.clearFile();
    this.form.reset({
      title: lesson.title,
      description: lesson.description ?? '',
      questionCategoryId: lesson.questionCategoryId
    });
    this.isFormOpen = true;
    this.host.nativeElement.scrollIntoView({ behavior: 'smooth' }); // the form is above the list
  }

  /** Cancel, and after a lesson is saved: collapses the form and clears it. */
  closeForm(): void {
    this.isFormOpen = false;
    this.editing = null;
    this.form.reset(EMPTY_FORM);
    this.formError = null;
    this.clearFile();
  }

  /** Also cancels a file that is still being read, so it cannot end up in the form of another lesson. */
  clearFile(): void {
    this.pickId++;
    this.isReadingFile = false;
    this.file = null;
    this.fileErrorKey = null;
  }

  onDelete(lesson: ListVideoLessonsQueryDto): void {
    this.confirmPrompt
      .confirm({
        titleKey: 'VIDEO_LESSONS.DELETE_TITLE',
        messageKey: 'VIDEO_LESSONS.DELETE_MESSAGE',
        params: { title: lesson.title },
        confirmKey: 'COMMON.DELETE',
        danger: true
      })
      .pipe(
        filter((confirmed) => confirmed),
        tap(() => {
          this.startLoading();
          this.closeVideo();
        }),
        switchMap(() => this.api.delete(lesson.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('VIDEO_LESSONS.DELETED'));
          if (this.editing?.id === lesson.id) {
            this.closeForm();
          }
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

  save(): void {
    if (this.isSaving || this.isReadingFile) {
      return;
    }
    // only a new lesson needs a file; an edited one keeps its video
    if (!this.file && !this.fileErrorKey && !this.editing) {
      this.fileErrorKey = 'VIDEO_LESSONS.FILE_REQUIRED';
    }
    if (this.form.invalid || this.fileErrorKey) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.isSaving = true;
    this.uploadPercent = 0;
    this.formError = null;

    const payload: SaveVideoLessonCommand = {
      title: value.title.trim(),
      description: value.description.trim() || null,
      questionCategoryId: value.questionCategoryId!,
      durationSeconds: this.file ? this.durationSeconds : 0,
      file: this.file
    };
    const isEdit = this.editing !== null;
    if (isEdit && this.file) {
      this.closeVideo(); // the old file will be deleted
    }
    const request$: Observable<HttpEvent<unknown>> = this.editing
      ? this.api.update(this.editing.id, payload)
      : this.api.create(payload);

    request$
      // leaving the page cancels the upload
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (event) => {
          if (event.type === HttpEventType.UploadProgress && event.total) {
            this.uploadPercent = Math.round((event.loaded / event.total) * 100);
          } else if (event.type === HttpEventType.Response) {
            this.isSaving = false;
            this.closeForm();
            this.toaster.success(this.translate.instant(isEdit ? 'VIDEO_LESSONS.UPDATED' : 'VIDEO_LESSONS.CREATED'));
            if (isEdit) {
              this.loadPagedData(); // stay on the same page
            } else {
              this.reloadFromFirstPage(); // the new lesson is the first one
            }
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
