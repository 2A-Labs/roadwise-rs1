import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import {FitPaginatorBarComponent} from './components/fit-paginator-bar/fit-paginator-bar.component';
import {materialModules} from './material-modules';
import {FormsModule, ReactiveFormsModule} from '@angular/forms';
import {TranslatePipe} from '@ngx-translate/core';
import { ConfirmPromptComponent } from './components/confirm-prompt/confirm-prompt.component';
import { FitConfirmDialogComponent } from './components/fit-confirm-dialog/fit-confirm-dialog.component';
import {DialogHelperService} from './services/dialog-helper.service';
import { FitLoadingBarComponent } from './components/fit-loading-bar/fit-loading-bar.component';
import { FitTableSkeletonComponent } from './components/fit-table-skeleton/fit-table-skeleton.component';
import { FitFieldErrorComponent } from './components/fit-field-error/fit-field-error.component';
import { CurrencySelectorComponent } from './components/currency-selector/currency-selector.component';
import { AppHeaderComponent } from './components/app-header/app-header.component';
import { PortalSidebarComponent } from './components/portal-sidebar/portal-sidebar.component';
import { BlankPageComponent } from './components/blank-page/blank-page.component';
import { MoneyPipe } from './pipes/money.pipe';
import { ApiUrlPipe } from './pipes/api-url.pipe';
import { ImageDropZoneComponent } from './components/image-drop-zone/image-drop-zone.component';



@NgModule({
  declarations: [
    FitPaginatorBarComponent,
    FitConfirmDialogComponent,
    ConfirmPromptComponent,
    FitLoadingBarComponent,
    FitTableSkeletonComponent,
    FitFieldErrorComponent,
    CurrencySelectorComponent,
    AppHeaderComponent,
    PortalSidebarComponent,
    BlankPageComponent,
    MoneyPipe,
    ApiUrlPipe,
    ImageDropZoneComponent
  ],
  imports: [
    CommonModule,
    // routerLink u AppHeaderComponent (samo direktive, bez ruta)
    RouterModule,
    ReactiveFormsModule,
    FormsModule,
    TranslatePipe,
    ...materialModules
  ],
  providers: [
    DialogHelperService
  ],
  exports:[
    FitPaginatorBarComponent,
    CommonModule,
    ReactiveFormsModule,
    TranslatePipe,
    FormsModule,
    FitLoadingBarComponent,
    FitTableSkeletonComponent,
    FitFieldErrorComponent,
    CurrencySelectorComponent,
    AppHeaderComponent,
    PortalSidebarComponent,
    BlankPageComponent,
    MoneyPipe,
    ApiUrlPipe,
    ImageDropZoneComponent,
    materialModules
  ]
})
export class SharedModule { }
