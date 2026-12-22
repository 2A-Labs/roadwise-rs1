import {NgModule} from '@angular/core';

import {ClientRoutingModule} from './client-routing-module';
import {SharedModule} from '../shared/shared-module';
import {ClientLayoutComponent} from './client-layout/client-layout.component';
import {ClientHomeComponent} from './client-home/client-home.component';
import {InstructorHomeComponent} from './instructor-home/instructor-home.component';
import {CandidateHomeComponent} from './candidate-home/candidate-home.component';
import {CreateCandidateComponent} from './create-candidate/create-candidate.component';
import {CandidatesListComponent} from './candidates-list/candidates-list.component';
import {CandidateDetailsComponent} from './candidate-details/candidate-details.component';
import {TrainingPackagesComponent} from './training-packages/training-packages.component';
import {DrivingSlotsComponent} from './driving-slots/driving-slots.component';
import {CandidateTheoryComponent} from './candidate-theory/candidate-theory.component';
import {CandidateTestAttemptComponent} from './candidate-test-attempt/candidate-test-attempt.component';
import {CandidateTestResultComponent} from './candidate-test-result/candidate-test-result.component';
import {CandidateTestHistoryComponent} from './candidate-test-history/candidate-test-history.component';
import {AccountModule} from '../account/account-module';


@NgModule({
  declarations: [
    ClientLayoutComponent,
    ClientHomeComponent,
    InstructorHomeComponent,
    CandidateHomeComponent,
    CreateCandidateComponent,
    CandidatesListComponent,
    CandidateDetailsComponent,
    TrainingPackagesComponent,
    DrivingSlotsComponent,
    CandidateTheoryComponent,
    CandidateTestAttemptComponent,
    CandidateTestResultComponent,
    CandidateTestHistoryComponent
  ],
  imports: [
    SharedModule,
    ClientRoutingModule,
    // "Moj profil" (/client/profile) – ista stranica kao /admin/profile
    AccountModule
  ]
})
export class ClientModule { }
