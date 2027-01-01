import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { filter, map } from 'rxjs';
import { CurrentUserService } from '../../../../core/services/auth/current-user.service';

interface PortalLink {
  path: string;
  icon: string;
  key: string;
  exact?: boolean;
  /** other pages that belong to this link, e.g. the tabs of Learning content */
  tabs?: string[];
}

interface Portal {
  titleKey: string;
  home: string;
  links: PortalLink[];
  /** box above the account */
  box: { titleKey: string; textKey: string };
  /** items of the settings menu; empty = the settings icon opens the profile */
  menu: PortalLink[];
}

const NEXT_LESSON_BOX = { titleKey: 'CANDIDATE.HOME.NEXT_LESSON', textKey: 'CANDIDATE.HOME.NO_LESSONS' };

const CANDIDATE_PORTAL: Portal = {
  box: NEXT_LESSON_BOX,
  menu: [],
  titleKey: 'CANDIDATE.NAV.PORTAL',
  home: '/client/candidate',
  links: [
    { path: '/client/candidate', icon: 'home', key: 'CANDIDATE.NAV.HOME', exact: true },
    { path: '/client/candidate/book-lesson', icon: 'calendar_month', key: 'CANDIDATE.NAV.BOOK_LESSON' },
    { path: '/client/candidate/theory', icon: 'menu_book', key: 'CANDIDATE.NAV.THEORY' },
    { path: '/client/candidate/progress', icon: 'show_chart', key: 'CANDIDATE.NAV.PROGRESS' },
  ],
};

const INSTRUCTOR_PORTAL: Portal = {
  box: NEXT_LESSON_BOX,
  menu: [],
  titleKey: 'INSTRUCTOR.NAV.PORTAL',
  home: '/client/instructor',
  links: [
    { path: '/client/instructor', icon: 'home', key: 'INSTRUCTOR.NAV.HOME', exact: true },
    { path: '/client/instructor/planner', icon: 'calendar_month', key: 'INSTRUCTOR.NAV.PLANNER' },
    { path: '/client/instructor/candidates', icon: 'group', key: 'INSTRUCTOR.NAV.STUDENTS' },
    { path: '/client/instructor/lesson-log', icon: 'assignment_turned_in', key: 'INSTRUCTOR.NAV.LESSON_LOG' },
  ],
};

const OWNER_PORTAL: Portal = {
  titleKey: 'OWNER.NAV.PORTAL',
  home: '/admin',
  links: [
    { path: '/admin', icon: 'home', key: 'OWNER.NAV.DASHBOARD', exact: true },
    { path: '/admin/candidates', icon: 'group', key: 'OWNER.NAV.CANDIDATES' },
    { path: '/admin/finances', icon: 'account_balance_wallet', key: 'OWNER.NAV.FINANCES' },
    {
      path: '/admin/theory-tests',
      icon: 'menu_book',
      key: 'OWNER.NAV.LEARNING',
      tabs: ['/admin/question-categories', '/admin/materials'],
    },
    { path: '/admin/instructors', icon: 'directions_car', key: 'OWNER.NAV.INSTRUCTORS' },
  ],
  box: { titleKey: 'OWNER.HOME.OVERDUE', textKey: 'CANDIDATE.HOME.NO_DATA' },
  menu: [
    { path: '/admin/profile', icon: 'manage_accounts', key: 'ADMIN_PANEL.MENU.MY_PROFILE' },
    { path: '/admin/settings', icon: 'settings', key: 'ADMIN_PANEL.MENU.SETTINGS' },
    { path: '/admin/question-categories', icon: 'category', key: 'ADMIN_PANEL.MENU.QUESTION_CATEGORIES' },
    { path: '/admin/license-categories', icon: 'badge', key: 'ADMIN_PANEL.MENU.LICENSE_CATEGORIES' },
    { path: '/admin/exchange-rates', icon: 'currency_exchange', key: 'ADMIN_PANEL.MENU.EXCHANGE_RATES' },
  ],
};

/**
 * Navigation of the owner, instructor and candidate portals: sidebar on desktop,
 * top bar + bottom navigation on mobile.
 */
@Component({
  selector: 'app-portal-sidebar',
  standalone: false,
  templateUrl: './portal-sidebar.component.html',
  styleUrl: './portal-sidebar.component.scss',
})
export class PortalSidebarComponent {
  private translate = inject(TranslateService);
  private userService = inject(CurrentUserService);
  private router = inject(Router);

  /** current address without ?query and #fragment */
  private url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => this.currentPath())
    ),
    { initialValue: this.currentPath() }
  );

  protected currentUser = this.userService.currentUser;
  protected portal = computed(() =>
    this.userService.isAdmin()
      ? OWNER_PORTAL
      : this.userService.isInstructor()
        ? INSTRUCTOR_PORTAL
        : CANDIDATE_PORTAL
  );

  protected readonly languages = [
    { code: 'bs', name: 'Bosanski' },
    { code: 'en', name: 'English' },
  ];

  /** routerLinkActive only knows one address per link, so links with tabs are checked here. */
  protected isActive(link: PortalLink): boolean {
    const url = this.url();
    return [link.path, ...(link.tabs ?? [])].some((path) => url === path || (!link.exact && url.startsWith(path + '/')));
  }

  private currentPath(): string {
    return this.router.url.split(/[?#]/)[0];
  }

  protected switchLanguage(code: string): void {
    this.translate.use(code);
    localStorage.setItem('language', code);
  }
}
