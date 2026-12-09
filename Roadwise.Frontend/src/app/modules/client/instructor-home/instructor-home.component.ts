import { Component, inject } from '@angular/core';
import { CurrentUserService } from '../../../core/services/auth/current-user.service';

/**
 * Početna stranica za instruktore vožnje (ruta /client/instructor).
 * Ovdje (i kao nove child rute ispod 'instructor' u client-routing-module.ts) idu stranice za instruktore.
 */
@Component({
  selector: 'app-instructor-home',
  standalone: false,
  templateUrl: './instructor-home.component.html',
  styleUrl: '../client-home/client-home.component.scss',
})
export class InstructorHomeComponent {
  protected currentUser = inject(CurrentUserService).currentUser;
}
