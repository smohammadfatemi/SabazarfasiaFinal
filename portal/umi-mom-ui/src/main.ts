import { registerLocaleData } from '@angular/common';
import localeFa from '@angular/common/locales/fa';
import { HttpInterceptorFn, provideHttpClient, withInterceptors } from '@angular/common/http';
import { LOCALE_ID, provideZonelessChangeDetection } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app/app.component';
registerLocaleData(localeFa);
const dataModeInterceptor: HttpInterceptorFn = (request, next) => {
 const mode = localStorage.getItem('umi-mom-data-mode') ?? 'independent';
 return next(request.clone({ setHeaders: { 'X-UMI-Data-Mode': mode } }));
};
bootstrapApplication(AppComponent,{providers:[provideHttpClient(withInterceptors([dataModeInterceptor])),provideZonelessChangeDetection(),{provide:LOCALE_ID,useValue:'fa-IR'}]}).catch(error=>console.error('UMI-MOM startup failed',error));