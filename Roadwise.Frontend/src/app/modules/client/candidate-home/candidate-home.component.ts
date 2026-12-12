import { Component, inject } from '@angular/core';
import { CurrentUserService } from '../../../core/services/auth/current-user.service';

/**
 * Početna stranica za kandidate autoškole (ruta /client/candidate).
 * Ovdje (i kao nove child rute ispod 'candidate' u client-routing-module.ts) idu stranice za kandidate.
 */
@Component({
  selector: 'app-candidate-home',
  standalone: false,
  templateUrl: './candidate-home.component.html',
  styleUrl: '../../../../styles/portal.scss',
})
export class CandidateHomeComponent {
  protected currentUser = inject(CurrentUserService).currentUser;
  protected readonly today = new Date();
}
