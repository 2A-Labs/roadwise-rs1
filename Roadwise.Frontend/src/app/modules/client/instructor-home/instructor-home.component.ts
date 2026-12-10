import { Component } from '@angular/core';

/**
 * Početna stranica za instruktore vožnje (ruta /client/instructor).
 * Ovdje (i kao nove child rute ispod 'instructor' u client-routing-module.ts) idu stranice za instruktore.
 */
@Component({
  selector: 'app-instructor-home',
  standalone: false,
  templateUrl: './instructor-home.component.html',
  styleUrls: ['../../../../styles/portal.scss', './instructor-home.component.scss'],
})
export class InstructorHomeComponent {
  protected readonly today = new Date();
  protected readonly todayStart = startOfDay(this.today, 0).getTime();

  /** Monday to Sunday of the current week */
  protected readonly week = Array.from({ length: 7 }, (_, i) =>
    startOfDay(this.today, i - ((this.today.getDay() + 6) % 7))
  );

  protected readonly stages = [
    'INSTRUCTOR.HOME.STAGE_THEORY',
    'INSTRUCTOR.HOME.STAGE_DRIVING',
    'INSTRUCTOR.HOME.STAGE_NOT_STARTED',
    'INSTRUCTOR.HOME.STAGE_COMPLETED',
  ];
}

/** Midnight of the date moved by the given number of days. */
function startOfDay(date: Date, offsetDays: number): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + offsetDays);
}
