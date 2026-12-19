import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { catchError, of } from 'rxjs';
type Workspace='overview'|'market'|'feasibility'|'engineering'|'planning'|'execution'|'quality'|'maintenance'|'finance'|'optimization'|'data'|'governance';
type Health={status:string;product:string;storageMode:string;version:string};
@Component({selector:'umi-root',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./app.component.html',styleUrl:'./app.component.css'})
export class AppComponent implements OnInit{
 private readonly http=inject(HttpClient);
 readonly active=signal<Workspace>('overview'); readonly apiOnline=signal(false); readonly health=signal<Health|null>(null);
 readonly notice=signal('محیط مستقل آماده پیکربندی است.'); readonly caseCode=signal(''); readonly caseTitle=signal('');
 readonly currency=signal('IRR'); readonly horizon=signal(12); readonly discountRate=signal(0.025);
 readonly connectorEnabled=signal(false); readonly selectedSource=signal('sqlserver');
 readonly sections:{key:Workspace;title:string;caption:string;icon:string}[]=[
 {key:'overview',title:'میز مدیریت',caption:'نمای کلان پروژه و شاخص‌ها',icon:'⌂'},
 {key:'market',title:'هوشمندی بازار',caption:'تقاضا، قیمت و فرصت فروش',icon:'◎'},
 {key:'feasibility',title:'امکان‌سنجی اقتصادی',caption:'سرمایه‌گذاری و سناریوها',icon:'◇'},
 {key:'engineering',title:'مهندسی محصول و BOM',caption:'فرمول، مواد و مسیر ساخت',icon:'▦'},
 {key:'planning',title:'برنامه‌ریزی تولید',caption:'ماشین، ظرفیت و زمان‌بندی',icon:'◷'},
 {key:'execution',title:'کنترل عملیات',caption:'پیشرفت، توقف و باززمان‌بندی',icon:'▶'},
 {key:'quality',title:'کیفیت و SPC',caption:'کنترل آماری و قابلیت فرایند',icon:'⌁'},
 {key:'maintenance',title:'نگهداری و تعمیرات',caption:'خرابی، قابلیت اطمینان و PM',icon:'⚙'},
 {key:'finance',title:'مالی و بهای تمام‌شده',caption:'ABC/TDABC و جریان نقدی',icon:'₮'},
 {key:'optimization',title:'تصمیم‌سازی و بهینه‌سازی',caption:'MILP، ریسک و سناریو',icon:'⌘'},
 {key:'data',title:'مرکز داده و اتصال‌ها',caption:'بانک مستقل و منابع مجاز',icon:'⇄'},
 {key:'governance',title:'ردیابی و حاکمیت',caption:'منشأ داده، نسخه و تأیید',icon:'◈'}];
 readonly currentSection=computed(()=>this.sections.find(x=>x.key===this.active()));
 ngOnInit():void{this.http.get<Health>('/api/umi-mom/health').pipe(catchError(()=>of(null))).subscribe(x=>{this.health.set(x);this.apiOnline.set(!!x&&x.status==='ok');this.notice.set(x?'هسته مستقل و سرویس ذخیره‌سازی در دسترس است.':'رابط مستقل اجرا شده؛ سرویس API هنوز متصل نیست.');});}
 open(s:Workspace):void{this.active.set(s);} setConnector(v:boolean):void{this.connectorEnabled.set(v);}
 saveDraft():void{this.notice.set(this.caseCode().trim()&&this.caseTitle().trim()?'فرم اولیه آماده ارسال به هسته مستقل است؛ ثبت نهایی پس از اتصال API انجام می‌شود.':'برای ایجاد پرونده، کد و عنوان پروژه را وارد کنید.');}
}