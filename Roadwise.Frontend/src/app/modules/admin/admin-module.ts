import {NgModule} from '@angular/core';

import {AdminRoutingModule} from './admin-routing-module';
import {AdminLayoutComponent} from './admin-layout/admin-layout.component';
import {AdminHomeComponent} from './admin-home/admin-home.component';
import {SharedModule} from '../shared/shared-module';
import {AccountModule} from '../account/account-module';
import { ExchangeRatesComponent } from './finance/exchange-rates/exchange-rates.component';
import { AdminSettingsComponent } from './admin-settings/admin-settings.component';
import { LicenseCategoriesComponent } from './training/license-categories/license-categories.component';
import { QuestionCategoriesComponent } from './theory-tests/question-categories/question-categories.component';
import { TheoryTestsComponent } from './theory-tests/theory-tests/theory-tests.component';
import { LearningContentComponent } from './theory-tests/learning-content/learning-content.component';
import { QuestionsComponent } from './theory-tests/questions/questions.component';
import { MaterialsComponent } from './theory-tests/materials/materials.component';
import { LearningDocumentsComponent } from './theory-tests/learning-documents/learning-documents.component';
import { VideoLessonsComponent } from './theory-tests/video-lessons/video-lessons.component';


@NgModule({
  declarations: [
    AdminLayoutComponent,
    AdminHomeComponent,
    ExchangeRatesComponent,
    AdminSettingsComponent,
    QuestionCategoriesComponent,
    LicenseCategoriesComponent,
    TheoryTestsComponent,
    QuestionsComponent,
    LearningContentComponent,
    MaterialsComponent,
    VideoLessonsComponent,
    LearningDocumentsComponent,
  ],
  imports: [
    AdminRoutingModule,
    SharedModule,
    // "Moj profil" (/admin/profile) – ista stranica kao /client/profile
    AccountModule,
  ]
})
export class AdminModule { }
