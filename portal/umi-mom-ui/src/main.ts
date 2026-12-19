import { LOCALE_ID, registerLocaleData } from '@angular/common';
import localeFa from '@angular/common/locales/fa';
import { provideHttpClient } from '@angular/common/http';
import { provideZonelessChangeDetection } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app/app.component';
registerLocaleData(localeFa);
bootstrapApplication(AppComponent,{providers:[provideHttpClient(),provideZonelessChangeDetection(),{provide:LOCALE_ID,useValue:'fa-IR'}]}).catch(error=>console.error('UMI-MOM startup failed',error));