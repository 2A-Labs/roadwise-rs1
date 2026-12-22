import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, FormGroupDirective, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import {
  DrivingSlotsApiService,
  ListMyDrivingSlotsQueryDto
} from '../../../api-services/driving-slots/driving-slots-api.service';
import { BaseComponent } from '../../../core/components/base-classes/base-component';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';

/**
 * Planer instruktora (/client/instructor/planner):
 * instruktor izabere dan, vidi svoje termine za taj dan i objavi novi.
 */
@Component({
  selector: 'app-driving-slots',
  standalone: false,
  templateUrl: './driving-slots.component.html',
  styleUrls: ['../../../../styles/portal.scss', './driving-slots.component.scss'],
})
export class DrivingSlotsComponent extends BaseComponent implements OnInit {
  private api = inject(DrivingSlotsApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);

  /** izabrani dan: za njega se prikazuju termini i objavljuje novi */
  readonly dateControl = new FormControl<Date | null>(new Date(), { validators: [Validators.required] });
  slots: ListMyDrivingSlotsQueryDto[] = [];

  /** vrijeme u obliku "HH:mm" */
  readonly form = new FormGroup({
    startTime: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    endTime: new FormControl('', { nonNullable: true, validators: [Validators.required] })
  });
  formError: string | null = null;
  isSaving = false;

  ngOnInit(): void {
    this.loadSlots();
  }

  loadSlots(): void {
    const date = this.dateControl.value;
    this.slots = [];
    this.formError = null; // greška se odnosila na prethodni dan
    if (!date) {
      return; // prazan ili neispravan datum
    }

    // od ponoći izabranog dana do ponoći sljedećeg dana
    const from = new Date(date.getFullYear(), date.getMonth(), date.getDate());
    const to = new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1);

    this.startLoading();
    this.api.listMine(from, to).subscribe({
      next: (slots) => {
        this.slots = slots;
        this.stopLoading();
      },
      error: (err) => this.stopLoading(getErrorMessage(err))
    });
  }

  onSubmit(formDirective: FormGroupDirective): void {
    this.form.markAllAsTouched();
    this.dateControl.markAsTouched();
    if (this.form.invalid || this.dateControl.invalid || this.isSaving) {
      return;
    }

    const date = this.dateControl.value!;
    const value = this.form.getRawValue();

    this.isSaving = true;
    this.formError = null;
    this.api
      .create({ startsAtUtc: withTime(date, value.startTime), endsAtUtc: withTime(date, value.endTime) })
      .subscribe({
        next: () => {
          this.isSaving = false;
          this.toaster.success(this.translate.instant('DRIVING_SLOTS.CREATED'));
          // resetForm briše i "touched", pa se greške ne prikazuju na praznoj formi
          formDirective.resetForm();
          this.loadSlots();
        },
        // npr. 409 "Termin mora biti u budućnosti."
        error: (err) => {
          this.isSaving = false;
          this.formError = applyServerErrors(this.form, err);
        }
      });
  }
}

/** Datum i vrijeme "HH:mm" → jedan Date (lokalno vrijeme). */
function withTime(date: Date, time: string): Date {
  const [hours, minutes] = time.split(':').map(Number);
  return new Date(date.getFullYear(), date.getMonth(), date.getDate(), hours, minutes);
}
