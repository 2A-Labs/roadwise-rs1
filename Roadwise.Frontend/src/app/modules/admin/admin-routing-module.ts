import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { AdminLayoutComponent } from './admin-layout/admin-layout.component';
import { AdminHomeComponent } from './admin-home/admin-home.component';
import { MyProfileComponent } from '../account/my-profile/my-profile.component';
import { AdminSettingsComponent } from './admin-settings/admin-settings.component';
import { ExchangeRatesComponent } from './finance/exchange-rates/exchange-rates.component';
import { LicenseCategoriesComponent } from './training/license-categories/license-categories.component';
import { QuestionCategoriesComponent } from './theory-tests/question-categories/question-categories.component';
import { TheoryTestsComponent } from './theory-tests/theory-tests/theory-tests.component';
import { QuestionsComponent } from './theory-tests/questions/questions.component';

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
        component: TheoryTestsComponent,
      },
      {
        path: 'theory-tests/:id/questions',
        component: QuestionsComponent,
      },
      {
        path: 'question-categories',
        component: QuestionCategoriesComponent,
      },
      {
        path: 'license-categories',
        component: LicenseCategoriesComponent,
      },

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
