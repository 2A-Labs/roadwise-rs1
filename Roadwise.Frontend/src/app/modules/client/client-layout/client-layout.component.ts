import { Component, computed, inject } from '@angular/core';
import { CurrentUserService } from '../../../core/services/auth/current-user.service';

/**
 * Layout klijentskog dijela (/client/...): kandidat i instruktor imaju sidebar, ostali header.
 * Nove stranice za kandidate dodaj kao children u client-routing-module.ts.
 */
@Component({
  selector: 'app-client-layout',
  standalone: false,
  templateUrl: './client-layout.component.html',
  styleUrl: './client-layout.component.scss'
})
export class ClientLayoutComponent {
  private currentUser = inject(CurrentUserService);

  protected showSidebar = computed(
    () =>
      !this.currentUser.isAdmin() &&
      (this.currentUser.isInstructor() || this.currentUser.isCandidate())
  );
}
