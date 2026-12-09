import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, FormGroupDirective, ValidationErrors, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, Observable, switchMap, tap } from 'rxjs';
import { LicenseCategoriesApiService } from '../../../../api-services/license-categories/license-categories-api.service';
import {
  ListLicenseCategoriesQueryDto,
  ListLicenseCategoriesRequest,
  LICENSE_CATEGORY_CONSTRAINTS,
  SaveLicenseCategoryCommand
} from '../../../../api-services/license-categories/license-categories-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';
import { DialogHelperService } from '../../../shared/services/dialog-helper.service';
import { DialogButton } from '../../../shared/models/dialog-config.model';

interface LicenseCategoryForm {
  name: FormControl<string>;
  description: FormControl<string>;
  minimumAge: FormControl<number | null>;
  isEnabled: FormControl<boolean>;
}

/** Validators.required lets "   " through; the backend rejects it, so we reject it here too. */
function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;
}

/**
 * License categories (/admin/license-categories): list with search and filter,
 * one form for adding and editing, delete with confirmation.
 */
@Component({
  selector: 'app-license-categories',
  standalone: false,
  templateUrl: './license-categories.component.html',
  styleUrl: './license-categories.component.scss'
})
export class LicenseCategoriesComponent
  extends BaseListPagedComponent<ListLicenseCategoriesQueryDto, ListLicenseCategoriesRequest>
  implements OnInit
{
  private api = inject(LicenseCategoriesApiService);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly constraints = LICENSE_CATEGORY_CONSTRAINTS;
  readonly displayedColumns = ['name', 'description', 'minimumAge', 'isEnabled', 'actions'];

  readonly searchControl = new FormControl<string>('', { nonNullable: true });
  readonly enabledFilter = new FormControl<boolean | null>(null);

  readonly form = new FormGroup<LicenseCategoryForm>({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, notBlank, Validators.maxLength(LICENSE_CATEGORY_CONSTRAINTS.nameMaxLength)]
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(LICENSE_CATEGORY_CONSTRAINTS.descriptionMaxLength)]
    }),
    minimumAge: new FormControl<number | null>(null, {
      validators: [
        Validators.required,
        Validators.min(LICENSE_CATEGORY_CONSTRAINTS.minimumAgeMin),
        Validators.max(LICENSE_CATEGORY_CONSTRAINTS.minimumAgeMax)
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
    this.request = new ListLicenseCategoriesRequest();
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
  onEdit(category: ListLicenseCategoriesQueryDto): void {
    this.editingId = category.id;
    this.formError = null;
    this.form.reset({
      name: category.name,
      description: category.description ?? '',
      minimumAge: category.minimumAge,
      isEnabled: category.isEnabled
    });
  }

  cancelEdit(formDirective: FormGroupDirective): void {
    this.editingId = null;
    this.formError = null;
    formDirective.resetForm({ name: '', description: '', minimumAge: null, isEnabled: true });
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
    const command: SaveLicenseCategoryCommand = {
      name: value.name.trim(),
      description: value.description.trim() || null,
      minimumAge: value.minimumAge!,
      isEnabled: value.isEnabled
    };

    const isEdit = this.editingId !== null;
    const request$: Observable<unknown> = isEdit ? this.api.update(this.editingId!, command) : this.api.create(command);

    this.isSaving = true;
    this.formError = null;

    request$.subscribe({
      next: () => {
        this.isSaving = false;
        this.toaster.success(this.translate.instant(isEdit ? 'LICENSE_CATEGORIES.UPDATED' : 'LICENSE_CATEGORIES.CREATED'));
        this.editingId = null;
        formDirective.resetForm({ name: '', description: '', minimumAge: null, isEnabled: true });
        this.loadPagedData();
      },
      error: (err) => {
        this.isSaving = false;
        // 400 → errors under the fields; 404 / 409 → message above the form
        this.formError = applyServerErrors(this.form, err);
      }
    });
  }

  onDelete(category: ListLicenseCategoriesQueryDto): void {
    this.dialogHelper
      .confirm('LICENSE_CATEGORIES.DELETE_TITLE', 'LICENSE_CATEGORIES.DELETE_MESSAGE', { name: category.name })
      .pipe(
        filter((result) => result?.button === DialogButton.YES),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(category.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('LICENSE_CATEGORIES.DELETED'));
          if (this.editingId === category.id) {
            this.editingId = null;
            this.form.reset({ name: '', description: '', minimumAge: null, isEnabled: true });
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
