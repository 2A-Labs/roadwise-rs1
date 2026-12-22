import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ClientLayoutComponent } from './client-layout/client-layout.component';
import { ClientHomeComponent } from './client-home/client-home.component';
import { InstructorHomeComponent } from './instructor-home/instructor-home.component';
import { CandidateHomeComponent } from './candidate-home/candidate-home.component';
import { BlankPageComponent } from '../shared/components/blank-page/blank-page.component';
import { CreateCandidateComponent } from './create-candidate/create-candidate.component';
import { CandidatesListComponent } from './candidates-list/candidates-list.component';
import { CandidateDetailsComponent } from './candidate-details/candidate-details.component';
import { CandidateTheoryComponent } from './candidate-theory/candidate-theory.component';
import { CandidateTestAttemptComponent } from './candidate-test-attempt/candidate-test-attempt.component';
import { CandidateTestResultComponent } from './candidate-test-result/candidate-test-result.component';
import { TrainingPackagesComponent } from './training-packages/training-packages.component';
import { DrivingSlotsComponent } from './driving-slots/driving-slots.component';
import { MyProfileComponent } from '../account/my-profile/my-profile.component';
import { myAuthData, myAuthGuard } from '../../core/guards/my-auth-guard';

// Rute ispod /client (guard u app-routing-module.ts: bilo koji prijavljeni korisnik).
// Stranice za instruktore idu ispod 'instructor', a stranice za kandidate ispod 'candidate'.
const routes: Routes = [
  {
    path: '',
    component: ClientLayoutComponent,
    children: [
      // /client → korisnik bez uloge
      { path: '', component: ClientHomeComponent, pathMatch: 'full' },
      // /client/instructor → samo instruktori
      {
        path: 'instructor',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireInstructor: true }),
        component: InstructorHomeComponent
      },
      // /client/instructor/candidates → lista kandidata
      {
        path: 'instructor/candidates',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireInstructor: true }),
        component: CandidatesListComponent
      },
      // /client/instructor/candidates/new (mora biti prije ':id', inače bi "new" bio id) → instruktor dodaje kandidata
      {
        path: 'instructor/candidates/new',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireInstructor: true }),
        component: CreateCandidateComponent
      },
      // /client/instructor/candidates/5 → detalji kandidata
      {
        path: 'instructor/candidates/:id',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireInstructor: true }),
        component: CandidateDetailsComponent
      },
      // /client/instructor/packages → paketi obuke
      {
        path: 'instructor/packages',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireInstructor: true }),
        component: TrainingPackagesComponent
      },
      // /client/candidate → samo kandidati
      {
        path: 'candidate',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireCandidate: true }),
        component: CandidateHomeComponent
      },
      // /client/instructor/planner → termini vožnje instruktora
      {
        path: 'instructor/planner',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireInstructor: true }),
        component: DrivingSlotsComponent
      },
      // empty pages linked from the sidebar
      {
        path: 'instructor/lesson-log',
        canActivate: [myAuthGuard],
        data: { ...myAuthData({ requireInstructor: true }), titleKey: 'INSTRUCTOR.NAV.LESSON_LOG' },
        component: BlankPageComponent
      },
      {
        path: 'candidate/book-lesson',
        canActivate: [myAuthGuard],
        data: { ...myAuthData({ requireCandidate: true }), titleKey: 'CANDIDATE.NAV.BOOK_LESSON' },
        component: BlankPageComponent
      },
      // /client/candidate/attempts/5 → kandidat radi test (nezavršen pokušaj)
      {
        path: 'candidate/attempts/:id',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireCandidate: true }),
        component: CandidateTestAttemptComponent
      },
      // /client/candidate/attempts/5/result → rezultat predanog pokušaja (samo vlastiti, backend vraća 404 za tuđi)
      {
        path: 'candidate/attempts/:id/result',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireCandidate: true }),
        component: CandidateTestResultComponent
      },
      // /client/candidate/theory → teorija (tabovi: video lekcije, dokumenti, testovi)
      {
        path: 'candidate/theory',
        canActivate: [myAuthGuard],
        data: myAuthData({ requireCandidate: true }),
        component: CandidateTheoryComponent
      },
      {
        path: 'candidate/progress',
        canActivate: [myAuthGuard],
        data: { ...myAuthData({ requireCandidate: true }), titleKey: 'CANDIDATE.NAV.PROGRESS' },
        component: BlankPageComponent
      },
      // ista stranica kao /admin/profile (deklarisana u AccountModule)
      { path: 'profile', component: MyProfileComponent },
    ]
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class ClientRoutingModule { }
