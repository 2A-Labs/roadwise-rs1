import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, FormGroupDirective, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { ListCurrenciesQueryDto } from '../../../api-services/currencies/currencies-api.model';
import { CurrenciesApiService } from '../../../api-services/currencies/currencies-api.service';
import { ListLicenseCategoriesQueryDto } from '../../../api-services/license-categories/license-categories-api.model';
import { LicenseCategoriesApiService } from '../../../api-services/license-categories/license-categories-api.service';
import {
  CreateTrainingPackageCommand,
  ListTrainingPackagesQueryDto,
  ListTrainingPackagesRequest,
  TrainingPackagesApiService
} from '../../../api-services/training-packages/training-packages-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../core/services/toaster.service';

/**
 * Paketi obuke za instruktora (/client/instructor/packages):
 * lista sa straničenjem i forma za novi paket iznad liste.
 */
@Component({
  selector: 'app-training-packages',
  standalone: false,
  templateUrl: './training-packages.component.html',
  styleUrl: '../candidates-list/candidates-list.component.scss',
})
export class TrainingPackagesComponent
  extends BaseListPagedComponent<ListTrainingPackagesQueryDto, ListTrainingPackagesRequest>
  implements OnInit
{
  private api = inject(TrainingPackagesApiService);
  private licenseCategoriesApi = inject(LicenseCategoriesApiService);
  private currenciesApi = inject(CurrenciesApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['name', 'category', 'price', 'lessons'];

  /** podaci za padajuće liste u formi */
  categories: ListLicenseCategoriesQueryDto[] = [];
  currencies: ListCurrenciesQueryDto[] = [];

  isSaving = false;
  formError: string | null = null;

  readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    licenseCategoryId: new FormControl<number | null>(null, { validators: [Validators.required] }),
    price: new FormControl<number | null>(null, { validators: [Validators.required, Validators.min(0.01)] }),
    currencyCode: new FormControl('BAM', { nonNullable: true, validators: [Validators.required] }),
    drivingLessons: new FormControl<number | null>(null, { validators: [Validators.required, Validators.min(1), Validators.max(200)] }),
    theoryLessons: new FormControl<number | null>(0, { validators: [Validators.required, Validators.min(0), Validators.max(200)] })
  });

  constructor() {
    super();
    this.request = new ListTrainingPackagesRequest();
  }

  ngOnInit(): void {
    this.initList();

    // samo aktivne kategorije se mogu izabrati za novi paket
    this.licenseCategoriesApi
      .list({ isEnabled: true, paging: allItemsPaging })
      .subscribe((response) => (this.categories = response.items));

    this.currenciesApi.list().subscribe((currencies) => (this.currencies = currencies));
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

  onSubmit(formDirective: FormGroupDirective): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.isSaving) {
      return;
    }

    const value = this.form.getRawValue();
    const payload: CreateTrainingPackageCommand = {
      name: value.name.trim(),
      licenseCategoryId: value.licenseCategoryId!,
      price: value.price!,
      currencyCode: value.currencyCode,
      drivingLessons: value.drivingLessons!,
      theoryLessons: value.theoryLessons!,
      isEnabled: true
    };

    this.isSaving = true;
    this.formError = null;
    this.api.create(payload).subscribe({
      next: () => {
        this.isSaving = false;
        this.toaster.success(this.translate.instant('TRAINING_PACKAGES.CREATED'));
        // resetForm briše i "touched", pa se greške ne prikazuju na praznoj formi
        formDirective.resetForm({ name: '', licenseCategoryId: null, price: null, currencyCode: 'BAM', drivingLessons: null, theoryLessons: 0 });
        this.loadPagedData();
      },
      error: (err) => {
        this.isSaving = false;
        this.formError = applyServerErrors(this.form, err);
      }
    });
  }
}
