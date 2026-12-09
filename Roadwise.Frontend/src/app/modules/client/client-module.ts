import {NgModule} from '@angular/core';

import {ClientRoutingModule} from './client-routing-module';
import {SharedModule} from '../shared/shared-module';
import {ClientLayoutComponent} from './client-layout/client-layout.component';
import {ClientHomeComponent} from './client-home/client-home.component';
import {InstructorHomeComponent} from './instructor-home/instructor-home.component';
import {CandidateHomeComponent} from './candidate-home/candidate-home.component';
import {CreateCandidateComponent} from './create-candidate/create-candidate.component';
import {AccountModule} from '../account/account-module';


@NgModule({
  declarations: [
    ClientLayoutComponent,
    ClientHomeComponent,
    InstructorHomeComponent,
    CandidateHomeComponent,
    CreateCandidateComponent
  ],
  imports: [
    SharedModule,
    ClientRoutingModule,
    // "Moj profil" (/client/profile) – ista stranica kao /admin/profile
    AccountModule
  ]
})
export class ClientModule { }
