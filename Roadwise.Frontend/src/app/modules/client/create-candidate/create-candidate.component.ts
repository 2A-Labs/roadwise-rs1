import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { CandidatesApiService, CreateCandidateCommand } from '../../../api-services/candidates/candidates-api.service';
import { BaseComponent } from '../../../core/components/base-classes/base-component';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { AppValidators, PASSWORD_MIN_LENGTH } from '../../../core/forms/validators';
import { ToasterService } from '../../../core/services/toaster.service';
import { USER_CONSTRAINTS } from '../../account/user-constraints';

/**
 * Instruktor dodaje kandidata (/client/instructor/candidates/new).
 * Kandidat dobija nalog za prijavu sa ovim emailom i lozinkom.
 * Ista polja i pravila kao registracija (vidi RegisterComponent).
 */
@Component({
  selector: 'app-create-candidate',
  standalone: false,
  templateUrl: './create-candidate.component.html',
  styleUrl: '../client-home/client-home.component.scss',
})
export class CreateCandidateComponent extends BaseComponent {
  private api = inject(CandidatesApiService);
  private router = inject(Router);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);

  private readonly limits = USER_CONSTRAINTS;
  protected readonly passwordMinLength = PASSWORD_MIN_LENGTH;

  readonly form = new FormGroup({
    firstname: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(this.limits.firstnameMaxLength)]
    }),
    lastname: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(this.limits.lastnameMaxLength)]
    }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(this.limits.emailMaxLength)]
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, AppValidators.password]
    }),
    address: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(this.limits.addressMaxLength)]
    }),
    city: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(this.limits.cityMaxLength)]
    })
  });

  onSubmit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.isLoading) {
      return;
    }

    const value = this.form.getRawValue();
    const payload: CreateCandidateCommand = {
      firstname: value.firstname.trim(),
      lastname: value.lastname.trim(),
      email: value.email.trim(),
      password: value.password,
      // prazno polje → null (adresa i grad nisu obavezni)
      address: value.address.trim() || null,
      city: value.city.trim() || null
    };

    this.startLoading();
    this.api.create(payload).subscribe({
      next: () => {
        this.stopLoading();
        this.toaster.success(this.translate.instant('CANDIDATES.CREATED'));
        this.router.navigate(['/client/instructor/candidates']);
      },
      // npr. zauzet email (409) → poruka u banneru iznad forme
      error: (err) => this.stopLoading(applyServerErrors(this.form, err))
    });
  }
}
