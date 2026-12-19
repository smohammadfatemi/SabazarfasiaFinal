import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { catchError, of } from 'rxjs';
type Workspace='overview'|'market'|'feasibility'|'order-evaluation'|'engineering'|'planning'|'execution'|'quality'|'maintenance'|'finance'|'optimization'|'data'|'governance';
type Health={status:string;product:string;storageMode:string;version:string};
type LoanScheduleInputs={principal:number;ratePerPeriod:number;totalPeriods:number;disbursementPeriod:number;gracePeriods:number;repaymentMethod:string;graceInterestMode:string;roundingDigits:number};
type LoanScheduleApplyResult={applied:boolean;error:string|null;periodIds:string[];schedule:LoanSchedule|null};
type LoanSchedule={originalPrincipal:number;totalInterestAccrued:number;totalInterestPaid:number;totalPrincipalPaid:number;totalPayments:number;closingBalance:number;rows:{periodNumber:number;openingBalance:number;drawdown:number;interestAccrued:number;interestPaid:number;principalPaid:number;totalPayment:number;capitalizedInterest:number;closingBalance:number}[]};
type ProjectSummary={id:string;code:string;title:string;currencyCode:string;version:number;horizonPeriods:number;createdAtUtc:string};
type ScenarioSummary={id:string;code:string;name:string;probability:number;periodCount:number};
type Evaluation={isComplete:boolean;missingInputs:string[];expectedNpv:number|null;probabilityOfLoss:number|null;expectedLoss:number|null;cvarLoss:number|null;worstCaseNpv:number|null;bestCaseNpv:number|null;scenarios:{code:string;probability:number;npv:number;peakCashDeficit:number;irr:number|null;mirr:number|null;paybackPeriod:number|null;discountedPaybackPeriod:number|null;profitabilityIndex:number|null;minimumDscr:number|null;equityIrr:number|null;financingMetricsComplete:boolean;taxTrace:{periodNumber:number;taxPaid:number;equityTaxPaid:number|null;taxRate:number|null;taxableIncome:number|null;equityTaxableIncome:number|null;method:string}[]}[]};
type OrderResult={id:string;code:string;version:number;currencyCode:string;contributionMarginPerUnit:number;totalContribution:number;relevantCostTotal:number;expectedOrderProfit:number;breakEvenQuantity:number|null;marginOfSafetyQuantity:number|null;marginOfSafetyPercent:number|null;minimumEconomicUnitPrice:number;contributionPerBottleneckHour:number;workingCapitalNeed:number;availableLiquidity:number;liquidityFeasible:boolean;recommendedDecision:string;decisionReasons:string[];approvalStatus:string;requiresHumanApproval:boolean;modelVersion:string};
@Component({selector:'umi-root',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./app.component.html',styleUrl:'./app.component.css'})
export class AppComponent implements OnInit{
 private readonly http=inject(HttpClient);
 readonly active=signal<Workspace>('overview'); readonly apiOnline=signal(false); readonly csrfToken=signal("");
 readonly authReady=signal(false); readonly authenticated=signal(false); readonly authUserName=signal('');
 readonly authPassword=signal(''); readonly authRoles=signal<string[]>([]); readonly authError=signal('');
 readonly health=signal<Health|null>(null);
 readonly projects=signal<ProjectSummary[]>([]); readonly scenarios=signal<ScenarioSummary[]>([]); readonly evaluation=signal<Evaluation|null>(null);
 readonly orderResult=signal<OrderResult|null>(null); readonly saving=signal(false);
 readonly selectedProjectId=signal(''); readonly selectedScenarioId=signal('');
 readonly notice=signal('محیط مستقل آماده پیکربندی است.'); readonly caseCode=signal(''); readonly caseTitle=signal('');
 readonly currency=signal(''); readonly horizon=signal<number|null>(null); readonly discountRate=signal<number|null>(null);
 readonly openingCash=signal<number|null>(null); readonly cvarConfidence=signal<number|null>(null); readonly financeRate=signal<number|null>(null); readonly reinvestmentRate=signal<number|null>(null); readonly taxRate=signal<number|null>(null);
 readonly scenarioCode=signal('BASE'); readonly scenarioName=signal('سناریوی مبنا'); readonly scenarioProbability=signal<number|null>(1);
 readonly loanPrincipal=signal<number|null>(null); readonly loanDisbursementPeriod=signal<number|null>(null); readonly loanRatePerPeriod=signal<number|null>(null); readonly loanPeriods=signal<number|null>(null); readonly loanGracePeriods=signal<number|null>(null); readonly loanRepaymentMethod=signal(''); readonly loanGraceInterestMode=signal(''); readonly loanRoundingDigits=signal(4); readonly loanSchedule=signal<LoanSchedule|null>(null); readonly loanPreviewInputs=signal<LoanScheduleInputs|null>(null); readonly loanPreviewScenarioId=signal(""); readonly loanApplying=signal(false); readonly loanApplied=signal(false); readonly loanApplyConfirmed=signal(false);
  readonly periodNumber=signal<number|null>(null); readonly revenue=signal<number|null>(null); readonly variableCost=signal<number|null>(null);
 readonly fixedCost=signal<number|null>(null); readonly capex=signal<number|null>(null); readonly taxPaid=signal<number|null>(null); readonly depreciationExpense=signal<number|null>(null);
 readonly workingCapitalChange=signal<number|null>(null); readonly otherCashFlow=signal<number|null>(null);
 readonly debtDrawdown=signal<number|null>(null); readonly interestExpense=signal<number|null>(null); readonly principalRepayment=signal<number|null>(null); readonly maintenanceCapex=signal<number|null>(null); readonly salvageValue=signal<number|null>(null);
 readonly orderCode=signal(''); readonly orderTitle=signal(''); readonly orderCurrency=signal('');
 readonly orderQuantity=signal<number|null>(null); readonly orderPrice=signal<number|null>(null); readonly orderVariableCost=signal<number|null>(null);
 readonly orderFixedCost=signal<number|null>(null); readonly orderOpportunityCost=signal<number|null>(null); readonly orderFinancingCost=signal<number|null>(null);
 readonly orderRiskLoss=signal<number|null>(null); readonly orderTargetProfit=signal<number|null>(null);
 readonly orderWorkingCapital=signal<number|null>(null); readonly orderAvailableLiquidity=signal<number|null>(null);
 readonly orderBottleneckHours=signal<number|null>(null); readonly orderBottleneckAvailable=signal<number|null>(null);
 readonly orderCapacityFeasible=signal<boolean|null>(null); readonly orderDeliveryFeasible=signal<boolean|null>(null); readonly orderHardBlocker=signal<boolean|null>(null);
 readonly marketProductCode=signal(''); readonly marketSegment=signal(''); readonly marketRegion=signal(''); readonly marketUnit=signal('');
 readonly marketPeriod=signal<number|null>(null); readonly marketQuantity=signal<number|null>(null);
 readonly marketCapacityConstrained=signal<boolean|null>(null); readonly marketQuality=signal<number|null>(null);
 readonly marketSourceName=signal(''); readonly marketSourceReference=signal('');
 readonly marketForecastResult=signal<{selectedMethod:string;forecastPeriodNumber:number;forecastQuantity:number;lowerQuantity:number;upperQuantity:number;mae:number;wape:number;intervalType:string;snapshotHash:string}|null>(null);
 readonly priceProduct=signal(''); readonly priceGrade=signal(''); readonly priceGeography=signal(''); readonly priceCurrency=signal('');
 readonly priceUnit=signal(''); readonly priceDateJalali=signal(''); readonly priceAmount=signal<number|null>(null);
 readonly priceDelivery=signal(''); readonly pricePayment=signal(''); readonly priceVolume=signal<number|null>(null);
 readonly priceSourceName=signal(''); readonly priceSourceReference=signal('');
 readonly priceBenchmark=signal<{medianUnitPrice:number;observationCount:number;currencyCode:string;unitCode:string;firstObservedOnJalali:string;lastObservedOnJalali:string}|null>(null);
 readonly planningRequestJson=signal(''); readonly scheduleResult=signal<{status:string;makespan:number;schedule:{job_id:string;operation_id:string;machine:string;start_period:number;finish_period:number;duration:number}[];validation:{passed:boolean;errors:string[]};requires_human_approval:boolean;dispatch_issued:boolean}|null>(null);
 readonly scheduleRuns=signal<{id:string;status:string;objective:string;makespan:number;validationPassed:boolean;requiresHumanApproval:boolean;inputSnapshotHash:string}[]>([]);
 readonly oppCode=signal(''); readonly oppTitle=signal(''); readonly oppProduct=signal(''); readonly oppSegment=signal('');
 readonly oppRegion=signal(''); readonly oppUnit=signal(''); readonly oppCurrency=signal('');
 readonly oppQuantity=signal<number|null>(null); readonly oppPrice=signal<number|null>(null); readonly oppVariableCost=signal<number|null>(null);
 readonly oppIncrementalCost=signal<number|null>(null); readonly oppAcquisitionCost=signal<number|null>(null);
 readonly oppWinProbability=signal<number|null>(null); readonly oppHorizonDays=signal<number|null>(null);
 readonly oppCalibrationStatus=signal('UNAVAILABLE'); readonly oppModelVersion=signal('');
 readonly oppCapacityStatus=signal('UNKNOWN'); readonly oppRisk=signal<number|null>(null);
 readonly oppUrgency=signal<number|null>(null); readonly oppDataQuality=signal<number|null>(null); readonly oppHardBlocker=signal<boolean|null>(null);
 readonly opportunityScore=signal<{expectedContribution:number|null;expectedValue:number|null;recommendedAction:string;reasons:string[];actionPriorityScore:number|null;snapshotHash:string}|null>(null);
 readonly connectorName=signal(''); readonly connectorServer=signal(''); readonly connectorDatabase=signal(''); readonly connectorSchema=signal('');
 readonly connectorSecretRef=signal(''); readonly connectorAllowedObjectsJson=signal('');
 readonly connectorProfileId=signal<number|null>(null);
 readonly connectorProfiles=signal<{id:number;name:string;provider:string;serverName:string;databaseName:string;defaultSchema:string;secretReference:string;enabled:boolean;lastTestedAtUtc:string|null}[]>([]);
 readonly connectorTestResult=signal<any|null>(null);
 readonly connectorImportSchema=signal(''); readonly connectorImportTable=signal(''); readonly connectorImportColumnsJson=signal('');
 readonly connectorRowLimit=signal(500);
 readonly connectorSnapshots=signal<{id:string;sourceSchema:string;sourceTable:string;rowCount:number;snapshotHash:string;importedAtUtc:string}[]>([]);
 readonly connectorSnapshotRows=signal<any|null>(null);
 readonly connectorEnabled=signal(false); readonly selectedSource=signal('sqlserver');
 readonly sections:{key:Workspace;title:string;caption:string;icon:string}[]=[
 {key:'overview',title:'میز مدیریت',caption:'نمای کلان پروژه و شاخص‌ها',icon:'⌂'},
 {key:'market',title:'هوشمندی بازار',caption:'تقاضا، قیمت و فرصت فروش',icon:'◎'},
 {key:'feasibility',title:'امکان‌سنجی سرمایه‌گذاری',caption:'سرمایه‌گذاری و سناریوها',icon:'◇'},
 {key:'order-evaluation',title:'ارزیابی اقتصادی سفارش',caption:'حاشیه مشارکت، سربه‌سر و گیت تصمیم',icon:'▤'},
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
 ngOnInit():void{
  this.http.get<{requestToken:string}>('/api/auth/csrf').pipe(catchError(()=>of(null))).subscribe(x=>{this.csrfToken.set(x?.requestToken??'');this.refreshAuth();});
  this.http.get<Health>('/api/umi-mom/health').pipe(catchError(()=>of(null))).subscribe(x=>{
   this.health.set(x);this.apiOnline.set(!!x&&x.status==='ok');
   if(!x)this.notice.set('\u062e\u062f\u0645\u062a API \u062f\u0631 \u062f\u0633\u062a\u0631\u0633 \u0646\u06cc\u0633\u062a.');
  });
 }
 refreshAuth():void{
  this.http.get<any>('/api/auth/me').subscribe({next:r=>{
   this.authenticated.set(true);this.authUserName.set(r.userName??'');this.authRoles.set(r.roles??[]);
   this.authReady.set(true);this.loadProjects();
  },error:()=>{this.authenticated.set(false);this.authRoles.set([]);this.authReady.set(true);}});
 }
 login():void{
  this.authError.set('');
  this.post<any>('/api/auth/login',{userName:this.authUserName(),password:this.authPassword(),rememberMe:true}).subscribe({
   next:r=>{
    this.http.get<{requestToken:string}>('/api/auth/csrf').subscribe({
     next:t=>{this.csrfToken.set(t.requestToken);this.authenticated.set(true);this.authUserName.set(r.userName??this.authUserName());this.authRoles.set(r.roles??[]);this.authPassword.set('');this.authReady.set(true);this.loadProjects();},
     error:()=>{this.authError.set('Login succeeded, but security token refresh failed. Reload the page.');}
    });
   },
   error:()=>this.authError.set('Sign-in failed. Check username and password.')
  });
 }
 logout():void{
  this.post('/api/auth/logout',{}).subscribe({
   next:()=>{this.authenticated.set(false);this.authRoles.set([]);this.authPassword.set('');this.http.get<{requestToken:string}>('/api/auth/csrf').subscribe({next:t=>this.csrfToken.set(t.requestToken),error:()=>this.csrfToken.set('')});},
   error:()=>{this.authenticated.set(false);this.authRoles.set([]);this.authPassword.set('');this.csrfToken.set('');}
  });
 }
 private post<T>(url:string,body:unknown){return this.http.post<T>(url,body,{headers:{'X-XSRF-TOKEN':this.csrfToken()}});}loadProjects():void{this.http.get<ProjectSummary[]>('/api/umi-mom/projects').pipe(catchError(()=>of([]))).subscribe(x=>this.projects.set(x));}
 loadScenarios(projectId:string):void{this.selectedProjectId.set(projectId);this.evaluation.set(null);if(!projectId){this.scenarios.set([]);this.selectedScenarioId.set('');return;}this.http.get<ScenarioSummary[]>('/api/umi-mom/projects/'+projectId+'/scenarios').pipe(catchError(()=>of([]))).subscribe(x=>{this.scenarios.set(x);this.selectedScenarioId.set(x[0]?.id??'');});}
 open(s:Workspace):void{this.active.set(s);if(s==='planning')this.loadScheduleRuns();if(s==='data')this.loadConnectors();} setConnector(v:boolean):void{this.connectorEnabled.set(v);}
 saveDraft():void{
  if(!this.caseCode().trim()||!this.caseTitle().trim()||!this.currency().trim()||this.horizon()===null||this.horizon()!<2||this.discountRate()===null||this.discountRate()!<=-1||this.cvarConfidence()===null||this.cvarConfidence()!<=0||this.cvarConfidence()!>=1||this.openingCash()===null||this.openingCash()!<0||(this.financeRate()!==null&&(this.financeRate()!<=-1||this.financeRate()!>10))||(this.reinvestmentRate()!==null&&(this.reinvestmentRate()!<=-1||this.reinvestmentRate()!>10))||(this.taxRate()!==null&&(this.taxRate()!<0||this.taxRate()!>1))){this.notice.set('کد، عنوان و وجه نقد اولیه باید صریحاً وارد شوند؛ مقدار نامشخص صفر فرض نمی‌شود.');return;}
  this.saving.set(true);
  this.post<{id:string;code:string;title:string;version:number}>('/api/umi-mom/projects',{code:this.caseCode().trim(),title:this.caseTitle().trim(),currencyCode:this.currency(),horizonPeriods:this.horizon()!,discountRatePerPeriod:this.discountRate()!,cvarConfidence:this.cvarConfidence()!,openingAvailableCash:this.openingCash(),assumptionsJson:'{}',financeRatePerPeriod:this.financeRate(),reinvestmentRatePerPeriod:this.reinvestmentRate(),taxRate:this.taxRate()}).subscribe({next:p=>{this.saving.set(false);this.notice.set('پرونده '+p.code+' نسخه '+p.version+' در بانک مستقل ثبت شد.');this.caseCode.set('');this.caseTitle.set('');this.loadProjects();this.loadScenarios(p.id);},error:()=>{this.saving.set(false);this.notice.set('ثبت انجام نشد؛ اتصال API و اعتبار ورودی‌ها را بررسی کنید.');}});
 }
 createScenario():void{
  if(!this.selectedProjectId()||!this.scenarioCode().trim()||!this.scenarioName().trim()||this.scenarioProbability()===null||this.scenarioProbability()!<=0||this.scenarioProbability()!>1){this.notice.set('پرونده، کد، نام و احتمال معتبر سناریو را وارد کنید.');return;}
  this.post('/api/umi-mom/projects/'+this.selectedProjectId()+'/scenarios',{code:this.scenarioCode(),name:this.scenarioName(),probability:this.scenarioProbability()}).subscribe({next:()=>{this.notice.set('سناریو در بانک مستقل ثبت شد.');this.loadScenarios(this.selectedProjectId());},error:()=>this.notice.set('ثبت سناریو انجام نشد؛ کد تکراری یا اطلاعات نامعتبر است.')});
 }
  previewLoanSchedule():void{
   const principal=this.loanPrincipal(),rate=this.loanRatePerPeriod(),periods=this.loanPeriods(),grace=this.loanGracePeriods(),disbursement=this.loanDisbursementPeriod();
   this.loanApplied.set(false);this.loanApplyConfirmed.set(false);this.loanPreviewInputs.set(null);this.loanPreviewScenarioId.set("");
   if(!this.selectedScenarioId()||principal===null||principal<=0||periods===null||periods<1||periods>120||disbursement===null||disbursement<1||disbursement>periods||rate===null||rate<0||rate>10||grace===null||grace<0||grace>=periods-disbursement+1||!this.loanRepaymentMethod()||!this.loanGraceInterestMode()){
    this.notice.set('Complete all loan assumptions with valid values before preview.');return;
   }
   const project=this.projects().find(x=>x.id===this.selectedProjectId());
   if(project&&periods>project.horizonPeriods){this.notice.set('Loan tenor cannot exceed the selected project horizon.');return;}
   this.post<LoanSchedule>('/api/umi-mom/scenarios/'+this.selectedScenarioId()+'/loan-schedule/preview',{principal,ratePerPeriod:rate,totalPeriods:periods,disbursementPeriod:disbursement,gracePeriods:grace,repaymentMethod:this.loanRepaymentMethod(),graceInterestMode:this.loanGraceInterestMode(),roundingDigits:this.loanRoundingDigits()}).subscribe({
    next:r=>{this.loanSchedule.set(r);this.loanPreviewInputs.set(this.currentLoanScheduleInputs());this.loanPreviewScenarioId.set(this.selectedScenarioId());this.loanApplied.set(false);this.loanApplyConfirmed.set(false);this.notice.set('Loan schedule preview calculated. No scenario values were changed.');},
    error:()=>{this.loanSchedule.set(null);this.notice.set('Loan schedule preview failed. Review the loan assumptions and selected scenario.');}
   });
  }
  currentLoanScheduleInputs():LoanScheduleInputs|null{
   const principal=this.loanPrincipal(),rate=this.loanRatePerPeriod(),periods=this.loanPeriods(),grace=this.loanGracePeriods(),disbursement=this.loanDisbursementPeriod();
   this.loanApplied.set(false);this.loanApplyConfirmed.set(false);this.loanPreviewInputs.set(null);this.loanPreviewScenarioId.set("");
   if(principal===null||rate===null||periods===null||grace===null||disbursement===null||!this.loanRepaymentMethod()||!this.loanGraceInterestMode())return null;
   return {principal,ratePerPeriod:rate,totalPeriods:periods,disbursementPeriod:disbursement,gracePeriods:grace,repaymentMethod:this.loanRepaymentMethod(),graceInterestMode:this.loanGraceInterestMode(),roundingDigits:this.loanRoundingDigits()};
  }
  canApplyLoanSchedule():boolean{
   const inputs=this.currentLoanScheduleInputs();
   return !!inputs&&!!this.loanSchedule()&&this.loanApplyConfirmed()&&!this.loanApplying()&&!this.loanApplied()&&(this.authRoles().includes('Planner')||this.authRoles().includes('Admin'))&&this.loanPreviewScenarioId()===this.selectedScenarioId()&&JSON.stringify(inputs)===JSON.stringify(this.loanPreviewInputs())&&!(inputs.gracePeriods>0&&inputs.graceInterestMode==='Capitalize');
  }
  applyLoanSchedule():void{
   const inputs=this.currentLoanScheduleInputs();
   if(!inputs||!this.loanSchedule()||!this.selectedScenarioId()||this.loanPreviewScenarioId()!==this.selectedScenarioId()||JSON.stringify(inputs)!==JSON.stringify(this.loanPreviewInputs())){this.notice.set('Preview is outdated. Recalculate the schedule before applying.');return;}
   if(!this.authRoles().some(r=>r==='Planner'||r==='Admin')){this.notice.set('Only Planner or Admin can apply a financing schedule.');return;}
   if(!this.loanApplyConfirmed()){this.notice.set('Confirm that you reviewed the schedule and approve writing it to the scenario.');return;}
   if(inputs.gracePeriods>0&&inputs.graceInterestMode==='Capitalize'){this.notice.set('Capitalized grace is preview-only until accrued interest has a separate scenario field.');return;}
   this.loanApplying.set(true);
   this.post<LoanScheduleApplyResult>('/api/umi-mom/scenarios/'+this.selectedScenarioId()+'/loan-schedule/apply',{schedule:inputs}).subscribe({
    next:r=>{this.loanApplying.set(false);if(r.applied){this.loanApplied.set(true);this.notice.set('Approved loan schedule was applied to the scenario and recorded in the audit log.');this.loadScenarios(this.selectedProjectId());this.runEvaluation();}else{this.notice.set('Schedule was not applied: '+(r.error??'validation_failed'));}},
    error:e=>{this.loanApplying.set(false);const code=e?.error?.error??'apply_failed';this.notice.set('Schedule was not applied: '+code);}
   });
  }
  addPeriod():void{
  const required=[this.revenue(),this.variableCost(),this.fixedCost(),this.capex(),this.workingCapitalChange(),this.otherCashFlow()];
  if(!this.selectedScenarioId()||this.periodNumber()===null||this.periodNumber()!<1||required.some(x=>x===null)||required.slice(0,5).some(x=>(x??-1)<0)||(this.taxPaid()===null&&(this.taxRate()===null||this.depreciationExpense()===null||this.interestExpense()===null))||[this.taxPaid(),this.depreciationExpense(),this.debtDrawdown(),this.interestExpense(),this.principalRepayment(),this.maintenanceCapex(),this.salvageValue()].some(x=>x!==null&&x<0)||(this.maintenanceCapex()!==null&&this.capex()!==null&&this.maintenanceCapex()!>this.capex()!)){this.notice.set('سناریو و تمام محرک‌های مالی دوره باید صریحاً وارد شوند؛ مقدار خالی صفر فرض نمی‌شود.');return;}
  this.post('/api/umi-mom/scenarios/'+this.selectedScenarioId()+'/periods',{periodNumber:this.periodNumber()!,revenue:this.revenue(),variableOperatingCost:this.variableCost(),fixedOperatingCost:this.fixedCost(),capitalExpenditure:this.capex(),taxPaid:this.taxPaid(),depreciationExpense:this.depreciationExpense(),changeInWorkingCapital:this.workingCapitalChange(),otherNetCashFlow:this.otherCashFlow(),debtDrawdown:this.debtDrawdown(),interestExpense:this.interestExpense(),principalRepayment:this.principalRepayment(),maintenanceCapitalExpenditure:this.maintenanceCapex(),salvageValue:this.salvageValue()}).subscribe({next:()=>{this.notice.set('محرک‌های دوره ثبت شد.');this.loadScenarios(this.selectedProjectId());this.runEvaluation();},error:()=>this.notice.set('ثبت دوره انجام نشد؛ شماره تکراری یا اطلاعات خارج از محدوده است.')});
 }
 runEvaluation():void{if(!this.selectedProjectId())return;this.http.get<Evaluation>('/api/umi-mom/projects/'+this.selectedProjectId()+'/evaluation').subscribe({next:r=>{this.evaluation.set(r);this.notice.set('محاسبه امکان‌سنجی با داده‌های ثبت‌شده انجام شد.');},error:()=>{this.evaluation.set(null);this.notice.set('محاسبه فعلاً ممکن نیست؛ دوره‌های تمام سناریوها و مجموع احتمال‌ها را کنترل کنید.');}});}
 evaluateOrder():void{
  const values=[this.orderQuantity(),this.orderPrice(),this.orderVariableCost(),this.orderFixedCost(),this.orderOpportunityCost(),this.orderFinancingCost(),this.orderRiskLoss(),this.orderTargetProfit(),this.orderWorkingCapital(),this.orderAvailableLiquidity(),this.orderBottleneckHours(),this.orderBottleneckAvailable()];
  if(!this.orderCode().trim()||!this.orderTitle().trim()||!this.orderCurrency().trim()||values.some(v=>v===null)||values.some(v=>(v??-1)<0)||this.orderQuantity()===0||this.orderBottleneckHours()===0||this.orderCapacityFeasible()===null||this.orderDeliveryFeasible()===null||this.orderHardBlocker()===null){this.notice.set('تمام اطلاعات هزینه، مقدار، قیمت، نقدینگی، گلوگاه و گیت‌های تصمیم باید صریحاً تکمیل شوند.');return;}
  this.saving.set(true);
  this.post<OrderResult>('/api/umi-mom/orders',{code:this.orderCode(),title:this.orderTitle(),currencyCode:this.orderCurrency(),quantity:this.orderQuantity(),netUnitPrice:this.orderPrice(),variableUnitCost:this.orderVariableCost(),incrementalFixedCost:this.orderFixedCost(),opportunityCost:this.orderOpportunityCost(),financingCost:this.orderFinancingCost(),expectedRiskLoss:this.orderRiskLoss(),targetProfit:this.orderTargetProfit(),workingCapitalNeed:this.orderWorkingCapital(),availableLiquidity:this.orderAvailableLiquidity(),bottleneckHoursRequired:this.orderBottleneckHours(),bottleneckHoursAvailable:this.orderBottleneckAvailable(),capacityFeasible:this.orderCapacityFeasible(),deliveryFeasible:this.orderDeliveryFeasible(),hardBlocker:this.orderHardBlocker(),assumptionsJson:'{}'}).subscribe({next:r=>{this.orderResult.set(r);this.saving.set(false);this.notice.set('ارزیابی اقتصادی سفارش ثبت شد؛ پیشنهاد مدل نیازمند تصویب انسانی است.');},error:()=>{this.saving.set(false);this.notice.set('ثبت ارزیابی انجام نشد؛ داده‌ها یا اتصال API را بررسی کنید.');}});
 }
 addMarketSales():void{
  if(!this.marketProductCode().trim()||!this.marketSegment().trim()||!this.marketRegion().trim()||!this.marketUnit().trim()||this.marketPeriod()===null||this.marketPeriod()!<1||this.marketQuantity()===null||this.marketQuantity()!<0||this.marketCapacityConstrained()===null||this.marketQuality()===null||this.marketQuality()!<0||this.marketQuality()!>1||!this.marketSourceName().trim()||!this.marketSourceReference().trim()){this.notice.set('\u0647\u0645\u0647 \u0641\u06cc\u0644\u062f\u0647\u0627\u06cc \u062a\u0627\u0631\u06cc\u062e\u0686\u0647 \u0641\u0631\u0648\u0634 \u0628\u0627\u06cc\u062f \u0635\u0631\u06cc\u062d \u0648\u0645\u0639\u062a\u0628\u0631 \u0628\u0627\u0634\u0646\u062f.');return;}
  this.post('/api/umi-mom/market/sales-history',{productCode:this.marketProductCode(),marketSegment:this.marketSegment(),regionCode:this.marketRegion(),unitCode:this.marketUnit(),periodNumber:this.marketPeriod(),soldQuantity:this.marketQuantity(),capacityConstrained:this.marketCapacityConstrained(),dataQualityScore:this.marketQuality(),sourceName:this.marketSourceName(),sourceReference:this.marketSourceReference()}).subscribe({next:()=>this.notice.set('\u062f\u0627\u062f\u0647 \u062a\u0627\u0631\u06cc\u062e\u0686\u0647 \u0641\u0631\u0648\u0634 \u062b\u0628\u062a \u0634\u062f.'),error:()=>this.notice.set('\u062b\u0628\u062a \u062f\u0627\u062f\u0647 \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f\u061b \u062f\u0648\u0631\u0647 \u062a\u06a9\u0631\u0627\u0631\u06cc \u06cc\u0627 \u0645\u0642\u0627\u062f\u06cc\u0631 \u0646\u0627\u0645\u0639\u062a\u0628\u0631 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.')});
 }
 runMarketForecast():void{
  if(!this.marketProductCode().trim()||!this.marketSegment().trim()||!this.marketRegion().trim()||!this.marketUnit().trim()){this.notice.set('\u0627\u0628\u0639\u0627\u062f \u0645\u062d\u0635\u0648\u0644\u060c \u0628\u0627\u0632\u0627\u0631\u060c \u0645\u0646\u0637\u0642\u0647 \u0648 \u0648\u0627\u062d\u062f \u0631\u0627 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.');return;}
  this.post<any>('/api/umi-mom/market/forecasts',{productCode:this.marketProductCode(),marketSegment:this.marketSegment(),regionCode:this.marketRegion(),unitCode:this.marketUnit()}).subscribe({next:r=>{this.marketForecastResult.set(r);this.notice.set('\u067e\u06cc\u0634\u200c\u0628\u06cc\u0646\u06cc \u062a\u0642\u0627\u0636\u0627 \u0628\u0627 \u0622\u0632\u0645\u0648\u0646 \u063a\u0644\u0637\u0627\u0646 \u0631\u0648\u0646\u062f\u0647\u200c\u0627\u06cc \u0630\u062e\u06cc\u0631\u0647 \u0634\u062f.');},error:()=>{this.marketForecastResult.set(null);this.notice.set('\u062a\u0627\u0631\u06cc\u062e\u0686\u0647 \u06a9\u0627\u0641\u06cc\u060c \u067e\u06cc\u0648\u0633\u062a\u0647 \u0648 \u063a\u06cc\u0631\u0645\u062d\u062f\u0648\u062f \u0628\u0631\u0627\u06cc \u067e\u06cc\u0634\u200c\u0628\u06cc\u0646\u06cc \u0648\u062c\u0648\u062f \u0646\u062f\u0627\u0631\u062f.') }});
 }
 addMarketPrice():void{
  if(!this.priceProduct().trim()||!this.priceGrade().trim()||!this.priceGeography().trim()||!this.priceUnit().trim()||!/^\d{4}[/-]\d{1,2}[/-]\d{1,2}$/.test(this.priceDateJalali())||this.priceAmount()===null||this.priceAmount()!<0||!this.priceDelivery().trim()||!this.pricePayment().trim()||!this.priceSourceName().trim()||!this.priceSourceReference().trim()){this.notice.set('\u062a\u0645\u0627\u0645 \u0627\u0628\u0639\u0627\u062f \u0642\u06cc\u0645\u062a \u0648 \u062a\u0627\u0631\u06cc\u062e \u0634\u0645\u0633\u06cc \u0645\u0639\u062a\u0628\u0631 \u0631\u0627 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.');return;}
  this.post('/api/umi-mom/market/price-observations',{productCode:this.priceProduct(),gradeSpecification:this.priceGrade(),geographyCode:this.priceGeography(),currencyCode:this.priceCurrency(),unitCode:this.priceUnit(),observedOnJalali:this.priceDateJalali(),observedUnitPrice:this.priceAmount(),deliveryTerms:this.priceDelivery(),paymentTerms:this.pricePayment(),volumeQuantity:this.priceVolume(),sourceName:this.priceSourceName(),sourceReference:this.priceSourceReference()}).subscribe({next:()=>this.notice.set('\u0645\u0634\u0627\u0647\u062f\u0647 \u0642\u06cc\u0645\u062a \u0628\u0627 \u062a\u0627\u0631\u06cc\u062e \u0634\u0645\u0633\u06cc \u062b\u0628\u062a \u0634\u062f.'),error:()=>this.notice.set('\u062b\u0628\u062a \u0645\u0634\u0627\u0647\u062f\u0647 \u0642\u06cc\u0645\u062a \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f.')});
 }
 runPriceBenchmark():void{
  const values=[this.priceProduct(),this.priceGrade(),this.priceGeography(),this.priceCurrency(),this.priceUnit(),this.priceDelivery(),this.pricePayment()];
  if(values.some(x=>!x.trim())){this.notice.set('\u062a\u0645\u0627\u0645 \u0627\u0628\u0639\u0627\u062f \u0642\u0627\u0628\u0644\u200c\u0645\u0642\u0627\u06cc\u0633\u0647 \u0628\u0627\u06cc\u062f \u0645\u0634\u062e\u0635 \u0628\u0627\u0634\u0646\u062f.');return;}
  const keys=['productCode','gradeSpecification','geographyCode','currencyCode','unitCode','deliveryTerms','paymentTerms'];
  const query=keys.map((k,i)=>k+'='+encodeURIComponent(values[i])).join('&');
  this.http.get<any>('/api/umi-mom/market/price-benchmark?'+query).subscribe({next:r=>{this.priceBenchmark.set(r);this.notice.set('\u0645\u06cc\u0627\u0646\u0647 \u0642\u06cc\u0645\u062a \u0641\u0642\u0637 \u0627\u0632 \u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc \u0647\u0645\u0633\u0627\u0646 \u0645\u062d\u0627\u0633\u0628\u0647 \u0634\u062f.');},error:()=>{this.priceBenchmark.set(null);this.notice.set('\u0645\u0634\u0627\u0647\u062f\u0647 \u0642\u06cc\u0645\u062a \u0642\u0627\u0628\u0644\u200c\u0645\u0642\u0627\u06cc\u0633\u0647 \u0628\u0631\u0627\u06cc \u0627\u06cc\u0646 \u062a\u0631\u06a9\u06cc\u0628 \u0648\u062c\u0648\u062f \u0646\u062f\u0627\u0631\u062f.') }});
 } loadScheduleRuns():void{this.http.get<any[]>('/api/umi-mom/planning/schedules').pipe(catchError(()=>of([]))).subscribe(x=>this.scheduleRuns.set(x));}
 runSchedule():void{
  let payload:any;
  try{payload=JSON.parse(this.planningRequestJson());}catch{this.notice.set('\u0645\u062a\u0646 \u062f\u0631\u062e\u0648\u0627\u0633\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc JSON \u0645\u0639\u062a\u0628\u0631 \u0646\u06cc\u0633\u062a.');return;}
  if(!payload||typeof payload!=='object'||Array.isArray(payload)){this.notice.set('\u0633\u0627\u062e\u062a\u0627\u0631 \u062f\u0631\u062e\u0648\u0627\u0633\u062a \u0628\u0627\u06cc\u062f \u06cc\u06a9 \u0634\u06cc\u0621 JSON \u0628\u0627\u0634\u062f.');return;}
  this.saving.set(true);
  this.post<any>('/api/umi-mom/planning/schedules',payload).subscribe({next:r=>{this.scheduleResult.set(r.result);this.saving.set(false);this.notice.set('\u0628\u0631\u0646\u0627\u0645\u0647 \u062a\u0648\u0644\u06cc\u062f \u0628\u0627 \u0627\u0639\u062a\u0628\u0627\u0631\u0633\u0646\u062c\u06cc \u0645\u0633\u062a\u0642\u0644 \u062b\u0628\u062a \u0634\u062f\u061b \u0647\u0646\u0648\u0632 \u0647\u06cc\u0686 \u062f\u0633\u062a\u0648\u0631 \u0627\u062c\u0631\u0627\u06cc\u06cc \u0635\u0627\u062f\u0631 \u0646\u0634\u062f\u0647 \u0627\u0633\u062a.');this.loadScheduleRuns();},error:()=>{this.saving.set(false);this.notice.set('\u062d\u0644\u0627\u0644 \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632 \u0645\u062a\u0635\u0644 \u0646\u06cc\u0633\u062a \u06cc\u0627 \u0648\u0631\u0648\u062f\u06cc \u0646\u0627\u0645\u0639\u062a\u0628\u0631/\u0646\u0627\u0634\u062f\u0646\u06cc \u0627\u0633\u062a.');}});
 } scoreOpportunity():void{
  if(!this.oppCode().trim()||!this.oppTitle().trim()||!this.oppProduct().trim()||!this.oppSegment().trim()||!this.oppRegion().trim()||!this.oppUnit().trim()||!this.oppCurrency().trim()){this.notice.set('\u0634\u0646\u0627\u0633\u0647\u060c \u0645\u062d\u0635\u0648\u0644\u060c \u0628\u0627\u0632\u0627\u0631\u060c \u0645\u0646\u0637\u0642\u0647\u060c \u0648\u0627\u062d\u062f \u0648 \u0627\u0631\u0632 \u0641\u0631\u0635\u062a \u0631\u0627 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.');return;}
  if(this.oppCalibrationStatus()==='VALIDATED'&&(this.oppWinProbability()===null||this.oppHorizonDays()===null||!this.oppModelVersion().trim())){this.notice.set('\u0627\u062d\u062a\u0645\u0627\u0644 \u0628\u0631\u062f \u0641\u0642\u0637 \u0628\u0627 \u0645\u062f\u0644 \u06a9\u0627\u0644\u06cc\u0628\u0631\u0647\u200c\u0634\u062f\u0647\u060c \u0627\u0641\u0642 \u0648 \u0646\u0633\u062e\u0647 \u0645\u062f\u0644 \u0642\u0627\u0628\u0644 \u0627\u0633\u062a.');return;}
  this.saving.set(true);
  const payload={code:this.oppCode(),title:this.oppTitle(),productCode:this.oppProduct(),marketSegment:this.oppSegment(),regionCode:this.oppRegion(),unitCode:this.oppUnit(),currencyCode:this.oppCurrency(),expectedQuantity:this.oppQuantity(),expectedNetUnitPrice:this.oppPrice(),variableUnitCost:this.oppVariableCost(),incrementalCostIfWon:this.oppIncrementalCost(),acquisitionCost:this.oppAcquisitionCost(),winProbability:this.oppCalibrationStatus()==='VALIDATED'?this.oppWinProbability():null,winProbabilityHorizonDays:this.oppCalibrationStatus()==='VALIDATED'?this.oppHorizonDays():null,probabilityCalibrationStatus:this.oppCalibrationStatus(),probabilityModelVersion:this.oppCalibrationStatus()==='VALIDATED'?this.oppModelVersion():null,capacityStatus:this.oppCapacityStatus(),riskScore:this.oppRisk(),urgencyScore:this.oppUrgency(),dataQualityScore:this.oppDataQuality(),hardBlocker:this.oppHardBlocker()};
  this.post<{id:string;code:string;version:number}>('/api/umi-mom/market/opportunities',payload).subscribe({next:o=>this.post<any>('/api/umi-mom/market/opportunities/'+o.id+'/score',{}).subscribe({next:r=>{this.opportunityScore.set(r);this.saving.set(false);this.notice.set('\u0646\u0633\u062e\u0647 \u0627\u0645\u062a\u06cc\u0627\u0632\u062f\u0647\u06cc \u0641\u0631\u0635\u062a \u062b\u0628\u062a \u0634\u062f\u061b \u0627\u0645\u062a\u06cc\u0627\u0632 APS \u0628\u0647 \u062f\u0644\u06cc\u0644 \u0646\u0628\u0648\u062f \u0648\u0632\u0646 \u0645\u0635\u0648\u0628 \u0645\u062d\u0627\u0633\u0628\u0647 \u0646\u0634\u062f.');},error:()=>{this.saving.set(false);this.notice.set('\u0627\u0645\u062a\u06cc\u0627\u0632\u062f\u0647\u06cc \u0641\u0631\u0635\u062a \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f.')}}),error:()=>{this.saving.set(false);this.notice.set('\u062b\u0628\u062a \u0641\u0631\u0635\u062a \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f.')}});
 } loadConnectors():void{this.http.get<any[]>('/api/umi-mom/connectors').pipe(catchError(()=>of([]))).subscribe(x=>{this.connectorProfiles.set(x);if(this.connectorProfileId()===null&&x.length>0)this.connectorProfileId.set(x[0].id);if(this.connectorProfileId()!==null)this.loadConnectorSnapshots();});}
 saveConnectorProfile():void{
  if(!this.connectorName().trim()||!this.connectorServer().trim()||!this.connectorDatabase().trim()||!this.connectorSchema().trim()||!/^UMIMOM_CONNECTOR_[A-Z0-9_]{1,70}$/.test(this.connectorSecretRef())){this.notice.set('\u0646\u0627\u0645\u060c \u0633\u0631\u0648\u0631\u060c \u067e\u0627\u06cc\u06af\u0627\u0647 \u062f\u0627\u062f\u0647\u060c Schema \u0648 \u0645\u0631\u062c\u0639 \u0627\u0645\u0646 \u0631\u0645\u0632 \u0631\u0627 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.');return;}
  try{const parsed=JSON.parse(this.connectorAllowedObjectsJson());if(!Array.isArray(parsed)||parsed.length===0)throw new Error();}catch{this.notice.set('\u0641\u0647\u0631\u0633\u062a \u062c\u062f\u0648\u0644\u200c\u0647\u0627 \u0648 \u0633\u062a\u0648\u0646\u200c\u0647\u0627\u06cc \u0645\u062c\u0627\u0632 JSON \u0645\u0639\u062a\u0628\u0631 \u0646\u06cc\u0633\u062a.');return;}
  this.post<any>('/api/umi-mom/connectors',{name:this.connectorName(),provider:'SQLSERVER',serverName:this.connectorServer(),databaseName:this.connectorDatabase(),defaultSchema:this.connectorSchema(),secretReference:this.connectorSecretRef(),allowedObjectsJson:this.connectorAllowedObjectsJson()}).subscribe({next:r=>{this.connectorProfileId.set(r.id);this.notice.set('\u067e\u0631\u0648\u0641\u0627\u06cc\u0644 \u0645\u0646\u0628\u0639 \u062f\u0627\u062f\u0647 \u062b\u0628\u062a \u0634\u062f\u061b \u0647\u06cc\u0686 \u0631\u0645\u0632\u06cc \u062f\u0631 \u067e\u0627\u06cc\u06af\u0627\u0647 \u062f\u0627\u062f\u0647 \u0646\u06af\u0647\u062f\u0627\u0631\u06cc \u0646\u0645\u06cc\u200c\u0634\u0648\u062f.');this.loadConnectors();},error:()=>this.notice.set('\u062b\u0628\u062a \u067e\u0631\u0648\u0641\u0627\u06cc\u0644 \u0645\u0646\u0628\u0639 \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f.')});
 }
 testConnector():void{const id=this.connectorProfileId();if(id===null){this.notice.set('\u0627\u0628\u062a\u062f\u0627 \u0645\u0646\u0628\u0639 \u062f\u0627\u062f\u0647 \u0631\u0627 \u0627\u0646\u062a\u062e\u0627\u0628 \u06a9\u0646\u06cc\u062f.');return;}this.post<any>('/api/umi-mom/connectors/'+id+'/test',{}).subscribe({next:r=>{this.connectorTestResult.set(r);this.notice.set('\u0627\u062a\u0635\u0627\u0644 \u0645\u0648\u0641\u0642 \u0627\u0633\u062a\u061b \u062f\u0633\u062a\u0631\u0633\u06cc \u0646\u0648\u0634\u062a\u0646 \u0628\u0631\u0631\u0633\u06cc \u0648 \u0631\u062f \u0634\u062f.');},error:()=>{this.connectorTestResult.set(null);this.notice.set('\u0627\u062a\u0635\u0627\u0644 \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f\u061b \u0631\u0645\u0632\u0645\u0631\u062c\u0639\u060c \u0645\u0633\u06cc\u0631 \u0634\u0628\u06a9\u0647 \u0648 \u062f\u0633\u062a\u0631\u0633\u06cc SELECT \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.') }});}
 loadConnectorSnapshots():void{const id=this.connectorProfileId();if(id===null)return;this.http.get<any[]>('/api/umi-mom/connectors/'+id+'/snapshots').pipe(catchError(()=>of([]))).subscribe(x=>this.connectorSnapshots.set(x));}
 importConnectorData():void{
  const id=this.connectorProfileId();if(id===null||!this.connectorImportSchema().trim()||!this.connectorImportTable().trim()){this.notice.set('\u0645\u0646\u0628\u0639\u060c Schema \u0648 \u062c\u062f\u0648\u0644 \u0631\u0627 \u0645\u0634\u062e\u0635 \u06a9\u0646\u06cc\u062f.');return;}
  let columns:string[];try{columns=JSON.parse(this.connectorImportColumnsJson());if(!Array.isArray(columns)||columns.length===0||columns.some(x=>typeof x!=='string'))throw new Error();}catch{this.notice.set('\u0641\u0647\u0631\u0633\u062a \u0633\u062a\u0648\u0646\u200c\u0647\u0627 \u0628\u0627\u06cc\u062f \u0622\u0631\u0627\u06cc\u0647 JSON \u0645\u0639\u062a\u0628\u0631 \u0628\u0627\u0634\u062f.');return;}
  this.post<any>('/api/umi-mom/connectors/'+id+'/import',{schema:this.connectorImportSchema(),table:this.connectorImportTable(),columns,rowLimit:this.connectorRowLimit()}).subscribe({next:r=>{this.notice.set('\u0627\u0633\u0646\u067e\u200c\u0634\u0627\u062a \u0645\u0646\u0628\u0639 \u0628\u0627 \u062d\u0642 \u062e\u0648\u0627\u0646\u062f\u0646 \u0648 \u0647\u0634 \u0645\u0646\u0628\u0639 \u062b\u0628\u062a \u0634\u062f.');this.loadConnectorSnapshots();},error:()=>this.notice.set('\u0648\u0627\u0631\u062f\u0633\u0627\u0632\u06cc \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f\u061b \u062c\u062f\u0648\u0644/\u0633\u062a\u0648\u0646 \u0628\u0627\u06cc\u062f \u062f\u0631 Allowlist \u0628\u0627\u0634\u062f.')});
 }
  viewConnectorSnapshot(snapshotId:string):void{
    const id=this.connectorProfileId();
    if(id===null)return;
    this.http.get<any>('/api/umi-mom/connectors/'+id+'/snapshots/'+snapshotId).subscribe({
      next:r=>this.connectorSnapshotRows.set(r),
      error:()=>this.notice.set('Snapshot retrieval failed.')
    });
  }
}
