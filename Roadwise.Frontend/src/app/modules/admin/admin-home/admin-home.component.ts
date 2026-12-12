import { Component, inject } from '@angular/core';
import { CurrentUserService } from '../../../core/services/auth/current-user.service';

/**
 * Početna stranica admin panela (ruta /admin).
 * Ovdje ide dashboard (tačka 10 uputa: https://ui-patterns.com/patterns/dashboard).
 */
@Component({
  selector: 'app-admin-home',
  standalone: false,
  templateUrl: './admin-home.component.html',
  styleUrl: '../../../../styles/portal.scss',
})
export class AdminHomeComponent {
  protected currentUser = inject(CurrentUserService).currentUser;
  protected readonly today = new Date();
  protected readonly weekStart = this.dayOfWeek(0);
  protected readonly weekEnd = this.dayOfWeek(6);

  /** 0 = Monday, 6 = Sunday of the current week */
  private dayOfWeek(day: number): Date {
    const d = this.today;
    return new Date(d.getFullYear(), d.getMonth(), d.getDate() - ((d.getDay() + 6) % 7) + day);
  }
}
