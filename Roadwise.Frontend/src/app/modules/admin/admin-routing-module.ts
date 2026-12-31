import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { AdminLayoutComponent } from './admin-layout/admin-layout.component';
import { AdminHomeComponent } from './admin-home/admin-home.component';
import { MyProfileComponent } from '../account/my-profile/my-profile.component';
import { AdminSettingsComponent } from './admin-settings/admin-settings.component';
import { ExchangeRatesComponent } from './finance/exchange-rates/exchange-rates.component';
import { LicenseCategoriesComponent } from './training/license-categories/license-categories.component';
import { QuestionCategoriesComponent } from './theory-tests/question-categories/question-categories.component';
import { LearningContentComponent } from './theory-tests/learning-content/learning-content.component';
import { VideoLessonsComponent } from './theory-tests/video-lessons/video-lessons.component';
import { BlankPageComponent } from '../shared/components/blank-page/blank-page.component';

// Rute ispod /admin (guard u app-routing-module.ts: samo administrator).
// Nove stranice za Roadwise (kandidati, termini, testovi...) dodaju se kao children.
const routes: Routes = [
  {
    path: '',
    component: AdminLayoutComponent,
    children: [
      // POČETNA (/admin) – mjesto za dashboard
      {
        path: '',
        component: AdminHomeComponent,
        pathMatch: 'full',
      },

      // FINANCE
      {
        path: 'exchange-rates',
        component: ExchangeRatesComponent,
      },

      // TEORIJSKI TESTOVI
      {
        path: 'theory-tests',
        component: LearningContentComponent,
      },
      {
        path: 'theory-tests/:id/questions',
        component: LearningContentComponent,
      },
      // video lekcije (dokumenti dolaze u #50)
      {
        path: 'materials',
        component: VideoLessonsComponent,
      },
      {
        path: 'question-categories',
        component: QuestionCategoriesComponent,
      },
      {
        path: 'license-categories',
        component: LicenseCategoriesComponent,
      },

      // empty pages linked from the sidebar and Learning content
      { path: 'candidates', component: BlankPageComponent, data: { titleKey: 'OWNER.NAV.CANDIDATES' } },
      { path: 'finances', component: BlankPageComponent, data: { titleKey: 'OWNER.NAV.FINANCES' } },
      { path: 'instructors', component: BlankPageComponent, data: { titleKey: 'OWNER.NAV.INSTRUCTORS' } },

      // POSTAVKE APLIKACIJE (prazna stranica – ovdje idu postavke aplikacije)
      {
        path: 'settings',
        component: AdminSettingsComponent,
      },

      // MOJ PROFIL (ista stranica kao /client/profile, deklarisana u AccountModule)
      {
        path: 'profile',
        component: MyProfileComponent,
      },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class AdminRoutingModule {}
