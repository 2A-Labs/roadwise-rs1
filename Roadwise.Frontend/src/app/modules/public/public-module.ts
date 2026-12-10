import {NgModule} from '@angular/core';

import {PublicRoutingModule} from './public-routing-module';
import {PublicLayoutComponent} from './public-layout/public-layout.component';
import {SharedModule} from '../shared/shared-module';
import {ConverterComponent} from './converter/converter.component';


@NgModule({
  declarations: [
    PublicLayoutComponent,
    ConverterComponent
  ],
  imports: [
    SharedModule,
    PublicRoutingModule
  ]
})
export class PublicModule { }
