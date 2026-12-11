import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { BaseComponent } from '../../../core/components/base-classes/base-component';
import { AppValidators } from '../../../core/forms/validators';
import { USER_CONSTRAINTS } from '../../account/user-constraints';

/**
 * Account activation (/auth/register): a candidate added by the driving school enters the
 * invitation code and email, and sets a password.
 *
 * Design only: the backend has no activation endpoint yet, so a valid form shows a notice.
 */
@Component({
  selector: 'app-register',
  standalone: false,
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
})
export class RegisterComponent extends BaseComponent {
  private translate = inject(TranslateService);

  readonly form = new FormGroup({
    invitationCode: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.email,
        Validators.maxLength(USER_CONSTRAINTS.emailMaxLength),
      ],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, AppValidators.password],
    }),
  });

  onSubmit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }
    // TODO: call the activation endpoint when the backend has one
    this.errorMessage = this.translate.instant('AUTH.ACTIVATE.NOT_AVAILABLE');
  }
}
