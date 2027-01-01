import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, FormGroupDirective, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import {
  CandidatesApiService,
  GetCandidateByIdQueryDto,
  ListCandidateEnrollmentsQueryDto
} from '../../../api-services/candidates/candidates-api.service';
import { PaymentsApiService } from '../../../api-services/payments/payments-api.service';
import {
  ListTrainingPackagesQueryDto,
  TrainingPackagesApiService
} from '../../../api-services/training-packages/training-packages-api.service';
import { BaseComponent } from '../../../core/components/base-classes/base-component';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../core/services/toaster.service';

/**
 * Detalji jednog kandidata (/client/instructor/candidates/:id),
 * upis kandidata u paket obuke i evidentiranje uplata.
 */
@Component({
  selector: 'app-candidate-details',
  standalone: false,
  templateUrl: './candidate-details.component.html',
  styleUrls: ['../../../../styles/portal.scss', './candidate-details.component.scss'],
})
export class CandidateDetailsComponent extends BaseComponent implements OnInit {
  private api = inject(CandidatesApiService);
  private paymentsApi = inject(PaymentsApiService);
  private packagesApi = inject(TrainingPackagesApiService);
  private route = inject(ActivatedRoute);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);

  candidateId = 0;
  candidate: GetCandidateByIdQueryDto | null = null;
  enrollments: ListCandidateEnrollmentsQueryDto[] = [];

  /** aktivni paketi za padajuću listu */
  packages: ListTrainingPackagesQueryDto[] = [];
  readonly packageControl = new FormControl<number | null>(null, { validators: [Validators.required] });
  enrollError: string | null = null;
  isEnrolling = false;

  readonly paymentForm = new FormGroup({
    enrollmentId: new FormControl<number | null>(null, { validators: [Validators.required] }),
    amount: new FormControl<number | null>(null, { validators: [Validators.required, Validators.min(0.01)] })
  });
  paymentError: string | null = null;
  isSavingPayment = false;

  protected readonly maneuvers = ['GEARS', 'CITY', 'ROUNDABOUTS', 'PARALLEL', 'REVERSE', 'HILL', 'HIGHWAY'].map(
    (key) => `INSTRUCTOR.PROFILE.MANEUVER_${key}`
  );
  protected readonly areas = ['SIGNS', 'RIGHT_OF_WAY', 'RULES', 'SAFETY', 'FIRST_AID'].map(
    (key) => `INSTRUCTOR.PROFILE.AREA_${key}`
  );

  ngOnInit(): void {
    this.candidateId = Number(this.route.snapshot.paramMap.get('id'));

    this.startLoading();
    this.api.getById(this.candidateId).subscribe({
      next: (candidate) => {
        this.candidate = candidate;
        this.stopLoading();
        this.loadEnrollments();
      },
      // npr. 404 ako kandidat ne postoji
      error: (err) => this.stopLoading(getErrorMessage(err))
    });

    this.packagesApi
      .list({ paging: allItemsPaging })
      .subscribe((response) => (this.packages = response.items.filter((p) => p.isEnabled)));
  }

  private loadEnrollments(): void {
    this.api.listEnrollments(this.candidateId).subscribe((list) => (this.enrollments = list));
  }

  onEnroll(): void {
    if (this.packageControl.invalid || this.isEnrolling) {
      this.packageControl.markAsTouched();
      return;
    }

    this.isEnrolling = true;
    this.enrollError = null;
    this.api.enroll(this.candidateId, this.packageControl.value!).subscribe({
      next: () => {
        this.isEnrolling = false;
        this.toaster.success(this.translate.instant('ENROLLMENTS.CREATED'));
        this.packageControl.reset();
        this.loadEnrollments();
      },
      // npr. 409 "Kandidat je već upisan u ovaj paket."
      error: (err) => {
        this.isEnrolling = false;
        this.enrollError = getErrorMessage(err);
      }
    });
  }

  onAddPayment(formDirective: FormGroupDirective): void {
    this.paymentForm.markAllAsTouched();
    if (this.paymentForm.invalid || this.isSavingPayment) {
      return;
    }

    const value = this.paymentForm.getRawValue();

    this.isSavingPayment = true;
    this.paymentError = null;
    this.paymentsApi.create({ enrollmentId: value.enrollmentId!, amount: value.amount! }).subscribe({
      next: () => {
        this.isSavingPayment = false;
        this.toaster.success(this.translate.instant('PAYMENTS.CREATED'));
        // resetForm briše i "touched", pa se greške ne prikazuju na praznoj formi
        formDirective.resetForm();
        this.loadEnrollments();
      },
      // npr. 409 "Iznos je veći od preostalog duga (200.00 KM)."
      error: (err) => {
        this.isSavingPayment = false;
        this.paymentError = applyServerErrors(this.paymentForm, err);
      }
    });
  }
}
