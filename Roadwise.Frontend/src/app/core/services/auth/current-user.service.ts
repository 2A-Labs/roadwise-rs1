// src/app/core/services/auth/current-user.service.ts
import { Injectable, inject, computed } from '@angular/core';
import { AuthFacadeService } from './auth-facade.service';

@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  private auth = inject(AuthFacadeService);

  /** Signal koji UI može čitati (readonly) */
  currentUser = computed(() => this.auth.currentUser());

  isAuthenticated = computed(() => this.auth.isAuthenticated());
  isAdmin = computed(() => this.auth.isAdmin());
  isInstructor = computed(() => this.auth.isInstructor());
  isCandidate = computed(() => this.auth.isCandidate());

  get snapshot() {
    return this.auth.currentUser();
  }

  /** Pravilo: admin > instruktor > kandidat > korisnik bez uloge (/client) */
  getDefaultRoute(): string {
    const user = this.snapshot;
    if (!user) return '/auth/login';

    if (user.isAdmin) return '/admin';
    if (user.isInstructor) return '/client/instructor';
    if (user.isCandidate) return '/client/candidate';
    return '/client';
  }
}
