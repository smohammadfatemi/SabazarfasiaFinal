import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { catchError, firstValueFrom, of } from 'rxjs';
type Workspace='overview'|'market'|'feasibility'|'order-evaluation'|'engineering'|'production'|'planning'|'execution'|'quality'|'quality-management'|'maintenance'|'ergonomics'|'finance'|'optimization'|'logistics'|'data'|'governance'|'guide';
type PlanningMachine={id:string;windows:{start:number|null;end:number|null}[]};
type PlanningOperation={id:string;machineDurations:Record<string,number|null>;labor:number|null;energy:number|null;release:number|null};
type Health={status:string;product:string;storageMode:string;version:string};
type LoanScheduleInputs={principal:number;ratePerPeriod:number;totalPeriods:number;disbursementPeriod:number;gracePeriods:number;repaymentMethod:string;graceInterestMode:string;roundingDigits:number};
type LoanScheduleApplyResult={applied:boolean;error:string|null;periodIds:string[];schedule:LoanSchedule|null};
type LoanSchedule={originalPrincipal:number;totalInterestAccrued:number;totalInterestPaid:number;totalPrincipalPaid:number;totalPayments:number;closingBalance:number;rows:{periodNumber:number;openingBalance:number;drawdown:number;interestAccrued:number;interestPaid:number;principalPaid:number;totalPayment:number;capitalizedInterest:number;closingBalance:number}[]};
type ProjectSummary={id:string;code:string;title:string;currencyCode:string;version:number;horizonPeriods:number;createdAtUtc:string};
type ScenarioSummary={id:string;code:string;name:string;probability:number;periodCount:number};
type Evaluation={isComplete:boolean;missingInputs:string[];expectedNpv:number|null;probabilityOfLoss:number|null;expectedLoss:number|null;cvarLoss:number|null;worstCaseNpv:number|null;bestCaseNpv:number|null;scenarios:{code:string;probability:number;npv:number;peakCashDeficit:number;irr:number|null;mirr:number|null;paybackPeriod:number|null;discountedPaybackPeriod:number|null;profitabilityIndex:number|null;minimumDscr:number|null;equityIrr:number|null;financingMetricsComplete:boolean;taxTrace:{periodNumber:number;taxPaid:number;equityTaxPaid:number|null;taxRate:number|null;taxableIncome:number|null;equityTaxableIncome:number|null;method:string}[]}[]};
type OrderResult={id:string;code:string;version:number;currencyCode:string;contributionMarginPerUnit:number;totalContribution:number;relevantCostTotal:number;expectedOrderProfit:number;breakEvenQuantity:number|null;marginOfSafetyQuantity:number|null;marginOfSafetyPercent:number|null;minimumEconomicUnitPrice:number;contributionPerBottleneckHour:number;workingCapitalNeed:number;availableLiquidity:number;liquidityFeasible:boolean;recommendedDecision:string;decisionReasons:string[];approvalStatus:string;requiresHumanApproval:boolean;modelVersion:string};
type EngineeringItemSummary={id:string;projectId:string;code:string;name:string;itemType:string;unitCode:string;specification:string;isActive:boolean};
type EngineeringBomLineSummary={id:string;componentItemId:string;componentCode:string;componentName:string;quantityPerOutput:number;scrapAllowancePercent:number;sequence:number};
type EngineeringBomSummary={id:string;projectId:string;productItemId:string;productCode:string;productName:string;version:string;outputQuantity:number;effectiveFromJalali:string;status:string;createdAtUtc:string;approvedAtUtc:string|null;lines:EngineeringBomLineSummary[]};
type EngineeringExplosionResult={bomId:string;bomVersion:string;productItemId:string;productCode:string;outputQuantity:number;effectiveOnJalali:string;requirements:{itemId:string;code:string;name:string;unitCode:string;requiredQuantity:number}[]};
type WorkCenterSummary={id:string;projectId:string;code:string;name:string;availableMinutesPerShift:number;shiftsPerDay:number;efficiencyPercent:number;isActive:boolean};
type RoutingSummary={id:string;projectId:string;productItemId:string;productCode:string;productName:string;workCenterId:string;workCenterCode:string;workCenterName:string;sequence:number;operationCode:string;operationName:string;setupMinutes:number;runMinutesPerUnit:number;effectiveFromJalali:string;effectiveToJalali:string|null;isActive:boolean};
type CapacityCheckResult={productItemId:string;code:string;name:string;outputQuantity:number;planningDays:number;effectiveOnJalali:string;isFeasible:boolean;bottleneckWorkCenter:{workCenterId:string;workCenterCode:string;workCenterName:string;requiredMinutes:number;availableInHorizonMinutes:number;requiredDays:number;shortfallMinutes:number};workCenters:{workCenterId:string;workCenterCode:string;workCenterName:string;operationSequences:number[];requiredMinutes:number;dailyAvailableMinutes:number;availableInHorizonMinutes:number;requiredDays:number;shortfallMinutes:number}[];operations:{sequence:number;operationCode:string;operationName:string;workCenterId:string;workCenterCode:string;workCenterName:string;requiredMinutes:number}[]};
type InventoryLotSummary={id:string;projectId:string;itemId:string;itemCode:string;itemName:string;lotCode:string;warehouseCode:string;onHandQuantity:number;reservedQuantity:number;availableQuantity:number;unitCost:number;receivedOnJalali:string;expiresOnJalali:string|null;qualityStatus:string};
type InventoryMovementSummary={id:string;movementType:string;quantity:number|null;occurredOnJalali:string;referenceCode:string;notes:string};
type MrpNetRequirement={itemId:string;code:string;name:string;unitCode:string;grossRequirement:number;availableReleasedQuantity:number;netShortage:number;suggestedPurchaseQuantity:number;eligibleLots:{id:string;lotCode:string;warehouseCode:string;availableQuantity:number;receivedOnJalali:string;expiresOnJalali:string|null}[]};
type MrpNetResult={productItemId:string;code:string;name:string;bomId:string;bomVersion:string;outputQuantity:number;effectiveOnJalali:string;isMaterialFeasible:boolean;totalShortageLines:number;requirements:MrpNetRequirement[]};
@Component({selector:'umi-root',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./app.component.html',styleUrl:'./app.component.css'})
export class AppComponent implements OnInit{
 private readonly http=inject(HttpClient);
 get printTimestamp():string{return new Intl.DateTimeFormat('fa-IR-u-ca-persian',{dateStyle:'long',timeStyle:'short'}).format(new Date());} readonly active=signal<Workspace>('overview'); readonly apiOnline=signal(false); readonly csrfToken=signal("");
 readonly modeSelected=signal(false); readonly dataMode=signal<string>("independent"); readonly authReady=signal(false); readonly authenticated=signal(false); readonly portalMode=signal(false); readonly hostedInPortal=typeof window!=="undefined"&&window.location.pathname.toUpperCase().startsWith("/UMIMOM"); readonly authUserName=signal('');
 readonly authPassword=signal(''); readonly authRoles=signal<string[]>([]); readonly authError=signal('');
 readonly health=signal<Health|null>(null); readonly organizationSnapshot=signal<any|null>(null); readonly snapshotLoading=signal(false); readonly organizationSummary=computed(()=>{const x=this.organizationSnapshot();return {totalRows:x?.totalRows??0,tableCount:x?.tableCount??0,assets:x?.counts?.["نگهداری.دارایی‌ها"]??0,items:x?.counts?.["انبار.کالاها"]??0};}); readonly snapshotCoverage=computed(()=>{const c=this.organizationSnapshot()?.counts??{};const groups=[{name:"فروش",keys:["بازار.مشتریان","فروش.پیش‌فاکتورها","فروش.سفارش‌ها"]},{name:"تأمین",keys:["تأمین.درخواست‌های_خرید","تأمین.سفارش‌های_خرید","تأمین.رسیدهای_کالا"]},{name:"انبار",keys:["انبار.کالاها","انبار.بچ‌ها","انبار.گردش_کالا"]},{name:"تولید",keys:["تولید.ساختار_مواد","تولید.دستورهای_تولید","تولید.خروجی_تولید","تولید.مصرف_مواد"]},{name:"برنامه‌ریزی",keys:["برنامه‌ریزی.اجرای_برنامه","برنامه‌ریزی.نیاز_مواد"]},{name:"نگهداری",keys:["نگهداری.دارایی‌ها","نگهداری.دستورکارها","نگهداری.رویدادهای_توقف"]},{name:"مالی",keys:["مالی.اسناد_حسابداری","مالی.اقلام_اسناد_حسابداری","مالی.حساب‌ها"]},{name:"پروژه",keys:["پروژه.پروژه‌ها","پروژه.فعالیت‌ها"]}];const rows=groups.map(g=>({name:g.name,count:g.keys.reduce((n,k)=>n+(c[k]??0),0)}));const total=rows.reduce((n,x)=>n+x.count,0);return rows.map(x=>({...x,percent:total?Math.max(3,Math.round(x.count/total*100)):0})).filter(x=>x.count>0);});
 readonly projects=signal<ProjectSummary[]>([]); readonly scenarios=signal<ScenarioSummary[]>([]); readonly evaluation=signal<Evaluation|null>(null);
 readonly orderResult=signal<OrderResult|null>(null); readonly saving=signal(false);
 readonly engineeringItems=signal<EngineeringItemSummary[]>([]);
 readonly engineeringBoms=signal<EngineeringBomSummary[]>([]);
 readonly engineeringItemCode=signal(''); readonly engineeringItemName=signal('');
 readonly engineeringItemType=signal('RawMaterial'); readonly engineeringItemUnit=signal('KG'); readonly engineeringItemSpecification=signal('');
 readonly engineeringBomProductItemId=signal(''); readonly engineeringBomVersion=signal('V1');
 readonly engineeringBomOutputQuantity=signal<number|null>(1); readonly engineeringBomEffectiveFrom=signal('');
 readonly engineeringSelectedBomId=signal(''); readonly engineeringComponentItemId=signal('');
 readonly engineeringComponentQuantity=signal<number|null>(null); readonly engineeringComponentScrap=signal<number|null>(0);
 readonly engineeringExplosionOutputQuantity=signal<number|null>(1); readonly engineeringExplosionResult=signal<EngineeringExplosionResult|null>(null);
 readonly canCalculateEngineeringExplosion=computed(()=>{const q=this.engineeringExplosionOutputQuantity();return q!==null&&q>0;});
 readonly productionWorkCenters=signal<WorkCenterSummary[]>([]); readonly productionRoutings=signal<RoutingSummary[]>([]);
 readonly productionWorkCenterCode=signal(''); readonly productionWorkCenterName=signal('');
 readonly productionMinutesPerShift=signal<number|null>(480); readonly productionShiftsPerDay=signal<number|null>(1); readonly productionEfficiency=signal<number|null>(85);
 readonly productionProductItemId=signal(''); readonly productionRoutingWorkCenterId=signal('');
 readonly productionRoutingSequence=signal<number|null>(1); readonly productionOperationCode=signal(''); readonly productionOperationName=signal('');
 readonly productionSetupMinutes=signal<number|null>(0); readonly productionRunMinutes=signal<number|null>(1);
 readonly productionRoutingEffectiveFrom=signal(''); readonly productionRoutingEffectiveTo=signal('');
 readonly productionCapacityOutput=signal<number|null>(1); readonly productionCapacityDays=signal<number|null>(5);
 readonly productionCapacityDate=signal(''); readonly productionCapacityResult=signal<CapacityCheckResult|null>(null);
 readonly productionMetrics=computed(()=>({centers:this.productionWorkCenters().length,activeCenters:this.productionWorkCenters().filter(x=>x.isActive).length,routings:this.productionRoutings().length,activeRoutings:this.productionRoutings().filter(x=>x.isActive).length}));
 readonly inventoryLots=signal<InventoryLotSummary[]>([]); readonly inventoryMovements=signal<InventoryMovementSummary[]>([]);
 readonly inventorySelectedLotId=signal(''); readonly inventoryReceiptItemId=signal('');
 readonly inventoryLotCode=signal(''); readonly inventoryWarehouseCode=signal('MAIN');
 readonly inventoryReceiptQuantity=signal<number|null>(null); readonly inventoryUnitCost=signal<number|null>(0);
 readonly inventoryReceivedOn=signal(''); readonly inventoryExpiresOn=signal('');
 readonly inventoryQualityReference=signal('');
 readonly mrpProductItemId=signal(''); readonly mrpOutputQuantity=signal<number|null>(1);
 readonly mrpEffectiveOn=signal(''); readonly mrpNetResult=signal<MrpNetResult|null>(null);
 readonly logisticsMetrics=computed(()=>({lots:this.inventoryLots().length,quarantine:this.inventoryLots().filter(x=>x.qualityStatus==='QUARANTINE').length,released:this.inventoryLots().filter(x=>x.qualityStatus==='RELEASED').length,availableLots:this.inventoryLots().filter(x=>x.qualityStatus==='RELEASED'&&x.availableQuantity>0).length}));
 readonly selectedEngineeringBom=computed(()=>this.engineeringBoms().find(x=>x.id===this.engineeringSelectedBomId())??null);
 readonly canApproveEngineeringBom=computed(()=>this.authRoles().includes('Admin')||this.authRoles().includes('Planner'));
 readonly engineeringMetrics=computed(()=>{const items=this.engineeringItems(),boms=this.engineeringBoms();return {items:items.length,boms:boms.length,approved:boms.filter(x=>x.status==='APPROVED').length,components:boms.reduce((n,x)=>n+x.lines.length,0)};});
 readonly selectedProjectId=signal(''); readonly selectedScenarioId=signal('');
 readonly notice=signal('محیط مستقل آماده پیکربندی است.'); readonly caseCode=signal(''); readonly caseTitle=signal('');
 readonly currency=signal('IRR'); readonly horizon=signal<number|null>(null); readonly discountRate=signal<number|null>(null);
 readonly openingCash=signal<number|null>(null); readonly cvarConfidence=signal<number|null>(null); readonly financeRate=signal<number|null>(null); readonly reinvestmentRate=signal<number|null>(null); readonly taxRate=signal<number|null>(null);
 readonly scenarioCode=signal('BASE'); readonly scenarioName=signal('سناریوی مبنا'); readonly scenarioProbability=signal<number|null>(1);
 readonly loanPrincipal=signal<number|null>(null); readonly loanDisbursementPeriod=signal<number|null>(null); readonly loanRatePerPeriod=signal<number|null>(null); readonly loanPeriods=signal<number|null>(null); readonly loanGracePeriods=signal<number|null>(null); readonly loanRepaymentMethod=signal(''); readonly loanGraceInterestMode=signal(''); readonly loanRoundingDigits=signal(4); readonly loanSchedule=signal<LoanSchedule|null>(null); readonly loanPreviewInputs=signal<LoanScheduleInputs|null>(null); readonly loanPreviewScenarioId=signal(""); readonly loanApplying=signal(false); readonly loanApplied=signal(false); readonly loanApplyConfirmed=signal(false);
  readonly periodNumber=signal<number|null>(null); readonly revenue=signal<number|null>(null); readonly variableCost=signal<number|null>(null);
 readonly fixedCost=signal<number|null>(null); readonly capex=signal<number|null>(null); readonly taxPaid=signal<number|null>(null); readonly depreciationExpense=signal<number|null>(null);
 readonly workingCapitalChange=signal<number|null>(null); readonly otherCashFlow=signal<number|null>(null);
 readonly debtDrawdown=signal<number|null>(null); readonly interestExpense=signal<number|null>(null); readonly principalRepayment=signal<number|null>(null); readonly maintenanceCapex=signal<number|null>(null); readonly salvageValue=signal<number|null>(null);
 readonly orderCode=signal(''); readonly orderTitle=signal(''); readonly orderCurrency=signal('IRR');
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
 readonly priceProduct=signal(''); readonly priceGrade=signal(''); readonly priceGeography=signal(''); readonly priceCurrency=signal('IRR');
 readonly priceUnit=signal(''); readonly priceDateJalali=signal(''); readonly priceAmount=signal<number|null>(null);
 readonly priceDelivery=signal(''); readonly pricePayment=signal(''); readonly priceVolume=signal<number|null>(null);
 readonly priceSourceName=signal(''); readonly priceSourceReference=signal('');
 readonly priceBenchmark=signal<{medianUnitPrice:number;observationCount:number;currencyCode:string;unitCode:string;firstObservedOnJalali:string;lastObservedOnJalali:string}|null>(null);
 readonly planningRequestJson=signal(''); readonly planJobId=signal(''); readonly planDuePeriod=signal<number|null>(null); readonly planTimeHorizon=signal<number|null>(null); readonly planLaborCapacity=signal<number|null>(null); readonly planEnergyCapacity=signal<number|null>(null); readonly planTimeLimit=signal(30); readonly planningMachines=signal<PlanningMachine[]>([]); readonly planningOperations=signal<PlanningOperation[]>([]); readonly scheduleResult=signal<{status:string;makespan:number;schedule:{job_id:string;operation_id:string;machine:string;start_period:number;finish_period:number;duration:number}[];validation:{passed:boolean;errors:string[]};requires_human_approval:boolean;execution_permit_required:boolean;dispatch_issued:boolean}|null>(null);
 readonly scheduleRuns=signal<{id:string;status:string;objective:string;makespan:number;validationPassed:boolean;requiresHumanApproval:boolean;inputSnapshotHash:string}[]>([]);
 readonly oppCode=signal(''); readonly oppTitle=signal(''); readonly oppProduct=signal(''); readonly oppSegment=signal('');
 readonly oppRegion=signal(''); readonly oppUnit=signal(''); readonly oppCurrency=signal('IRR');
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

  readonly connectorImportTargetKey=signal('');
  readonly connectorTargetGroups:{label:string;options:{key:string;label:string}[]}[]=[
   {label:'بازار و فروش',options:[
    {key:'بازار.مشتریان',label:'مشتریان'},
    {key:'بازار.فرصت‌های_فروش',label:'فرصت‌های فروش'},
    {key:'بازار.فعالیت‌های_مشتری',label:'فعالیت‌های مشتری'},
    {key:'فروش.پیش‌فاکتورها',label:'پیش‌فاکتورها'},
    {key:'فروش.اقلام_پیش‌فاکتور',label:'اقلام پیش‌فاکتور'},
    {key:'فروش.سفارش‌ها',label:'سفارش‌های فروش'},
    {key:'فروش.اقلام_سفارش',label:'اقلام سفارش فروش'}
   ]},
   {label:'تأمین و انبار',options:[
    {key:'تأمین.تأمین‌کنندگان',label:'تأمین‌کنندگان'},
    {key:'تأمین.درخواست‌های_خرید',label:'درخواست‌های خرید'},
    {key:'تأمین.اقلام_درخواست_خرید',label:'اقلام درخواست خرید'},
    {key:'تأمین.سفارش‌های_خرید',label:'سفارش‌های خرید'},
    {key:'تأمین.اقلام_سفارش_خرید',label:'اقلام سفارش خرید'},
    {key:'تأمین.رسیدهای_کالا',label:'رسیدهای کالا'},
    {key:'تأمین.اقلام_رسید_کالا',label:'اقلام رسید کالا'},
    {key:'انبار.کالاها',label:'کالاها'},
    {key:'انبار.مکان‌ها',label:'مکان‌های انبار'},
    {key:'انبار.بچ‌ها',label:'بچ‌ها و سری ساخت'},
    {key:'انبار.گردش_کالا',label:'گردش کالا'}
   ]},
   {label:'مهندسی و تولید',options:[
    {key:'تولید.ساختار_مواد',label:'ساختار مواد محصول'},
    {key:'تولید.اقلام_ساختار_مواد',label:'اجزای ساختار مواد'},
    {key:'تولید.دستورهای_تولید',label:'دستورهای تولید'},
    {key:'تولید.مصرف_مواد',label:'مصرف مواد'},
    {key:'تولید.رزرو_مواد',label:'رزرو مواد'},
    {key:'تولید.عملیات_ثبت‌شده',label:'عملیات ثبت‌شده'},
    {key:'تولید.خروجی_تولید',label:'خروجی تولید'},
    {key:'تولید.هزینه‌های_واقعی',label:'هزینه‌های واقعی تولید'},
    {key:'تولید.تصاویر_بهای_تمام‌شده',label:'تصاویر بهای تمام‌شده'},
    {key:'تولید.اقلام_بهای_تمام‌شده',label:'اقلام بهای تمام‌شده'}
   ]},
   {label:'برنامه‌ریزی تولید',options:[
    {key:'برنامه‌ریزی.تقاضای_تولید',label:'تقاضای تولید'},
    {key:'برنامه‌ریزی.اجرای_برنامه',label:'اجرای برنامه'},
    {key:'برنامه‌ریزی.اقلام_برنامه',label:'اقلام برنامه'},
    {key:'برنامه‌ریزی.نیاز_مواد',label:'نیاز مواد'},
    {key:'برنامه‌ریزی.مراکز_کاری',label:'مراکز کاری'},
    {key:'برنامه‌ریزی.مسیر_عملیات',label:'مسیر عملیات'},
    {key:'برنامه‌ریزی.بار_ظرفیت',label:'بار ظرفیت'},
    {key:'برنامه‌ریزی.تقویم_کاری',label:'تقویم کاری'}
   ]},
   {label:'نگهداری و تعمیرات',options:[
    {key:'نگهداری.دارایی‌ها',label:'دارایی‌ها'},
    {key:'نگهداری.برنامه‌های_پیشگیرانه',label:'برنامه‌های پیشگیرانه'},
    {key:'نگهداری.دستورکارها',label:'دستورکارهای تعمیراتی'},
    {key:'نگهداری.قطعات_مصرفی',label:'قطعات مصرفی'},
    {key:'نگهداری.کارکرد_تعمیرات',label:'کارکرد تعمیرات'},
    {key:'نگهداری.رویدادهای_توقف',label:'رویدادهای توقف'},
    {key:'نگهداری.شاخص‌های_قابلیت_اطمینان',label:'شاخص‌های قابلیت اطمینان'},
    {key:'نگهداری.تحلیل_علت_ریشه‌ای',label:'تحلیل علت ریشه‌ای'},
    {key:'نگهداری.اقدامات_اصلاحی',label:'اقدامات اصلاحی'},
    {key:'نگهداری.تأیید_بازگشت_به_سرویس',label:'تأیید بازگشت به سرویس'}
   ]},
   {label:'مالی و هزینه‌یابی',options:[
    {key:'مالی.دوره‌های_مالی',label:'دوره‌های مالی'},
    {key:'مالی.حساب‌ها',label:'حساب‌ها'},
    {key:'مالی.حساب‌های_تفصیلی',label:'حساب‌های تفصیلی'},
    {key:'مالی.مراکز_هزینه',label:'مراکز هزینه'},
    {key:'مالی.اسناد_حسابداری',label:'اسناد حسابداری'},
    {key:'مالی.اقلام_اسناد_حسابداری',label:'اقلام اسناد حسابداری'},
    {key:'مالی.بودجه‌ها',label:'بودجه‌ها'},
    {key:'مالی.اقلام_بودجه',label:'اقلام بودجه'},
    {key:'مالی.دارایی‌های_ثابت',label:'دارایی‌های ثابت'},
    {key:'مالی.نرخ‌های_ارز',label:'نرخ‌های ارز'},
    {key:'مالی.تراکنش‌های_صندوق',label:'تراکنش‌های صندوق'},
    {key:'مالی.نرخ‌های_هزینه_ساخت',label:'نرخ‌های هزینه ساخت'},
    {key:'مالی.سیاست‌های_هزینه‌یابی',label:'سیاست‌های هزینه‌یابی'}
   ]},
   {label:'مدیریت پروژه',options:[
    {key:'پروژه.پروژه‌ها',label:'پروژه‌ها'},
    {key:'پروژه.فعالیت‌ها',label:'فعالیت‌ها'},
    {key:'پروژه.مراحل',label:'مراحل پروژه'},
    {key:'پروژه.نقاط_عطف',label:'نقاط عطف'},
    {key:'پروژه.ریسک‌ها',label:'ریسک‌های پروژه'},
    {key:'پروژه.گزارش‌های_پیشرفت',label:'گزارش‌های پیشرفت'}
   ]}
  ];

 readonly connectorRowLimit=signal(500);
 readonly portalTablePage=signal<any|null>(null);
 readonly portalTablePageLoading=signal(false);
 readonly portalTablePageError=signal('');
 readonly portalTablePageSize=signal(100);
 readonly portalPageJump=signal(1);
 readonly portalImportRunning=signal(false);
 readonly portalImportProgress=signal<{tableIndex:number;tableCount:number;currentTable:string;page:number;totalPages:number;completedRows:number;totalRows:number;completedPages:number;totalPagesAll:number}|null>(null);
 readonly portalImportError=signal('');
 readonly portalImportComplete=signal(false);
 readonly portalTableSummaries=computed(()=>{const tables=this.organizationSnapshot()?.tables??{};return Object.entries(tables).map(([key,value]:[string,any])=>({key,totalRows:value?.totalCount??value?.count??value?.rows?.length??0,truncated:!!value?.truncated,loadedRows:value?.rows?.length??0})).sort((a,b)=>b.totalRows-a.totalRows);});
 readonly connectorSnapshots=signal<{id:string;sourceSchema:string;sourceTable:string;targetKey:string|null;truncated:boolean;rowCount:number;snapshotHash:string;importedAtUtc:string}[]>([]);
 readonly connectorSnapshotRows=signal<any|null>(null);
 readonly connectorEnabled=signal(false); readonly selectedSource=signal('sqlserver');
 readonly sections:{key:Workspace;title:string;caption:string;icon:string}[]=[
 {key:'overview',title:'میز مدیریت',caption:'نمای کلان پروژه و شاخص‌ها',icon:'⌂'},
 {key:'market',title:'هوشمندی بازار',caption:'تقاضا، قیمت و فرصت فروش',icon:'◎'},
 {key:'feasibility',title:'امکان‌سنجی سرمایه‌گذاری',caption:'سرمایه‌گذاری و سناریوها',icon:'◇'},
 {key:'order-evaluation',title:'ارزیابی اقتصادی سفارش',caption:'حاشیه مشارکت، سربه‌سر و گیت تصمیم',icon:'▤'},
 {key:'engineering',title:'مهندسی محصول و ساختار مواد',caption:'فرمول، مواد و مسیر ساخت',icon:'▦'},
 {key:'production',title:'تولید و برنامه‌ریزی مواد',caption:'محاسبه نیاز مواد، موجودی و ظرفیت',icon:'▤'},
 {key:'planning',title:'برنامه‌ریزی تولید',caption:'ماشین، ظرفیت و زمان‌بندی',icon:'◷'},
 {key:'execution',title:'کنترل عملیات',caption:'پیشرفت، توقف و باززمان‌بندی',icon:'▶'},
 {key:'quality',title:'کنترل آماری کیفیت',caption:'بازرسی، نمودار کنترل و قابلیت فرایند',icon:'⌁'},
 {key:'quality-management',title:'مدیریت کیفیت و بهبود',caption:'عدم انطباق، اقدام اصلاحی و آزادسازی محصول',icon:'✓'},
 {key:'maintenance',title:'نگهداری و تعمیرات',caption:'خرابی، قابلیت اطمینان و نگهداری پیشگیرانه',icon:'⚙'},
 {key:'ergonomics',title:'ارگونومی و بهره‌وری نیروی کار',caption:'مطالعه کار، زمان‌سنجی و ظرفیت انسانی',icon:'♧'},
 {key:'finance',title:'مالی و بهای تمام‌شده',caption:'هزینه‌یابی بر مبنای فعالیت و زمان؛ جریان نقدی',icon:'₮'},
 {key:'optimization',title:'تصمیم‌سازی و بهینه‌سازی',caption:'بهینه‌سازی ریاضی، ریسک و سناریو',icon:'⌘'},
 {key:'logistics',title:'لجستیک، تحویل و ارتباط مشتری',caption:'تأمین، انبار، ارسال و ارتباط با مشتری',icon:'⇢'},
 {key:'data',title:'مرکز داده و اتصال‌ها',caption:'بانک مستقل و منابع مجاز',icon:'⇄'},
 {key:'governance',title:'ردیابی و حاکمیت',caption:'منشأ داده، نسخه و تأیید',icon:'◈'},
 {key:'guide',title:'راهنمای ماژول‌ها',caption:'کاربردها، زیرمنوها و وضعیت تکمیل',icon:'☷'}];
 readonly expandedMenuGroup=signal('');
 readonly menuGroups:{key:string;title:string;icon:string;items:Workspace[]}[]=[
  {key:'management',title:'مدیریت و بازار',icon:'⌂',items:['overview','market']},
  {key:'investment',title:'مطالعات و ارزیابی اقتصادی',icon:'◇',items:['feasibility','order-evaluation']},
  {key:'industrial',title:'مهندسی و تولید',icon:'⚙',items:['engineering','production','planning','execution']},
  {key:'reliability',title:'کیفیت و قابلیت اطمینان',icon:'✓',items:['quality','quality-management','maintenance','ergonomics']},
  {key:'resources',title:'مالی و بهینه‌سازی منابع',icon:'₮',items:['finance','optimization']},
  {key:'supply',title:'زنجیره تأمین و داده',icon:'⇄',items:['logistics','data']},
  {key:'governance',title:'حاکمیت و راهنما',icon:'◈',items:['governance','guide']}
 ];
 readonly menuGuide:{key:Workspace;title:string;purpose:string;status:string;submenus:string[]}[]=[
 {key:'market',title:'هوشمندی بازار و فرصت فروش',purpose:'ثبت داده‌های بازار، تحلیل تقاضا و قیمت و ارزیابی فرصت فروش.',status:'عملیاتی محدود',submenus:['تعریف محصول و بازار','تاریخچه فروش و تقاضا','مشاهدات قیمت و شرایط معامله','پیش‌بینی و آزمون دقت پیش‌بینی','امتیازدهی فرصت فروش','رقبا و کشش قیمت (در توسعه)']},
 {key:'feasibility',title:'امکان‌سنجی سرمایه‌گذاری مستقل',purpose:'مدل‌سازی مستقل امکان‌سنجی، جریان نقدی، سودآوری مالی و اقتصادی و سنجش ریسک پروژه؛ بدون وابستگی به نرم‌افزار بیرونی.',status:'هسته مالی عملیاتی؛ برابری کامل در توسعه',submenus:['تعریف پروژه و افق زمانی','محصولات و برنامه تولید/فروش','سرمایه‌گذاری ثابت و راه‌اندازی','هزینه‌های تولید و فروش','سرمایه در گردش','تأمین مالی و اقساط بدهی','مالیات و استهلاک (تکمیل لازم)','صورت سود و زیان و ترازنامه','ارزش فعلی خالص، نرخ بازده داخلی، نرخ بازده تعدیل‌شده و دوره بازگشت','سناریو و حساسیت','تحلیل اقتصادی و قیمت سایه‌ای (در توسعه)','گزارش گزارش چاپی و فایل صفحه‌گسترده (در توسعه)']},
 {key:'order-evaluation',title:'ارزیابی اقتصادی سفارش',purpose:'ارزیابی خودکار سفارش و پیشنهاد پذیرش، مذاکره یا رد بر پایه هزینه مرتبط، گلوگاه، نقدینگی و ریسک.',status:'عملیاتی محدود',submenus:['ثبت سفارش','هزینه متغیر و ثابت افزایشی','هزینه فرصت و تأمین مالی','ریسک و زیان کیفیت','سربه‌سر و حاشیه ایمنی','حداقل قیمت اقتصادی','ظرفیت، تحویل و نقدینگی','پیشنهاد تصمیم خودکار و کنترل مجوز اجرا']},
 {key:'engineering',title:'مهندسی محصول، فرمول و ساختار مواد',purpose:'تعریف مواد، نیمه‌ساخته، عملیات و محصول نهایی برای ردیابی مصرف و بهای ساخت.',status:'شناسنامه اقلام و ساختار مواد عملیاتی؛ مسیر ساخت در توسعه',submenus:['شناسنامه مهندسی و نسخه‌بندی اقلام','درخت محصول و ساختار مواد چندسطحی','فرمول و نسبت مصرف مواد','تأیید نسخه و جلوگیری از چرخه ساخت','مسیر ساخت و توالی عملیات (در توسعه)','ردیابی مصرف مواد در محصول (در توسعه)']},
 {key:'production',title:'تولید و برنامه‌ریزی مواد',purpose:'تبدیل سفارش و برنامه تولید به نیاز مواد، ظرفیت و پیشنهاد تأمین.',status:'مراکز کاری، مسیر ساخت و ظرفیت‌سنجی اولیه عملیاتی؛ اجرای سفارش در توسعه',submenus:['تعریف مراکز کاری و ظرفیت شیفت','مسیر ساخت و توالی عملیات','برآورد ظرفیت و شناسایی گلوگاه','دستور تولید و ثبت خروجی (در توسعه)','مصرف مواد و ردیابی محصول (در توسعه)']},
 {key:'planning',title:'زمان‌بندی و کنترل تولید',purpose:'زمان‌بندی عملیات و منابع محدود با موتور مستقل و اعتبارسنجی برنامه.',status:'هسته زمان‌بندی عملیاتی',submenus:['تعریف سفارش و عملیات','ماشین و تقویم کاری','شیفت و نیروی انسانی','انرژی و توقفات','حل هوشمند زمان‌بندی و بهینه‌سازی ریاضی','تقدم و توالی عملیات','باززمان‌بندی و تأخیر (تکمیل لازم)','کنترل مجوز اجرا']},
 {key:'execution',title:'کنترل عملیات و تولید',purpose:'ثبت اجرای واقعی و مقایسه برنامه با عملکرد خط تولید.',status:'در حال توسعه',submenus:['دستورکار و مجوز شروع','ثبت شروع، توقف و پایان','تولید سالم و ضایعات','مصرف واقعی مواد و انرژی','علت توقف','محصول در جریان ساخت و ردیابی بچ','انحراف از برنامه']},
 {key:'quality',title:'کنترل آماری کیفیت',purpose:'پایش اندازه‌گیری‌ها و تشخیص خروج فرایند از کنترل آماری.',status:'در حال توسعه',submenus:['طرح بازرسی','ثبت اندازه‌گیری','نمودار کنترل آماری فرایند','شاخص‌های قابلیت فرایند و عملکرد','روند عیب و ضایعات','هشدار حدود کنترل','ردیابی بچ']},
 {key:'quality-management',title:'مدیریت کیفیت و بهبود مستمر',purpose:'مدیریت عدم انطباق، اقدام اصلاحی/پیشگیرانه و آزادسازی محصول.',status:'در حال توسعه',submenus:['عدم انطباق و قرنطینه','علت ریشه‌ای','اقدام اصلاحی و پیشگیرانه و مهلت اجرا','ممیزی و مستندات','هزینه کیفیت','آزادسازی محصول','اثربخشی اقدام']},
 {key:'maintenance',title:'نگهداری و تعمیرات و دارایی‌ها',purpose:'مدیریت تجهیزات، تعمیرات پیشگیرانه و اصلاحی، قابلیت اطمینان و هزینه توقف.',status:'در حال توسعه',submenus:['بانک دارایی','برنامه نگهداری پیشگیرانه','درخواست و دستورکار تعمیر','خرابی و توقف','فاصله متوسط بین خرابی‌ها و متوسط زمان تعمیر','تحلیل ریشه‌ای خرابی','قطعات یدکی','هزینه توقف و بازگشت به سرویس']},
 {key:'ergonomics',title:'ارگونومی و بهره‌وری نیروی کار',purpose:'اندازه‌گیری کار، زمان استاندارد، مهارت و بهره‌وری نیروی انسانی.',status:'در حال توسعه',submenus:['مطالعه روش و حرکت','زمان‌سنجی','توازن خط و بارکاری','ماتریس مهارت','بهره‌وری نفر-ساعت','ارزیابی ارگونومی','بهبود روش کار']},
 {key:'finance',title:'مالی، حسابداری صنعتی و بهای تمام‌شده',purpose:'ردیابی مواد، دستمزد، ماشین، انرژی و سربار و محاسبه بهای تمام‌شده و جریان نقدی.',status:'بخشی عملیاتی؛ هزینه‌یابی بر مبنای فعالیت و زمان و تکمیل بهای تمام‌شده در توسعه',submenus:['مراکز هزینه','هزینه‌یابی مستقیم و جذبی','هزینه‌یابی بر مبنای فعالیت و زمان','مواد مستقیم و غیرمستقیم','دستمزد و سربار نیروی کار','ماشین، انرژی و توقف','تخصیص سربار','بهای تمام‌شده مرحله‌ای','جریان نقدی، بدهی و مالیات','نسبت‌های مالی و گزارش']},
 {key:'optimization',title:'تصمیم‌سازی، ریسک و بهینه‌سازی',purpose:'مقایسه گزینه‌ها و سناریوها با مدل ریاضی، بهینه‌سازی منابع و سنجش ریسک.',status:'هسته محاسباتی عملیاتی؛ توسعه پیشرفته لازم',submenus:['سناریو و عدم‌قطعیت','بهینه‌سازی ریاضی و زمان‌بندی انعطاف‌پذیر','حساسیت و نقاط بحرانی','شبیه‌سازی احتمالاتی (در توسعه)','ریسک دنباله‌ای مشروط','مقایسه اقتصادی','توضیح‌پذیری تصمیم']},
 {key:'logistics',title:'لجستیک، تحویل و ارتباط مشتری',purpose:'مدیریت تأمین، دریافت و ارسال کالا و ارتباط با مشتری تا تحویل.',status:'رسید بچ، کنترل کیفیت، ردیابی و محاسبه نیاز خالص مواد عملیاتی؛ رزرو و ارسال در توسعه',submenus:['ثبت رسید و ایجاد بچ انبار','قرنطینه و آزادسازی کیفیت با مدرک','ردیابی گردش هر بچ','محاسبه نیاز ناخالص و خالص مواد','تشخیص کسری و پیشنهاد خرید','رزرو و حواله مواد (در توسعه)','بسته‌بندی و ارسال (در توسعه)']},
 {key:'data',title:'مرکز داده و اتصال‌ها',purpose:'نگهداری داده‌های بومی UMI-MOM و تبادل کنترل‌شده با منابع بیرونی؛ اتصال اختیاری است.',status:'مخزن مستقل و SQL فقط‌خواندنی عملیاتی',submenus:['داده پایه مستقل','ورود فایل صفحه‌گسترده و پرونده متنی','تنظیم منبع داده سازمانی','فهرست مجاز جداول و ستون‌ها','تصویر داده نسخه‌دار و شناسه صحت','رابط تبادل داده (در توسعه)','منشأ داده']},
 {key:'governance',title:'حاکمیت، امنیت و ردیابی',purpose:'کنترل هویت و نقش، ثبت رخداد، نسخه مدل و داده، گردش تأیید و ممیزی.',status:'پایه امنیت و Audit عملیاتی؛ تکمیل لازم',submenus:['کاربران و نقش‌ها','سطوح دسترسی','گردش کار و کنترل مجوز اجرا','ماتریس مسئولیت‌ها','منشأ و نسخه داده','سوابق ممیزی','پشتیبان‌گیری و بازیابی','نسخه و مجوز بهره‌برداری']}
 ]; readonly currentSection=computed(()=>this.sections.find(x=>x.key===this.active()));
 ngOnInit():void{}
  chooseDataMode(mode:string):void{
   if(mode!=="independent"&&mode!=="connected")return;
   this.dataMode.set(mode);
   localStorage.setItem("umi-mom-data-mode",mode);
   this.modeSelected.set(true);
   this.notice.set(mode==="connected"?"در حال اتصال امن به داده‌های سازمان…":"محیط مستقل با پایگاه داده جداگانه در حال آماده‌سازی است…");
   this.initializeSession();
  }
  initializeSession():void{
   this.http.get<{requestToken:string}>("/api/auth/csrf").pipe(catchError(()=>of(null))).subscribe(x=>{this.csrfToken.set(x?.requestToken??"");this.refreshAuth();});
   this.http.get<Health>("/api/umi-mom/health").pipe(catchError(()=>of(null))).subscribe(x=>{
    this.health.set(x);this.apiOnline.set(!!x&&x.status==="ok");
    if(!x)this.notice.set("خدمت موتور محاسبات در دسترس نیست.");
   });
  }
  refreshAuth():void{
  this.http.get<any>('/api/auth/me').subscribe({next:r=>{
   this.authenticated.set(true);this.portalMode.set(r.authMode==='portal');this.authUserName.set(r.userName??r.name??'');this.authRoles.set(r.roles??[]);
   this.authReady.set(true);this.loadProjects();if(this.dataMode()==='independent')this.loadConnectors();else this.loadOrganizationSnapshot();
  },error:e=>{if(e.status===401&&e.headers?.get('X-Portal-Login-Required')==='true'){window.top?.location.assign('/Account/Login?ReturnUrl=%2FUMIMOM');return;}this.authenticated.set(false);this.portalMode.set(false);this.authRoles.set([]);this.authReady.set(true);}});
 }
 printCurrentView():void{window.print();}
 translateStatus(value:string|null|undefined):string{
  const key=(value??"").trim().toUpperCase();
  const labels:Record<string,string>={UNAVAILABLE:"در دسترس نیست",UNKNOWN:"نامشخص",OPTIMAL:"بهینه",FEASIBLE:"قابل اجرا",FEASIBLE_NOT_PROVEN_OPTIMAL:"قابل اجرا؛ بهینگی اثبات نشده",INFEASIBLE:"غیرقابل اجرا",TIME_LIMIT:"محدودیت زمان حل",VALIDATED:"اعتبارسنجی‌شده",NOT_VALIDATED:"اعتبارسنجی‌نشده",APPROVAL_REQUIRED:"نیازمند مجوز",PENDING_APPROVAL:"در انتظار تأیید",AWAITING_APPROVAL:"در انتظار تأیید",NEEDS_REVIEW:"نیازمند بررسی",AUTO_APPROVED:"تأیید خودکار",NOT_REQUIRED:"نیازی نیست",COMPATIBLE:"سازگار",INCOMPATIBLE:"ناسازگار",READONLY:"فقط‌خواندنی",SELECT:"خواندن",INSERT:"افزودن",UPDATE:"به‌روزرسانی",DELETE:"حذف",CONNECTED:"متصل",DISCONNECTED:"قطع ارتباط",SUCCESS:"موفق",FAILED:"ناموفق",COMPLETED:"تکمیل‌شده",RUNNING:"در حال اجرا",PENDING:"در انتظار",APPROVED:"تأییدشده",REJECTED:"ردشده",DRAFT:"پیش‌نویس",OPEN:"باز",CLOSED:"بسته",BLOCKED:"مسدود",ACCEPT:"پذیرش",REJECT:"رد",NEGOTIATE:"مذاکره",DEFER:"تعویق",NAIVE:"روش ساده",MOVING_AVERAGE:"میانگین متحرک",SEASONAL_NAIVE:"روش فصلی"};
  return labels[key]??value??"نامشخص";
 } loadOrganizationSnapshot():void{
  if(this.dataMode()!=="connected"){
   const id=this.connectorProfileId();
   if(id===null){this.organizationSnapshot.set(null);this.snapshotLoading.set(false);return;}
   this.snapshotLoading.set(true);
   this.http.get<any>("/api/umi-mom/connectors/"+id+"/bundle").pipe(catchError(error=>{
    this.snapshotLoading.set(false);this.organizationSnapshot.set(null);
    this.notice.set(error.status===403?"دسترسی خواندن داده منبع مستقل مجاز نیست.":"دریافت تصویر داده مستقل ناموفق بود.");
    return of(null);
   })).subscribe(snapshot=>{
    this.snapshotLoading.set(false);
    if(!snapshot||!snapshot.tableCount){this.organizationSnapshot.set(snapshot??null);this.notice.set("هنوز داده‌ای به بخش‌های ماژول نگاشت نشده است؛ از مرکز داده، جدول‌ها را وارد و نگاشت کنید.");return;}
    this.organizationSnapshot.set(snapshot);
    this.notice.set("تصویر داده مستقل بارگذاری شد؛ "+snapshot.totalRows+" ردیف از "+snapshot.tableCount+" مجموعه داده.");
   });
   return;
  }
  if(!this.portalMode()){this.organizationSnapshot.set(null);this.snapshotLoading.set(false);this.notice.set("\u0628\u0631\u0627\u06cc\u0020\u0627\u062a\u0635\u0627\u0644\u0020\u0633\u0627\u0632\u0645\u0627\u0646\u06cc\u0020\u062f\u0631\u0020\u0646\u0635\u0628\u0020\u0645\u0633\u062a\u0642\u0644\u060c\u0020\u0645\u0646\u0628\u0639\u0020\u062f\u0627\u062f\u0647\u0020\u0631\u0627\u0020\u062f\u0631\u0020\u0645\u0631\u06a9\u0632\u0020\u062f\u0627\u062f\u0647\u0020\u062a\u0639\u0631\u06cc\u0641\u0020\u06a9\u0646\u06cc\u062f\u002e");return;}
  this.snapshotLoading.set(true);
  this.http.get<any>("/api/umi-mom-organization-data/snapshot").pipe(catchError(error=>{this.snapshotLoading.set(false);this.organizationSnapshot.set(null);this.notice.set(error.status===403?"\u062f\u0633\u062a\u0631\u0633\u06cc\u0020\u062e\u0648\u0627\u0646\u062f\u0646\u0020\u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc\u0020\u0633\u0627\u0632\u0645\u0627\u0646\u0020\u0628\u0631\u0627\u06cc\u0020\u0627\u06cc\u0646\u0020\u062d\u0633\u0627\u0628\u0020\u0645\u062c\u0627\u0632\u0020\u0646\u06cc\u0633\u062a\u002e":"\u062f\u0631\u06cc\u0627\u0641\u062a\u0020\u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc\u0020\u0633\u0627\u0632\u0645\u0627\u0646\u0020\u0628\u0627\u0020\u062e\u0637\u0627\u0020\u0631\u0648\u0628\u0647\u200c\u0631\u0648\u0020\u0634\u062f\u002e");return of(null);})).subscribe(snapshot=>{
   if(!snapshot){this.snapshotLoading.set(false);return;}
   const snapshotTables=Object.entries(snapshot.tables??{}) as [string,any][];
   const truncatedTableCount=snapshotTables.filter(([,table])=>table?.truncated===true||(Array.isArray(table?.rows)?table.rows.length:0)<Number(table?.totalCount??table?.count??0)).length;
   const persistableSnapshot={...snapshot,tables:Object.fromEntries(snapshotTables.filter(([,table])=>{
    const loaded=Array.isArray(table?.rows)?table.rows.length:0;
    const total=Number(table?.totalCount??table?.count??loaded);
    return table?.truncated!==true&&loaded>=total;
   }))};
   this.post<any>("/api/umi-mom/organization-snapshot",persistableSnapshot).subscribe({
    next:stored=>{
     this.snapshotLoading.set(false);
     this.organizationSnapshot.set(snapshot);
     let note="\u0627\u062a\u0635\u0627\u0644\u0020\u0633\u0627\u0632\u0645\u0627\u0646\u06cc\u0020\u0628\u0631\u0642\u0631\u0627\u0631\u0020\u0634\u062f\u061b\u0020"+snapshot.totalRows+"\u0020\u0631\u06a9\u0648\u0631\u062f\u0020\u0627\u0632\u0020"+snapshot.tableCount+"\u0020\u062c\u062f\u0648\u0644\u0020\u0645\u0631\u062a\u0628\u0637\u0020\u062f\u0631\u06cc\u0627\u0641\u062a\u0020\u0648\u0020\u062f\u0631\u0020\u067e\u0627\u06cc\u06af\u0627\u0647\u0020\u062f\u0627\u062f\u0647\u0020\u062d\u0627\u0644\u062a\u0020\u0627\u062a\u0635\u0627\u0644\u0020\u062b\u0628\u062a\u0020\u0634\u062f\u002e";
     if(truncatedTableCount>0)note+=" "+truncatedTableCount+"\u0020\u0628\u0631\u062e\u06cc\u0020\u062c\u062f\u0648\u0644\u200c\u0647\u0627\u0020\u0628\u06cc\u0634\u0020\u0627\u0632\u0020\u0633\u0642\u0641\u0020\u062f\u0631\u06cc\u0627\u0641\u062a\u0020\u062f\u0627\u0634\u062a\u0647\u200c\u0627\u0646\u062f\u0020\u0648\u0020\u0628\u0647\u0020\u062f\u0631\u06cc\u0627\u0641\u062a\u0020\u0635\u0641\u062d\u0647\u200c\u0628\u0646\u062f\u06cc\u200c\u0634\u062f\u0647\u0020\u0646\u06cc\u0627\u0632\u0020\u062f\u0627\u0631\u0646\u062f\u002e";
     this.notice.set(note);
    },
    error:()=>{this.snapshotLoading.set(false);this.organizationSnapshot.set(null);this.notice.set("\u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc\u0020\u067e\u0648\u0631\u062a\u0627\u0644\u0020\u062f\u0631\u06cc\u0627\u0641\u062a\u0020\u0634\u062f\u060c\u0020\u0627\u0645\u0627\u0020\u062b\u0628\u062a\u0020\u0646\u0633\u062e\u0647\u0020\u062f\u0631\u0020\u067e\u0627\u06cc\u06af\u0627\u0647\u0020\u062f\u0627\u062f\u0647\u0020\u062d\u0627\u0644\u062a\u0020\u0627\u062a\u0635\u0627\u0644\u0020\u0627\u0646\u062c\u0627\u0645\u0020\u0646\u0634\u062f\u002e");}
   });
  });
 }

 login():void{
  this.authError.set('');
  this.post<any>('/api/auth/login',{userName:this.authUserName(),password:this.authPassword(),rememberMe:true}).subscribe({
   next:r=>{
    this.http.get<{requestToken:string}>('/api/auth/csrf').subscribe({
     next:t=>{this.csrfToken.set(t.requestToken);this.authenticated.set(true);this.authUserName.set(r.userName??this.authUserName());this.authRoles.set(r.roles??[]);this.authPassword.set('');this.authReady.set(true);this.loadProjects();if(this.dataMode()==='independent')this.loadConnectors();else this.loadOrganizationSnapshot();},
     error:()=>{this.authError.set('ورود موفق بود، اما به‌روزرسانی توکن امنیتی ناموفق شد؛ صفحه را دوباره بارگذاری کنید.');}
    });
   },
   error:()=>this.authError.set('ورود انجام نشد؛ نام کاربری و گذرواژه را بررسی کنید.')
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
 open(s:Workspace):void{this.active.set(s);if(typeof document!=='undefined')document.querySelector<HTMLElement>('.main')?.scrollTo({top:0,behavior:'auto'});if(s==='planning')this.loadScheduleRuns();if(s==='data')this.loadConnectors();if(s==='engineering')this.loadEngineering();if(s==='production')this.loadProductionWorkspace();if(s==='logistics')this.loadInventoryWorkspace();} toggleMenuGroup(key:string):void{this.expandedMenuGroup.set(this.expandedMenuGroup()===key?'':key);} setConnector(v:boolean):void{this.connectorEnabled.set(v);}
selectEngineeringProject(projectId:string):void{
  this.loadScenarios(projectId);
  this.engineeringExplosionResult.set(null);
  this.engineeringSelectedBomId.set('');
  this.engineeringBomProductItemId.set('');
  this.loadEngineering();
 }
 loadEngineering():void{
  const projectId=this.selectedProjectId();
  if(!projectId){this.engineeringItems.set([]);this.engineeringBoms.set([]);return;}
  this.http.get<EngineeringItemSummary[]>('/api/umi-mom/projects/'+projectId+'/engineering/items')
   .pipe(catchError(()=>of([]))).subscribe(items=>{this.engineeringItems.set(items);if(!items.some(x=>x.id===this.engineeringBomProductItemId()))this.engineeringBomProductItemId.set(items.find(x=>x.itemType==='FinishedProduct'||x.itemType==='SemiFinished')?.id??'');if(!items.some(x=>x.id===this.productionProductItemId()))this.productionProductItemId.set(items.find(x=>x.itemType==='FinishedProduct'||x.itemType==='SemiFinished')?.id??'');if(!items.some(x=>x.id===this.inventoryReceiptItemId()))this.inventoryReceiptItemId.set(items.find(x=>x.itemType==='RawMaterial'||x.itemType==='Packaging'||x.itemType==='ExternalComponent')?.id??'');if(!items.some(x=>x.id===this.mrpProductItemId()))this.mrpProductItemId.set(items.find(x=>x.itemType==='FinishedProduct'||x.itemType==='SemiFinished')?.id??'');});
  this.http.get<EngineeringBomSummary[]>('/api/umi-mom/projects/'+projectId+'/engineering/boms')
   .pipe(catchError(()=>of([]))).subscribe(boms=>{this.engineeringBoms.set(boms);if(!boms.some(x=>x.id===this.engineeringSelectedBomId()))this.engineeringSelectedBomId.set(boms.find(x=>x.status==='DRAFT')?.id??boms[0]?.id??'');});
 }
 selectProductionProduct(productItemId:string):void{this.productionProductItemId.set(productItemId);this.productionCapacityResult.set(null);}
 selectLogisticsProject(projectId:string):void{
  this.loadScenarios(projectId);
  this.inventorySelectedLotId.set('');
  this.inventoryReceiptItemId.set('');
  this.mrpProductItemId.set('');
  this.inventoryMovements.set([]);
  this.mrpNetResult.set(null);
  this.loadInventoryWorkspace();
 }
 loadInventoryWorkspace():void{
  const projectId=this.selectedProjectId();
  if(!projectId){this.inventoryLots.set([]);this.inventoryMovements.set([]);return;}
  this.loadEngineering();
  this.http.get<InventoryLotSummary[]>('/api/umi-mom/projects/'+projectId+'/inventory/lots')
   .pipe(catchError(()=>of([]))).subscribe(rows=>{
    this.inventoryLots.set(rows);
    if(!rows.some(x=>x.id===this.inventorySelectedLotId()))this.inventorySelectedLotId.set(rows[0]?.id??'');
   });
 }
 receiveInventoryLot():void{
  const projectId=this.selectedProjectId(),itemId=this.inventoryReceiptItemId(),lotCode=this.inventoryLotCode().trim(),warehouseCode=this.inventoryWarehouseCode().trim();
  const quantity=this.inventoryReceiptQuantity(),unitCost=this.inventoryUnitCost(),received=this.inventoryReceivedOn().trim(),expiry=this.inventoryExpiresOn().trim();
  if(!projectId||!itemId||!lotCode||!warehouseCode||quantity===null||quantity<=0||unitCost===null||unitCost<0||!received){this.notice.set('قلم، شماره بچ، انبار، مقدار، بهای واحد و تاریخ شمسی ورود را کامل کنید.');return;}
  this.post<{id:string}>('/api/umi-mom/projects/'+projectId+'/inventory/receipts',{itemId,lotCode,warehouseCode,quantity,unitCost,receivedOnJalali:received,expiresOnJalali:expiry||null})
   .subscribe({next:r=>{this.inventorySelectedLotId.set(r.id);this.inventoryLotCode.set('');this.inventoryReceiptQuantity.set(null);this.inventoryQualityReference.set('');this.notice.set('بچ وارد شد و تا ثبت مدرک کنترل کیفیت در قرنطینه قرار گرفت.');this.loadInventoryWorkspace();},
    error:()=>this.notice.set('ثبت رسید انجام نشد؛ شماره بچ تکراری یا تاریخ و مقدار نامعتبر است.')});
 }
 releaseInventoryLot(lot:InventoryLotSummary):void{
  const projectId=this.selectedProjectId(),reference=this.inventoryQualityReference().trim();
  if(!projectId||!reference){this.notice.set('برای آزادسازی بچ، شماره مدرک کنترل کیفیت الزامی است.');return;}
  this.http.put('/api/umi-mom/projects/'+projectId+'/inventory/lots/'+lot.id+'/quality',
   {qualityStatus:'Released',referenceCode:reference,notes:'آزادسازی پس از تأیید کنترل کیفیت'},
   {headers:{'X-XSRF-TOKEN':this.csrfToken()}})
   .subscribe({next:()=>{this.notice.set('بچ با ارجاع به مدرک کنترل کیفیت آزاد شد.');this.loadInventoryWorkspace();this.loadInventoryMovements(lot.id);},
    error:()=>this.notice.set('آزادسازی بچ انجام نشد.')});
 }
 loadInventoryMovements(lotId:string):void{
  const projectId=this.selectedProjectId();if(!projectId)return;
  this.inventorySelectedLotId.set(lotId);
  this.http.get<InventoryMovementSummary[]>('/api/umi-mom/projects/'+projectId+'/inventory/lots/'+lotId+'/movements')
   .pipe(catchError(()=>of([]))).subscribe(rows=>this.inventoryMovements.set(rows));
 }
 calculateMrpNetRequirements():void{
  const projectId=this.selectedProjectId(),productItemId=this.mrpProductItemId(),output=this.mrpOutputQuantity(),date=this.mrpEffectiveOn().trim();
  if(!projectId||!productItemId||output===null||output<=0||!date){this.notice.set('محصول، مقدار تولید و تاریخ شمسی محاسبه نیاز مواد را مشخص کنید.');return;}
  this.post<MrpNetResult>('/api/umi-mom/projects/'+projectId+'/mrp/net-requirements',{productItemId,outputQuantity:output,effectiveOnJalali:date})
   .subscribe({next:r=>{this.mrpNetResult.set(r);this.notice.set(r.isMaterialFeasible?'موجودی آزاد و تأییدشده برای نیاز مواد کافی است.':'کمبود خالص مواد و مقدار پیشنهادی خرید محاسبه شد.');},
    error:e=>{this.mrpNetResult.set(null);const code=e?.error?.error??'';this.notice.set(code==='no_approved_bom_for_mrp_date'?'برای محصول در تاریخ انتخابی ساختار مواد تأییدشده وجود ندارد.':'محاسبه نیاز خالص مواد انجام نشد؛ تاریخ و ساختار مواد را بررسی کنید.');}});
 }
 selectProductionProject(projectId:string):void{
  this.loadScenarios(projectId);
  this.productionCapacityResult.set(null);
  this.productionProductItemId.set('');
  this.productionRoutingWorkCenterId.set('');
  this.loadProductionWorkspace();
 }
 loadProductionWorkspace():void{
  const projectId=this.selectedProjectId();
  this.productionCapacityResult.set(null);
  if(!projectId){this.productionWorkCenters.set([]);this.productionRoutings.set([]);return;}
  this.loadEngineering();
  this.http.get<WorkCenterSummary[]>('/api/umi-mom/projects/'+projectId+'/production/work-centers')
   .pipe(catchError(()=>of([]))).subscribe(rows=>{this.productionWorkCenters.set(rows);if(!rows.some(x=>x.id===this.productionRoutingWorkCenterId()))this.productionRoutingWorkCenterId.set(rows.find(x=>x.isActive)?.id??'');});
  this.http.get<RoutingSummary[]>('/api/umi-mom/projects/'+projectId+'/production/routings')
   .pipe(catchError(()=>of([]))).subscribe(rows=>this.productionRoutings.set(rows));
 }
 createProductionWorkCenter():void{
  const projectId=this.selectedProjectId(),code=this.productionWorkCenterCode().trim(),name=this.productionWorkCenterName().trim();
  const minutes=this.productionMinutesPerShift(),shifts=this.productionShiftsPerDay(),efficiency=this.productionEfficiency();
  if(!projectId||!code||!name||minutes===null||shifts===null||efficiency===null){this.notice.set('پروژه و مشخصات مرکز کاری را کامل کنید.');return;}
  this.post('/api/umi-mom/projects/'+projectId+'/production/work-centers',{code,name,availableMinutesPerShift:minutes,shiftsPerDay:shifts,efficiencyPercent:efficiency})
   .subscribe({next:()=>{this.productionWorkCenterCode.set('');this.productionWorkCenterName.set('');this.notice.set('مرکز کاری در پروژه ثبت شد.');this.loadProductionWorkspace();},
    error:()=>this.notice.set('ثبت مرکز کاری انجام نشد؛ کد تکراری یا ظرفیت نامعتبر است.')});
 }
 toggleProductionWorkCenter(center:WorkCenterSummary):void{
  const projectId=this.selectedProjectId();if(!projectId)return;
  this.http.put('/api/umi-mom/projects/'+projectId+'/production/work-centers/'+center.id,
   {name:center.name,availableMinutesPerShift:center.availableMinutesPerShift,shiftsPerDay:center.shiftsPerDay,efficiencyPercent:center.efficiencyPercent,isActive:!center.isActive},
   {headers:{'X-XSRF-TOKEN':this.csrfToken()}})
   .subscribe({next:()=>{this.notice.set(center.isActive?'مرکز کاری غیرفعال شد.':'مرکز کاری فعال شد.');this.loadProductionWorkspace();},
    error:()=>this.notice.set('تغییر وضعیت مرکز کاری انجام نشد.')});
 }
 createProductionRouting():void{
  const projectId=this.selectedProjectId(),productItemId=this.productionProductItemId(),workCenterId=this.productionRoutingWorkCenterId();
  const sequence=this.productionRoutingSequence(),code=this.productionOperationCode().trim(),name=this.productionOperationName().trim();
  const setup=this.productionSetupMinutes(),run=this.productionRunMinutes(),from=this.productionRoutingEffectiveFrom().trim(),to=this.productionRoutingEffectiveTo().trim();
  if(!projectId||!productItemId||!workCenterId||sequence===null||!code||!name||setup===null||run===null||!from){this.notice.set('محصول، مرکز کاری، توالی، شرح عملیات، زمان‌ها و تاریخ شمسی را تکمیل کنید.');return;}
  this.post('/api/umi-mom/projects/'+projectId+'/production/routings',{productItemId,workCenterId,sequence,operationCode:code,operationName:name,setupMinutes:setup,runMinutesPerUnit:run,effectiveFromJalali:from,effectiveToJalali:to||null})
   .subscribe({next:()=>{this.productionRoutingSequence.set(sequence+1);this.productionOperationCode.set('');this.productionOperationName.set('');this.notice.set('عملیات به مسیر ساخت محصول افزوده شد.');this.loadProductionWorkspace();},
    error:()=>this.notice.set('ثبت عملیات انجام نشد؛ توالی تکراری یا تاریخ و زمان نامعتبر است.')});
 }
 deactivateProductionRouting(route:RoutingSummary):void{
  const projectId=this.selectedProjectId();if(!projectId)return;
  this.http.delete('/api/umi-mom/projects/'+projectId+'/production/routings/'+route.id,{headers:{'X-XSRF-TOKEN':this.csrfToken()}})
   .subscribe({next:()=>{this.notice.set('عملیات مسیر ساخت غیرفعال شد.');this.loadProductionWorkspace();},error:()=>this.notice.set('غیرفعال‌سازی عملیات انجام نشد.')});
 }
 calculateProductionCapacity():void{
  const projectId=this.selectedProjectId(),productItemId=this.productionProductItemId(),output=this.productionCapacityOutput(),days=this.productionCapacityDays(),date=this.productionCapacityDate().trim();
  if(!projectId||!productItemId||output===null||output<=0||days===null||days<1||!date){this.notice.set('محصول، مقدار تولید، افق روزانه و تاریخ شمسی را مشخص کنید.');return;}
  this.post<CapacityCheckResult>('/api/umi-mom/projects/'+projectId+'/production/capacity-check',{productItemId,outputQuantity:output,planningDays:days,effectiveOnJalali:date})
   .subscribe({next:r=>{this.productionCapacityResult.set(r);this.notice.set(r.isFeasible?'ظرفیت مراکز کاری برای افق انتخابی کافی است.':'کمبود ظرفیت در یک یا چند مرکز کاری شناسایی شد.');},
    error:e=>{this.productionCapacityResult.set(null);const code=e?.error?.error??'';this.notice.set(code==='no_effective_routing_for_product'?'برای محصول در تاریخ انتخابی مسیر ساخت مؤثر ثبت نشده است.':'محاسبه ظرفیت انجام نشد؛ مسیر و مراکز کاری را بررسی کنید.');}});
 }
 createEngineeringItem():void{
  const projectId=this.selectedProjectId(),code=this.engineeringItemCode().trim(),name=this.engineeringItemName().trim(),unit=this.engineeringItemUnit().trim();
  if(!projectId||!code||!name||!unit){this.notice.set('ابتدا پروژه و کد، نام، نوع و واحد قلم را مشخص کنید.');return;}
  this.saving.set(true);
  this.post('/api/umi-mom/projects/'+projectId+'/engineering/items',{code,name,itemType:this.engineeringItemType(),unitCode:unit,specification:this.engineeringItemSpecification()})
   .subscribe({next:()=>{this.saving.set(false);this.engineeringItemCode.set('');this.engineeringItemName.set('');this.engineeringItemSpecification.set('');this.notice.set('شناسنامه قلم در پایگاه مستقل پروژه ثبت شد.');this.loadEngineering();},
    error:()=>{this.saving.set(false);this.notice.set('ثبت قلم انجام نشد؛ کد تکراری یا اطلاعات نامعتبر است.');}});
 }
 toggleEngineeringItem(item:EngineeringItemSummary):void{
  const projectId=this.selectedProjectId();if(!projectId)return;
  this.http.put('/api/umi-mom/projects/'+projectId+'/engineering/items/'+item.id,
   {name:item.name,unitCode:item.unitCode,specification:item.specification,isActive:!item.isActive},
   {headers:{'X-XSRF-TOKEN':this.csrfToken()}})
   .subscribe({next:()=>{this.notice.set(item.isActive?'قلم برای ثبت‌های جدید غیرفعال شد.':'قلم دوباره فعال شد.');this.loadEngineering();},
    error:()=>this.notice.set('تغییر وضعیت قلم انجام نشد.')});
 }
 createEngineeringBom():void{
  const projectId=this.selectedProjectId(),productItemId=this.engineeringBomProductItemId(),version=this.engineeringBomVersion().trim(),output=this.engineeringBomOutputQuantity(),date=this.engineeringBomEffectiveFrom().trim();
  if(!projectId||!productItemId||!version||output===null||output<=0||!date){this.notice.set('پروژه، محصول مادر، نسخه، مقدار خروجی و تاریخ شمسی اثرگذاری را تکمیل کنید.');return;}
  this.saving.set(true);
  this.post<any>('/api/umi-mom/projects/'+projectId+'/engineering/boms',{productItemId,version,outputQuantity:output,effectiveFromJalali:date})
   .subscribe({next:r=>{this.saving.set(false);this.engineeringBomVersion.set('V'+(Number.parseInt(version.replace(/^V/i,''),10)+1||2));this.engineeringSelectedBomId.set(r.id);this.notice.set('نسخه پیش‌نویس ساختار مواد ایجاد شد؛ اجزای مصرفی را ثبت کنید.');this.loadEngineering();},
    error:()=>{this.saving.set(false);this.notice.set('ساخت نسخه BOM انجام نشد؛ محصول باید در همین پروژه تعریف شده و نسخه تکراری نباشد.');}});
 }
 addEngineeringBomLine():void{
  const projectId=this.selectedProjectId(),bomId=this.engineeringSelectedBomId(),componentItemId=this.engineeringComponentItemId(),quantity=this.engineeringComponentQuantity(),scrap=this.engineeringComponentScrap();
  if(!projectId||!bomId||!componentItemId||quantity===null||quantity<=0||scrap===null||scrap<0||scrap>100){this.notice.set('نسخه پیش‌نویس، جزء، مقدار مصرف و درصد ضایعات معتبر را مشخص کنید.');return;}
  this.post('/api/umi-mom/projects/'+projectId+'/engineering/boms/'+bomId+'/lines',{componentItemId,quantityPerOutput:quantity,scrapAllowancePercent:scrap})
   .subscribe({next:()=>{this.engineeringComponentQuantity.set(null);this.engineeringComponentScrap.set(0);this.notice.set('جزء ساختار مواد ثبت شد.');this.loadEngineering();},
    error:()=>this.notice.set('ثبت جزء انجام نشد؛ نسخه باید پیش‌نویس باشد و جزء تکراری نباشد.')});
 }
 approveEngineeringBom():void{
  const projectId=this.selectedProjectId(),bomId=this.engineeringSelectedBomId();
  if(!projectId||!bomId){this.notice.set('نسخه ساختار مواد را انتخاب کنید.');return;}
  if(!this.authRoles().some(x=>x==='Admin'||x==='Planner')){this.notice.set('تأیید نسخه ساختار مواد فقط با نقش مدیر یا برنامه‌ریز مجاز است.');return;}
  this.post('/api/umi-mom/projects/'+projectId+'/engineering/boms/'+bomId+'/approve',{})
   .subscribe({next:()=>{this.notice.set('نسخه ساختار مواد پس از کنترل اجزا و چرخه‌ها تأیید شد.');this.loadEngineering();},
    error:e=>{const code=e?.error?.error??'';this.notice.set(code==='engineering_bom_cycle_detected'?'چرخه بازگشتی در ساختار مواد شناسایی شد؛ تأیید ممکن نیست.':'تأیید نسخه انجام نشد؛ وجود اجزا و کامل بودن ساختار را بررسی کنید.');}});
 }
 calculateEngineeringExplosion():void{
  const projectId=this.selectedProjectId(),bomId=this.engineeringSelectedBomId(),output=this.engineeringExplosionOutputQuantity();
  if(!projectId||!bomId||output===null||output<=0){this.notice.set('نسخه تأییدشده و مقدار محصول معتبر را انتخاب کنید.');return;}
  this.post<EngineeringExplosionResult>('/api/umi-mom/projects/'+projectId+'/engineering/boms/'+bomId+'/explode',{outputQuantity:output})
   .subscribe({next:r=>{this.engineeringExplosionResult.set(r);this.notice.set('نیاز ناخالص مواد برای ساخت چندسطحی محاسبه شد.');},
    error:e=>{this.engineeringExplosionResult.set(null);const code=e?.error?.error??'';this.notice.set(code==='engineering_bom_cycle_or_depth_limit'?'چرخه یا عمق غیرمجاز در ساختار مواد وجود دارد.':'محاسبه نیاز مواد انجام نشد؛ نسخه باید تأییدشده باشد.');}});
 }
 removeEngineeringBomLine(lineId:string):void{
  const projectId=this.selectedProjectId(),bomId=this.engineeringSelectedBomId();
  if(!projectId||!bomId)return;
  this.http.delete('/api/umi-mom/projects/'+projectId+'/engineering/boms/'+bomId+'/lines/'+lineId,{headers:{'X-XSRF-TOKEN':this.csrfToken()}})
   .subscribe({next:()=>{this.notice.set('جزء از نسخه پیش‌نویس حذف شد.');this.loadEngineering();},error:()=>this.notice.set('حذف جزء انجام نشد؛ نسخه تأییدشده قابل تغییر نیست.')});
 }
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
   if(!this.authRoles().some(r=>r==='Planner'||r==='Admin')){this.notice.set('برای اعمال برنامه تأمین مالی، نقش برنامه‌ریز یا مدیر لازم است.');return;}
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
  addPlanningMachine():void{
  const used=new Set(this.planningMachines().map(x=>x.id));let n=1;while(used.has("M"+n))n++;
  this.planningMachines.update(items=>[...items,{id:"M"+n,windows:[]}]);
 }
 removePlanningMachine(index:number):void{
  const id=this.planningMachines()[index]?.id;if(!id)return;
  this.planningMachines.update(items=>items.filter((_,i)=>i!==index));
  this.planningOperations.update(items=>items.map(op=>{const durations={...op.machineDurations};delete durations[id];return {...op,machineDurations:durations};}));
 }
 updatePlanningMachineId(index:number,value:string):void{
  const id=value.trim();const items=this.planningMachines();const old=items[index]?.id;
  if(!old||!id||items.some((x,i)=>i!==index&&x.id===id))return;
  this.planningMachines.update(list=>list.map((x,i)=>i===index?{...x,id}:x));
  this.planningOperations.update(list=>list.map(op=>{const durations={...op.machineDurations};if(Object.prototype.hasOwnProperty.call(durations,old)){durations[id]=durations[old];delete durations[old];}return {...op,machineDurations:durations};}));
 }
 addPlanningWindow(machineIndex:number):void{
  this.planningMachines.update(list=>list.map((m,i)=>i===machineIndex?{...m,windows:[...m.windows,{start:null,end:null}]}:m));
 }
 removePlanningWindow(machineIndex:number,windowIndex:number):void{
  this.planningMachines.update(list=>list.map((m,i)=>i===machineIndex?{...m,windows:m.windows.filter((_,j)=>j!==windowIndex)}:m));
 }
 updatePlanningWindow(machineIndex:number,windowIndex:number,field:"start"|"end",value:number|null):void{
  this.planningMachines.update(list=>list.map((m,i)=>i===machineIndex?{...m,windows:m.windows.map((w,j)=>j===windowIndex?{...w,[field]:value}:w)}:m));
 }
 addPlanningOperation():void{
  const used=new Set(this.planningOperations().map(x=>x.id));let n=1;while(used.has("OP"+n))n++;
  const machineDurations:Record<string,number|null>={};for(const m of this.planningMachines())machineDurations[m.id]=null;
  this.planningOperations.update(items=>[...items,{id:"OP"+n,machineDurations,labor:null,energy:null,release:null}]);
 }
 removePlanningOperation(index:number):void{
  this.planningOperations.update(items=>items.filter((_,i)=>i!==index));
 }
 updatePlanningOperation(index:number,field:"id"|"labor"|"energy"|"release",value:string|number|null):void{
  if(field==="id"){
   const id=String(value??"").trim();if(!id||this.planningOperations().some((x,i)=>i!==index&&x.id===id))return;
   this.planningOperations.update(items=>items.map((x,i)=>i===index?{...x,id}:x));return;
  }
  const parsed=value===null||value===""?null:Number(value);
  this.planningOperations.update(items=>items.map((x,i)=>i===index?{...x,[field]:parsed}:x));
 }
 updatePlanningDuration(index:number,machineId:string,value:number|null):void{
  const parsed=value===null?null:Number(value);
  this.planningOperations.update(items=>items.map((x,i)=>i===index?{...x,machineDurations:{...x.machineDurations,[machineId]:parsed}}:x));
 }
   snapshotRows(key:string):any[]{const rows=this.organizationSnapshot()?.tables?.[key]?.rows;return Array.isArray(rows)?rows:[];}
 snapshotCount(key:string):number{const count=this.organizationSnapshot()?.counts?.[key];return typeof count==="number"?count:this.snapshotRows(key).length;}
 snapshotTruncated(key:string):boolean{return this.organizationSnapshot()?.tables?.[key]?.truncated===true;}
 loadPortalTablePage(tableKey:string,page:number):void{
  if(this.dataMode()!=='connected'||!this.portalMode())return;
  this.portalTablePageLoading.set(true);this.portalTablePageError.set('');
  this.http.get<any>('/api/umi-mom-organization-data/table/'+encodeURIComponent(tableKey),{params:{page:String(page),pageSize:String(this.portalTablePageSize())}}).pipe(catchError(error=>{
   this.portalTablePageLoading.set(false);this.portalTablePageError.set(error.status===403?'مجوز مشاهده این جدول وجود ندارد.':'دریافت صفحه داده ناموفق بود.');return of(null);
  })).subscribe(result=>{this.portalTablePageLoading.set(false);if(result){this.portalTablePage.set(result);this.portalPageJump.set(result.page??page);}});
 }
 setPortalTablePageSize(value:number|string):void{
  const size=Number(value);
  if(![50,100,250,500].includes(size))return;
  this.portalTablePageSize.set(size);
  const current=this.portalTablePage();
  if(current?.tableKey)this.loadPortalTablePage(current.tableKey,1);
 }
 async importAllPortalData():Promise<void>{
  const snapshot=this.organizationSnapshot();
  if(this.dataMode()!=='connected'||!this.portalMode()||!snapshot?.companyId||!snapshot?.tables){
   this.portalImportError.set('برای انتقال کامل، اتصال سازمانی و نشست معتبر پورتال لازم است.');
   return;
  }
  if(this.portalImportRunning())return;
  const pageSize=500;
  const tables=Object.entries(snapshot.tables).map(([key,value]:[string,any])=>({
   key,
   totalRows:Number(value?.totalCount??value?.count??value?.rows?.length??0),
   loadedRows:Array.isArray(value?.rows)?value.rows.length:0
  })).filter(item=>Number.isFinite(item.totalRows)&&item.totalRows>item.loadedRows);
  const totalRows=tables.reduce((sum,item)=>sum+item.totalRows,0);
  const totalPagesAll=tables.reduce((sum,item)=>sum+Math.ceil(item.totalRows/pageSize),0);
  const checkpointKey='umi-mom-portal-import:'+snapshot.companyId+':'+String(snapshot.snapshotHash??snapshot.generatedAtUtc??'latest');
  let checkpoint:{tableIndex:number;page:number;completedRows:number;completedPages:number}|null=null;
  try{
   const saved=localStorage.getItem(checkpointKey);
   if(saved)checkpoint=JSON.parse(saved);
  }catch{checkpoint=null;}
  if(checkpoint&&checkpoint.tableIndex===tables.length){
   localStorage.removeItem(checkpointKey);
   this.portalImportComplete.set(true);
   this.portalImportProgress.set({tableIndex:tables.length,tableCount:tables.length,currentTable:'تمام جدول‌ها',page:totalPagesAll,totalPages:totalPagesAll,completedRows:Math.min(totalRows,Math.max(0,checkpoint.completedRows)),totalRows,completedPages:Math.max(0,checkpoint.completedPages),totalPagesAll});
   this.notice.set('انتقال صفحه‌ای داده‌های سازمان پیش‌تر تکمیل شده است.');
   return;
  }
  let tableIndex=checkpoint&&Number.isInteger(checkpoint.tableIndex)&&checkpoint.tableIndex>=0&&checkpoint.tableIndex<tables.length?checkpoint.tableIndex:0;
  let page=checkpoint&&Number.isInteger(checkpoint.page)&&checkpoint.page>0?checkpoint.page:1;
  let completedRows=checkpoint&&Number.isFinite(checkpoint.completedRows)?Math.max(0,checkpoint.completedRows):0;
  let completedPages=checkpoint&&Number.isFinite(checkpoint.completedPages)?Math.max(0,checkpoint.completedPages):0;
  this.portalImportRunning.set(true);
  this.portalImportError.set('');
  this.portalImportComplete.set(false);
  try{
   for(;tableIndex<tables.length;tableIndex++){
    const table=tables[tableIndex];
    const totalPages=Math.ceil(table.totalRows/pageSize);
    const firstPage=page;
    for(page=firstPage;page<=totalPages;page++){
     this.portalImportProgress.set({tableIndex,tableCount:tables.length,currentTable:table.key,page,totalPages,completedRows,totalRows,completedPages,totalPagesAll});
     const result=await firstValueFrom(this.http.get<any>('/api/umi-mom-organization-data/table/'+encodeURIComponent(table.key),{params:{page:String(page),pageSize:String(pageSize)}}));
     if(!result||result.tableKey!==table.key||Number(result.page)!==page||Number(result.totalRows)!==table.totalRows||!Array.isArray(result.rows)){
      throw new Error('تعداد یا ساختار داده جدول «'+table.key+'» هنگام انتقال تغییر کرده است؛ تصویر داده را تازه‌سازی و دوباره ادامه دهید.');
     }
     const payload={
      source:'SabaWorkPortal',
      companyId:snapshot.companyId,
      generatedAtUtc:snapshot.generatedAtUtc,
      snapshotHash:snapshot.snapshotHash,
      snapshotHashScope:'complete-paged-import',
      tables:{[table.key]:{page:result.page,pageSize:result.pageSize,totalRows:result.totalRows,totalPages:result.totalPages,rows:result.rows,truncated:false}}
     };
     await firstValueFrom(this.post<any>('/api/umi-mom/organization-snapshot',payload));
     completedRows+=result.rows.length;
     completedPages++;
     const nextTableIndex=page<totalPages?tableIndex:tableIndex+1;
     const nextPage=page<totalPages?page+1:1;
     localStorage.setItem(checkpointKey,JSON.stringify({tableIndex:nextTableIndex,page:nextPage,completedRows,completedPages}));
     this.portalImportProgress.set({tableIndex,tableCount:tables.length,currentTable:table.key,page,totalPages,completedRows,totalRows,completedPages,totalPagesAll});
    }
    page=1;
   }
   localStorage.removeItem(checkpointKey);
   this.portalImportComplete.set(true);
   this.portalImportProgress.set({tableIndex:tables.length,tableCount:tables.length,currentTable:'تمام جدول‌ها',page:totalPagesAll,totalPages:totalPagesAll,completedRows,totalRows,completedPages,totalPagesAll});
   this.notice.set('انتقال صفحه‌ای داده‌های سازمان تکمیل شد: '+completedRows.toLocaleString('fa-IR')+' ردیف در '+tables.length.toLocaleString('fa-IR')+' جدول.');
  }catch(error:any){
   const detail=error?.error?.error??error?.message??'خطای نامشخص';
   this.portalImportError.set('انتقال متوقف شد؛ نقطه پیشرفت ذخیره شده و با اجرای دوباره همین عملیات ادامه می‌یابد. '+detail);
   this.notice.set('انتقال کامل داده‌ها متوقف شد؛ امکان ادامه از آخرین صفحه موفق وجود دارد.');
  }finally{
   this.portalImportRunning.set(false);
  }
 }
 goToPortalTablePage():void{
  const current=this.portalTablePage();
  const requested=Math.floor(Number(this.portalPageJump()));
  if(!current||!Number.isFinite(requested))return;
  const target=Math.min(Math.max(1,requested),Math.max(1,Number(current.totalPages)||1));
  this.loadPortalTablePage(current.tableKey,target);
 }
 exportPortalTablePageCsv():void{
  const page=this.portalTablePage();
  if(!page||!Array.isArray(page.rows)||!Array.isArray(page.columns))return;
  const quote=(value:unknown)=>{const raw=value===null||value===undefined?'':String(value);return '"'+raw.replace(/"/g,'""')+'"';};
  const csv=[page.columns.map(quote).join(','),...page.rows.map((row:any)=>page.columns.map((column:string)=>quote(row[column])).join(','))].join('\r\n');
  const blob=new Blob(['\uFEFF',csv],{type:'text/csv;charset=utf-8;'});
  const url=URL.createObjectURL(blob);
  const anchor=document.createElement('a');
  anchor.href=url;anchor.download='UMI-MOM-'+String(page.tableKey||'data').replace(/[^\p{L}\p{N}-]+/gu,'-')+'-page-'+page.page+'.csv';
  anchor.click();URL.revokeObjectURL(url);
 }
 printPortalTablePage():void{if(this.portalTablePage())window.print();}
 snapshotColumns(key:string):string[]{
  const preferred:Record<string,string[]>={"\u062a\u0648\u0644\u06cc\u062f\u002e\u0633\u0627\u062e\u062a\u0627\u0631\u005f\u0645\u0648\u0627\u062f":["Code","Name","Revision","Status","EffectiveFromUtc","EffectiveToUtc"],"\u062a\u0648\u0644\u06cc\u062f\u002e\u0627\u0642\u0644\u0627\u0645\u005f\u0633\u0627\u062e\u062a\u0627\u0631\u005f\u0645\u0648\u0627\u062f":["ParentItemId","ComponentItemId","Quantity","Unit","ScrapFactor"],"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0645\u0633\u06cc\u0631\u005f\u0639\u0645\u0644\u06cc\u0627\u062a":["OperationCode","OperationName","Sequence","WorkCenterId","SetupMinutes","RunMinutesPerUnit","IsActive"],"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0645\u0631\u0627\u06a9\u0632\u005f\u06a9\u0627\u0631\u06cc":["Code","Name","MinutesPerShift","ShiftsPerDay","WorkingDaysPerWeek","IsBottleneck","IsActive"],"\u062a\u0648\u0644\u06cc\u062f\u002e\u062f\u0633\u062a\u0648\u0631\u0647\u0627\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f":["OrderNumber","ProductItemId","PlannedQuantity","GoodQuantity","ScrapQuantity","ReworkQuantity","Status","PlannedStartUtc"],"\u062a\u0648\u0644\u06cc\u062f\u002e\u062e\u0631\u0648\u062c\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f":["ProductionOrderId","GoodQuantity","ScrapQuantity","ReworkQuantity","RecordedAtUtc"],"\u062a\u0648\u0644\u06cc\u062f\u002e\u0645\u0635\u0631\u0641\u005f\u0645\u0648\u0627\u062f":["ProductionOrderId","ItemId","Quantity","Unit","IssuedAtUtc"],"\u062a\u0648\u0644\u06cc\u062f\u002e\u0639\u0645\u0644\u06cc\u0627\u062a\u005f\u062b\u0628\u062a\u200c\u0634\u062f\u0647":["OperationCode","InputQuantity","GoodQuantity","ScrapQuantity","ReworkQuantity","LaborMinutes","MachineMinutes","DowntimeMinutes","EnergyKwh","StartedAtUtc","CompletedAtUtc"],"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u062a\u0642\u0627\u0636\u0627\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f":["DemandNumber","ProductItemId","Quantity","PlannedQuantity","DueAtUtc","Priority","Status"],"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0627\u062c\u0631\u0627\u06cc\u005f\u0628\u0631\u0646\u0627\u0645\u0647":["RunNumber","Status","StartedAtUtc","CompletedAtUtc","ObjectiveValue"],"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0646\u06cc\u0627\u0632\u005f\u0645\u0648\u0627\u062f":["ItemId","RequiredQuantity","AvailableQuantity","ShortageQuantity","RequiredAtUtc"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u062f\u0627\u0631\u0627\u06cc\u06cc\u200c\u0647\u0627":["AssetCode","Name","Category","Location","OperationalStatus","Criticality"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u062f\u0633\u062a\u0648\u0631\u06a9\u0627\u0631\u0647\u0627":["WorkOrderNumber","AssetId","Title","Priority","Status","ScheduledStartUtc","CompletedAtUtc"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u0631\u0648\u06cc\u062f\u0627\u062f\u0647\u0627\u06cc\u005f\u062a\u0648\u0642\u0641":["Reason","DowntimeCategory","StartedAtUtc","EndedAtUtc","DowntimeMinutes","ProductionImpactMinutes","CostAmount"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0647\u0627\u06cc\u005f\u067e\u06cc\u0634\u06af\u06cc\u0631\u0627\u0646\u0647":["PlanCode","AssetId","Name","FrequencyDays","NextDueAtUtc","IsActive"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u062a\u062d\u0644\u06cc\u0644\u005f\u0639\u0644\u062a\u005f\u0631\u06cc\u0634\u0647\u200c\u0627\u06cc":["Title","RootCause","Finding","CreatedAtUtc"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u0627\u0642\u062f\u0627\u0645\u0627\u062a\u005f\u0627\u0635\u0644\u0627\u062d\u06cc":["Title","RootCause","Action","Status","DueAtUtc","CompletedAtUtc"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u0642\u0637\u0639\u0627\u062a\u005f\u0645\u0635\u0631\u0641\u06cc":["AssetId","ItemId","Quantity","Unit","UsedAtUtc"],"\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u0634\u0627\u062e\u0635\u200c\u0647\u0627\u06cc\u005f\u0642\u0627\u0628\u0644\u06cc\u062a\u005f\u0627\u0637\u0645\u06cc\u0646\u0627\u0646":["Code","Name","Unit","TargetValue","IsActive"],"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0628\u0627\u0631\u005f\u0638\u0631\u0641\u06cc\u062a":["KpiCode","Value","PeriodStartUtc","PeriodEndUtc","RecordedAtUtc"],"\u062a\u0648\u0644\u06cc\u062f\u002e\u0647\u0632\u06cc\u0646\u0647\u200c\u0647\u0627\u06cc\u005f\u0648\u0627\u0642\u0639\u06cc":["ProductionOrderId","CostType","Amount","CurrencyCode","RecordedAtUtc"],"\u0645\u0627\u0644\u06cc\u002e\u0627\u0633\u0646\u0627\u062f\u005f\u062d\u0633\u0627\u0628\u062f\u0627\u0631\u06cc":["VoucherNumber","VoucherDate","Description","Status","TotalDebit","TotalCredit"],"\u0645\u0627\u0644\u06cc\u002e\u0627\u0642\u0644\u0627\u0645\u005f\u0627\u0633\u0646\u0627\u062f\u005f\u062d\u0633\u0627\u0628\u062f\u0627\u0631\u06cc":["VoucherId","AccountId","Debit","Credit","Description"],"\u0645\u0627\u0644\u06cc\u002e\u0645\u0631\u0627\u06a9\u0632\u005f\u0647\u0632\u06cc\u0646\u0647":["Code","Name","ParentId","IsActive"],"\u0645\u0627\u0644\u06cc\u002e\u0628\u0648\u062f\u062c\u0647\u200c\u0647\u0627":["Code","Name","BudgetAmount","CurrencyCode","FiscalYearId"],"\u062a\u0623\u0645\u06cc\u0646\u002e\u0633\u0641\u0627\u0631\u0634\u200c\u0647\u0627\u06cc\u005f\u062e\u0631\u06cc\u062f":["OrderNumber","SupplierName","Status","OrderDate","TotalAmount","CurrencyCode"],"\u062a\u0623\u0645\u06cc\u0646\u002e\u0631\u0633\u06cc\u062f\u0647\u0627\u06cc\u005f\u06a9\u0627\u0644\u0627":["ReceiptNumber","PurchaseOrderId","WarehouseId","ReceivedAtUtc","Status"],"\u0627\u0646\u0628\u0627\u0631\u002e\u06a9\u0627\u0644\u0627\u0647\u0627":["ItemCode","Name","Unit","CurrentStock","ReorderPoint","IsActive"],"\u0627\u0646\u0628\u0627\u0631\u002e\u0628\u0686\u200c\u0647\u0627":["BatchNumber","ItemId","Quantity","ReceivedAtUtc","ExpiryDate"],"\u0627\u0646\u0628\u0627\u0631\u002e\u06af\u0631\u062f\u0634\u005f\u06a9\u0627\u0644\u0627":["ItemId","WarehouseId","TransactionType","Quantity","Unit","OccurredAtUtc","Reference"],"\u0641\u0631\u0648\u0634\u002e\u0633\u0641\u0627\u0631\u0634\u200c\u0647\u0627":["OrderNumber","CustomerName","OrderDate","Status","TotalAmount","CurrencyCode"],"\u067e\u0631\u0648\u0698\u0647\u002e\u067e\u0631\u0648\u0698\u0647\u200c\u0647\u0627":["Code","Name","Status","StartDate","EndDate","BudgetAmount"],"\u067e\u0631\u0648\u0698\u0647\u002e\u0641\u0639\u0627\u0644\u06cc\u062a\u200c\u0647\u0627":["Code","Name","ProjectId","Status","StartDate","EndDate","ProgressPercent"]};
  preferred["\u062a\u0648\u0644\u06cc\u062f\u002e\u062a\u0635\u0627\u0648\u06cc\u0631\u005f\u0628\u0647\u0627\u06cc\u005f\u062a\u0645\u0627\u0645\u200c\u0634\u062f\u0647"]=["ProductItemId","ProductionOrderId","Quantity","TotalCost","UnitCost","CurrencyCode","CalculatedAtUtc"];
  preferred["\u062a\u0648\u0644\u06cc\u062f\u002e\u0627\u0642\u0644\u0627\u0645\u005f\u0628\u0647\u0627\u06cc\u005f\u062a\u0645\u0627\u0645\u200c\u0634\u062f\u0647"]=["CostingSnapshotId","CostType","Description","Quantity","UnitCost","TotalCost"];
  preferred["\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0628\u0627\u0631\u005f\u0638\u0631\u0641\u06cc\u062a"]=["WorkCenterId","PeriodStartUtc","PeriodEndUtc","PlannedMinutes","AvailableMinutes","LoadPercent"];
  const rows=this.snapshotRows(key);if(!rows.length)return preferred[key]??[];
  const available=Object.keys(rows[0]);const selected=(preferred[key]??available.slice(0,8)).filter(x=>available.includes(x));
  return selected.length?selected:available.slice(0,6);
 }
 translateField(field:string):string{
  const labels:Record<string,string>={Code:"\u06a9\u062f",Name:"\u0646\u0627\u0645",Title:"\u0639\u0646\u0648\u0627\u0646",Id:"\u0634\u0646\u0627\u0633\u0647",OrderNumber:"\u0634\u0645\u0627\u0631\u0647\u0020\u0633\u0641\u0627\u0631\u0634",DemandNumber:"\u0634\u0645\u0627\u0631\u0647\u0020\u062a\u0642\u0627\u0636\u0627",ProductItemId:"\u0634\u0646\u0627\u0633\u0647\u0020\u0645\u062d\u0635\u0648\u0644",ItemId:"\u0634\u0646\u0627\u0633\u0647\u0020\u06a9\u0627\u0644\u0627",ItemCode:"\u06a9\u062f\u0020\u06a9\u0627\u0644\u0627",ItemName:"\u0646\u0627\u0645\u0020\u06a9\u0627\u0644\u0627",ParentItemId:"\u0634\u0646\u0627\u0633\u0647\u0020\u0645\u062d\u0635\u0648\u0644\u0020\u0645\u0627\u062f\u0631",ComponentItemId:"\u0634\u0646\u0627\u0633\u0647\u0020\u062c\u0632\u0621",Quantity:"\u0645\u0642\u062f\u0627\u0631",PlannedQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u200c\u0634\u062f\u0647",GoodQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u0633\u0627\u0644\u0645",ScrapQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u0636\u0627\u06cc\u0639\u0627\u062a",ReworkQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u062f\u0648\u0628\u0627\u0631\u0647\u200c\u06a9\u0627\u0631\u06cc",Unit:"\u0648\u0627\u062d\u062f",Status:"\u0648\u0636\u0639\u06cc\u062a",Priority:"\u0627\u0648\u0644\u0648\u06cc\u062a",DueAtUtc:"\u0645\u0648\u0639\u062f\u0020\u062a\u062d\u0648\u06cc\u0644",PlannedStartUtc:"\u0634\u0631\u0648\u0639\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u200c\u0634\u062f\u0647",StartedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u0634\u0631\u0648\u0639",CompletedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u067e\u0627\u06cc\u0627\u0646",WorkDate:"\u0631\u0648\u0632\u0020\u06a9\u0627\u0631\u06cc",IsWorkingDay:"\u0631\u0648\u0632\u0020\u06a9\u0627\u0631\u06cc",AvailableMinutes:"\u062f\u0642\u0627\u06cc\u0642\u0020\u062f\u0631\u0020\u062f\u0633\u062a\u0631\u0633",WorkCenterId:"\u0645\u0631\u06a9\u0632\u0020\u06a9\u0627\u0631\u06cc",OperationCode:"\u06a9\u062f\u0020\u0639\u0645\u0644\u06cc\u0627\u062a",OperationName:"\u0646\u0627\u0645\u0020\u0639\u0645\u0644\u06cc\u0627\u062a",Sequence:"\u062a\u0631\u062a\u06cc\u0628",SetupMinutes:"\u0632\u0645\u0627\u0646\u0020\u0622\u0645\u0627\u062f\u0647\u200c\u0633\u0627\u0632\u06cc",RunMinutesPerUnit:"\u0632\u0645\u0627\u0646\u0020\u0633\u0627\u062e\u062a\u0020\u0647\u0631\u0020\u0648\u0627\u062d\u062f",MinutesPerShift:"\u062f\u0642\u06cc\u0642\u0647\u0020\u062f\u0631\u0020\u0634\u06cc\u0641\u062a",ShiftsPerDay:"\u0634\u06cc\u0641\u062a\u0020\u062f\u0631\u0020\u0631\u0648\u0632",WorkingDaysPerWeek:"\u0631\u0648\u0632\u0020\u06a9\u0627\u0631\u06cc\u0020\u062f\u0631\u0020\u0647\u0641\u062a\u0647",IsBottleneck:"\u06af\u0644\u0648\u06af\u0627\u0647",IsActive:"\u0641\u0639\u0627\u0644",InputQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u0648\u0631\u0648\u062f\u06cc",OutputQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u062e\u0631\u0648\u062c\u06cc",LaborMinutes:"\u062f\u0642\u0627\u06cc\u0642\u0020\u0646\u06cc\u0631\u0648\u06cc\u0020\u0627\u0646\u0633\u0627\u0646\u06cc",MachineMinutes:"\u062f\u0642\u0627\u06cc\u0642\u0020\u0645\u0627\u0634\u06cc\u0646",DowntimeMinutes:"\u062f\u0642\u0627\u06cc\u0642\u0020\u062a\u0648\u0642\u0641",ProductionImpactMinutes:"\u0627\u062b\u0631\u0020\u062a\u0648\u0642\u0641\u0020\u0628\u0631\u0020\u062a\u0648\u0644\u06cc\u062f",EnergyKwh:"\u0645\u0635\u0631\u0641\u0020\u0627\u0646\u0631\u0698\u06cc",CostAmount:"\u0645\u0628\u0644\u063a\u0020\u0647\u0632\u06cc\u0646\u0647",Revision:"\u0646\u0633\u062e\u0647",ScrapFactor:"\u0636\u0631\u06cc\u0628\u0020\u0636\u0627\u06cc\u0639\u0627\u062a",ProductionOrderId:"\u062f\u0633\u062a\u0648\u0631\u0020\u062a\u0648\u0644\u06cc\u062f",IssuedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u062d\u0648\u0627\u0644\u0647",TargetValue:"\u0645\u0642\u062f\u0627\u0631\u0020\u0647\u062f\u0641",CostingSnapshotId:"\u0646\u0633\u062e\u0647\u0020\u0628\u0647\u0627\u06cc\u0020\u062a\u0645\u0627\u0645\u200c\u0634\u062f\u0647",UnitCost:"\u0628\u0647\u0627\u06cc\u0020\u0648\u0627\u062d\u062f",TotalCost:"\u0628\u0647\u0627\u06cc\u0020\u06a9\u0644",PlannedMinutes:"\u062f\u0642\u0627\u06cc\u0642\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u200c\u0634\u062f\u0647",LoadPercent:"\u062f\u0631\u0635\u062f\u0020\u0628\u0627\u0631\u06af\u0630\u0627\u0631\u06cc",CalculatedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u0645\u062d\u0627\u0633\u0628\u0647",EffectiveFromUtc:"\u0634\u0631\u0648\u0639\u0020\u0627\u0639\u062a\u0628\u0627\u0631",EffectiveToUtc:"\u067e\u0627\u06cc\u0627\u0646\u0020\u0627\u0639\u062a\u0628\u0627\u0631",Amount:"\u0645\u0628\u0644\u063a",CurrencyCode:"\u0648\u0627\u062d\u062f\u0020\u067e\u0648\u0644",CostType:"\u0646\u0648\u0639\u0020\u0647\u0632\u06cc\u0646\u0647",RecordedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u062b\u0628\u062a",SupplierName:"\u062a\u0623\u0645\u06cc\u0646\u200c\u06a9\u0646\u0646\u062f\u0647",CustomerName:"\u0645\u0634\u062a\u0631\u06cc",OrderDate:"\u062a\u0627\u0631\u06cc\u062e\u0020\u0633\u0641\u0627\u0631\u0634",TotalAmount:"\u0645\u0628\u0644\u063a\u0020\u06a9\u0644",WarehouseId:"\u0627\u0646\u0628\u0627\u0631",ReceivedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u062f\u0631\u06cc\u0627\u0641\u062a",ReceiptNumber:"\u0634\u0645\u0627\u0631\u0647\u0020\u0631\u0633\u06cc\u062f",BatchNumber:"\u0634\u0645\u0627\u0631\u0647\u0020\u0628\u0686",ExpiryDate:"\u062a\u0627\u0631\u06cc\u062e\u0020\u0627\u0646\u0642\u0636\u0627",TransactionType:"\u0646\u0648\u0639\u0020\u06af\u0631\u062f\u0634",OccurredAtUtc:"\u0632\u0645\u0627\u0646\u0020\u0631\u0648\u06cc\u062f\u0627\u062f",Reference:"\u0645\u0631\u062c\u0639",AssetCode:"\u06a9\u062f\u0020\u062f\u0627\u0631\u0627\u06cc\u06cc",Category:"\u06af\u0631\u0648\u0647",Location:"\u0645\u062d\u0644",OperationalStatus:"\u0648\u0636\u0639\u06cc\u062a\u0020\u0628\u0647\u0631\u0647\u200c\u0628\u0631\u062f\u0627\u0631\u06cc",Criticality:"\u0627\u0647\u0645\u06cc\u062a",WorkOrderNumber:"\u0634\u0645\u0627\u0631\u0647\u0020\u062f\u0633\u062a\u0648\u0631\u06a9\u0627\u0631",AssetId:"\u062f\u0627\u0631\u0627\u06cc\u06cc",ScheduledStartUtc:"\u0634\u0631\u0648\u0639\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u200c\u0634\u062f\u0647",Reason:"\u0639\u0644\u062a",DowntimeCategory:"\u062f\u0633\u062a\u0647\u0020\u062a\u0648\u0642\u0641",EndedAtUtc:"\u0632\u0645\u0627\u0646\u0020\u067e\u0627\u06cc\u0627\u0646\u0020\u062a\u0648\u0642\u0641",FrequencyDays:"\u062a\u0646\u0627\u0648\u0628\u0020\u0631\u0648\u0632\u0627\u0646\u0647",NextDueAtUtc:"\u0633\u0631\u0631\u0633\u06cc\u062f\u0020\u0628\u0639\u062f\u06cc",RootCause:"\u0639\u0644\u062a\u0020\u0631\u06cc\u0634\u0647\u200c\u0627\u06cc",Action:"\u0627\u0642\u062f\u0627\u0645\u0020\u0627\u0635\u0644\u0627\u062d\u06cc",VoucherNumber:"\u0634\u0645\u0627\u0631\u0647\u0020\u0633\u0646\u062f",VoucherDate:"\u062a\u0627\u0631\u06cc\u062e\u0020\u0633\u0646\u062f",Description:"\u0634\u0631\u062d",TotalDebit:"\u062c\u0645\u0639\u0020\u0628\u062f\u0647\u06a9\u0627\u0631",TotalCredit:"\u062c\u0645\u0639\u0020\u0628\u0633\u062a\u0627\u0646\u06a9\u0627\u0631",VoucherId:"\u0633\u0646\u062f",AccountId:"\u062d\u0633\u0627\u0628",Debit:"\u0628\u062f\u0647\u06a9\u0627\u0631",Credit:"\u0628\u0633\u062a\u0627\u0646\u06a9\u0627\u0631",FiscalYearId:"\u0633\u0627\u0644\u0020\u0645\u0627\u0644\u06cc",BudgetAmount:"\u0645\u0628\u0644\u063a\u0020\u0628\u0648\u062f\u062c\u0647",ProgressPercent:"\u062f\u0631\u0635\u062f\u0020\u067e\u06cc\u0634\u0631\u0641\u062a",StartDate:"\u062a\u0627\u0631\u06cc\u062e\u0020\u0634\u0631\u0648\u0639",EndDate:"\u062a\u0627\u0631\u06cc\u062e\u0020\u067e\u0627\u06cc\u0627\u0646",ParentId:"\u0634\u0646\u0627\u0633\u0647\u0020\u0628\u0627\u0644\u0627\u062f\u0633\u062a",PlanCode:"\u06a9\u062f\u0020\u0628\u0631\u0646\u0627\u0645\u0647",Finding:"\u06cc\u0627\u0641\u062a\u0647",KpiCode:"\u06a9\u062f\u0020\u0634\u0627\u062e\u0635",Value:"\u0645\u0642\u062f\u0627\u0631\u0020\u0634\u0627\u062e\u0635",PeriodStartUtc:"\u0634\u0631\u0648\u0639\u0020\u062f\u0648\u0631\u0647",PeriodEndUtc:"\u067e\u0627\u06cc\u0627\u0646\u0020\u062f\u0648\u0631\u0647",CurrentStock:"\u0645\u0648\u062c\u0648\u062f\u06cc\u0020\u0641\u0639\u0644\u06cc",ReorderPoint:"\u0646\u0642\u0637\u0647\u0020\u0633\u0641\u0627\u0631\u0634",PurchaseOrderId:"\u0633\u0641\u0627\u0631\u0634\u0020\u062e\u0631\u06cc\u062f",RequiredQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u0645\u0648\u0631\u062f\u0646\u06cc\u0627\u0632",AvailableQuantity:"\u0645\u0642\u062f\u0627\u0631\u0020\u0645\u0648\u062c\u0648\u062f",ShortageQuantity:"\u06a9\u0633\u0631\u06cc\u0020\u0645\u0648\u0627\u062f",ObjectiveValue:"\u0645\u0642\u062f\u0627\u0631\u0020\u0647\u062f\u0641",JournalId:"شناسه سند حسابداری",JournalNumber:"شماره سند حسابداری",JournalDate:"تاریخ سند حسابداری",DocumentNumber:"شماره مدرک",DocumentDate:"تاریخ مدرک",FiscalYear:"سال مالی",FiscalPeriod:"دوره مالی",AccountCode:"کد حساب",AccountName:"نام حساب",ParentAccountId:"حساب بالادست",DebitAmount:"مبلغ بدهکار",CreditAmount:"مبلغ بستانکار",OpeningBalance:"مانده ابتدای دوره",ClosingBalance:"مانده پایان دوره",Balance:"مانده",ReferenceNumber:"شماره مرجع",Source:"منبع",VoucherType:"نوع سند",IsPosted:"ثبت قطعی",PostedAtUtc:"زمان ثبت قطعی",CostCenterId:"مرکز هزینه",ProjectId:"شناسه پروژه",CustomerId:"شناسه مشتری",SupplierId:"شناسه تأمین‌کننده",ExchangeRate:"نرخ ارز",TaxAmount:"مبلغ مالیات",NetAmount:"مبلغ خالص",GrossAmount:"مبلغ ناخالص",UnitPrice:"قیمت واحد",MovementType:"نوع گردش کالا",LotNumber:"شماره محموله",MinimumStock:"حداقل موجودی",MaximumStock:"حداکثر موجودی",OnHandQuantity:"موجودی در دسترس",ReservedQuantity:"مقدار رزروشده",CreatedAtUtc:"زمان ایجاد",UpdatedAtUtc:"زمان آخرین تغییر",ApprovedAtUtc:"زمان تأیید",DueDate:"تاریخ سررسید",MaturityDate:"تاریخ سررسید",PaymentDate:"تاریخ پرداخت",ReceiptDate:"تاریخ دریافت",InvoiceNumber:"شماره فاکتور",InvoiceDate:"تاریخ فاکتور",PaymentStatus:"وضعیت پرداخت",SettlementDate:"تاریخ تسویه",LineNumber:"شماره ردیف",TransactionDate:"تاریخ گردش",ReferenceType:"نوع مرجع",AccountType:"نوع حساب",NormalBalance:"ماهیت حساب"};
  return labels[field]??"\u0633\u0627\u06cc\u0631\u0020\u0627\u0637\u0644\u0627\u0639\u0627\u062a";
 }
 formatSnapshotValue(value:any,field:string="",tableKey:string=""):string{
  if(value===null||value===undefined||value==="")return "—";
  if(field==="Status"&&typeof value==="number"){
   const statusMap:Record<string,Record<number,string>>={"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u062a\u0642\u0627\u0636\u0627\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f":{1:"\u0628\u0627\u0632",2:"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u200c\u0634\u062f\u0647",3:"\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u0020\u062c\u0632\u0626\u06cc",4:"\u0644\u063a\u0648\u0634\u062f\u0647"}};
   return statusMap[tableKey]?.[value]??("\u0648\u0636\u0639\u06cc\u062a\u0020"+new Intl.NumberFormat("fa-IR").format(value));
  }
  if(typeof value==="boolean")return value?"\u0628\u0644\u0647":"\u062e\u06cc\u0631";
  if(typeof value==="number")return new Intl.NumberFormat("fa-IR").format(value);
  if(typeof value==="string"){
   if(field==="CurrencyCode"){const c:Record<string,string>={IRR:"\u0631\u06cc\u0627\u0644",USD:"\u062f\u0644\u0627\u0631",EUR:"\u06cc\u0648\u0631\u0648"};return c[value]??value;}
   if(field==="Unit"){const units:Record<string,string>={PCS:"\u0639\u062f\u062f",KG:"\u06a9\u06cc\u0644\u0648\u06af\u0631\u0645",TON:"\u062a\u0646",M:"\u0645\u062a\u0631",M2:"\u0645\u062a\u0631\u0020\u0645\u0631\u0628\u0639",M3:"\u0645\u062a\u0631\u0020\u0645\u06a9\u0639\u0628",L:"\u0644\u06cc\u062a\u0631"};return units[value]??value;}
   if(field.endsWith("Utc")||field.endsWith("Date")||field==="WorkDate"){
    const d=new Date(value);if(!Number.isNaN(d.getTime()))return value.includes("T")?d.toLocaleString("fa-IR-u-ca-persian",{year:"numeric",month:"2-digit",day:"2-digit",hour:"2-digit",minute:"2-digit"}):d.toLocaleDateString("fa-IR-u-ca-persian");
   }
   const translated=this.translateStatus(value);return translated!==value?translated:value;
  }
  return String(value);
 }
 emptySnapshotMessage():string{return this.dataMode()==="connected"?"در پایگاه سازمانی برای این بخش رکوردی ثبت نشده است.":"پایگاه مستقل ماژول فعال است؛ داده‌های این بخش را از مرکز داده وارد و به مجموعه داده متناظر نگاشت کنید.";}

 readonly industrialMetrics=computed(()=>{const rows=(key:string)=>this.snapshotRows(key);const sum=(list:any[],field:string)=>list.reduce((n:number,x:any)=>n+Number(x[field]??0),0);const ops=rows("\u062a\u0648\u0644\u06cc\u062f\u002e\u0639\u0645\u0644\u06cc\u0627\u062a\u005f\u062b\u0628\u062a\u200c\u0634\u062f\u0647");const input=sum(ops,"InputQuantity"),good=sum(ops,"GoodQuantity"),scrap=sum(ops,"ScrapQuantity"),rework=sum(ops,"ReworkQuantity"),labor=sum(ops,"LaborMinutes"),machine=sum(ops,"MachineMinutes"),downtime=sum(ops,"DowntimeMinutes"),energy=sum(ops,"EnergyKwh");const costRows=rows("\u062a\u0648\u0644\u06cc\u062f\u002e\u0647\u0632\u06cc\u0646\u0647\u200c\u0647\u0627\u06cc\u005f\u0648\u0627\u0642\u0639\u06cc");const cost=costRows.reduce((n:number,x:any)=>n+Number(x.Amount??x.CostAmount??0),0);return {orders:rows("\u062a\u0648\u0644\u06cc\u062f\u002e\u062f\u0633\u062a\u0648\u0631\u0647\u0627\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f").length,operationEntries:ops.length,input,good,scrap,rework,scrapRate:input>0?scrap/input:0,yieldRate:input>0?good/input:0,reworkRate:input>0?rework/input:0,laborHours:labor/60,machineHours:machine/60,downtimeHours:downtime/60,energyKwh:energy,cost,inventoryItems:rows("\u0627\u0646\u0628\u0627\u0631\u002e\u06a9\u0627\u0644\u0627\u0647\u0627").length,purchaseOrders:rows("\u062a\u0623\u0645\u06cc\u0646\u002e\u0633\u0641\u0627\u0631\u0634\u200c\u0647\u0627\u06cc\u005f\u062e\u0631\u06cc\u062f").length,goodsReceipts:rows("\u062a\u0623\u0645\u06cc\u0646\u002e\u0631\u0633\u06cc\u062f\u0647\u0627\u06cc\u005f\u06a9\u0627\u0644\u0627").length,assets:rows("\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u062f\u0627\u0631\u0627\u06cc\u06cc\u200c\u0647\u0627").length,maintenanceOrders:rows("\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u062f\u0633\u062a\u0648\u0631\u06a9\u0627\u0631\u0647\u0627").length,financeVouchers:rows("\u0645\u0627\u0644\u06cc\u002e\u0627\u0633\u0646\u0627\u062f\u005f\u062d\u0633\u0627\u0628\u062f\u0627\u0631\u06cc").length,workCenters:rows("\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0645\u0631\u0627\u06a9\u0632\u005f\u06a9\u0627\u0631\u06cc").length,boms:rows("\u062a\u0648\u0644\u06cc\u062f\u002e\u0633\u0627\u062e\u062a\u0627\u0631\u005f\u0645\u0648\u0627\u062f").length,projects:rows("\u067e\u0631\u0648\u0698\u0647\u002e\u067e\u0631\u0648\u0698\u0647\u200c\u0647\u0627").length};});
 formatMetric(value:number,digits=1):string{return new Intl.NumberFormat("fa-IR",{maximumFractionDigits:digits}).format(Number(value)||0);}
 barWidth(value:number,max:number):number{return max>0?Math.max(0,Math.min(100,(value/max)*100)):0;}
 snapshotTableSummaries():{name:string;count:number;truncated:boolean}[]{const tables=this.organizationSnapshot()?.tables??{};return Object.entries(tables).map(([name,value]:[string,any])=>({name,count:Number(value?.count??value?.rows?.length??0),truncated:value?.truncated===true}));}
 snapshotTruncatedCount():number{return this.snapshotTableSummaries().filter(x=>x.truncated).length;}

buildPlanningFromOrganization():void{
  const snapshot=this.organizationSnapshot();
  if(!snapshot){this.notice.set("\u0627\u0628\u062a\u062f\u0627\u0020\u062d\u0627\u0644\u062a\u0020\u0627\u062a\u0635\u0627\u0644\u0020\u0633\u0627\u0632\u0645\u0627\u0646\u06cc\u0020\u0648\u0020\u062f\u0631\u06cc\u0627\u0641\u062a\u0020\u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc\u0020\u067e\u0648\u0631\u062a\u0627\u0644\u0020\u0631\u0627\u0020\u0641\u0639\u0627\u0644\u0020\u06a9\u0646\u06cc\u062f\u002e");return;}
  const tables=snapshot.tables??{};
  const centers=(tables["\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0645\u0631\u0627\u06a9\u0632\u005f\u06a9\u0627\u0631\u06cc"]?.rows??[]).filter((x:any)=>x.IsActive!==false);
  const routes=(tables["\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u0645\u0633\u06cc\u0631\u005f\u0639\u0645\u0644\u06cc\u0627\u062a"]?.rows??[]).filter((x:any)=>x.IsActive!==false);
  const calendar=(tables["\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u062a\u0642\u0648\u06cc\u0645\u005f\u06a9\u0627\u0631\u06cc"]?.rows??[]).filter((x:any)=>x.IsWorkingDay===true&&Number(x.AvailableMinutes)>0).sort((a:any,b:any)=>String(a.WorkDate).localeCompare(String(b.WorkDate))).slice(0,240);
  const demands=(tables["\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u002e\u062a\u0642\u0627\u0636\u0627\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f"]?.rows??[]).filter((x:any)=>Number(x.Status)!==4&&Number(x.Quantity??0)>Number(x.PlannedQuantity??0));
  const orders=(tables["\u062a\u0648\u0644\u06cc\u062f\u002e\u062f\u0633\u062a\u0648\u0631\u0647\u0627\u06cc\u005f\u062a\u0648\u0644\u06cc\u062f"]?.rows??[]).filter((x:any)=>!x.CompletedAtUtc&&Number(x.PlannedQuantity??0)>Number(x.GoodQuantity??0)+Number(x.ScrapQuantity??0));
  const history=tables["\u062a\u0648\u0644\u06cc\u062f\u002e\u0639\u0645\u0644\u06cc\u0627\u062a\u005f\u062b\u0628\u062a\u200c\u0634\u062f\u0647"]?.rows??[];
  const workOrders=tables["\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u062f\u0633\u062a\u0648\u0631\u06a9\u0627\u0631\u0647\u0627"]?.rows??[];
  const downtime=tables["\u0646\u06af\u0647\u062f\u0627\u0631\u06cc\u002e\u0631\u0648\u06cc\u062f\u0627\u062f\u0647\u0627\u06cc\u005f\u062a\u0648\u0642\u0641"]?.rows??[];
  if(!centers.length||!routes.length||!calendar.length){this.notice.set("\u062a\u0642\u0648\u06cc\u0645\u0020\u06a9\u0627\u0631\u06cc\u060c\u0020\u0645\u0631\u0627\u06a9\u0632\u0020\u06a9\u0627\u0631\u06cc\u0020\u06cc\u0627\u0020\u0645\u0633\u06cc\u0631\u0647\u0627\u06cc\u0020\u0633\u0627\u062e\u062a\u0020\u062f\u0631\u0020\u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc\u0020\u067e\u0648\u0631\u062a\u0627\u0644\u0020\u06a9\u0627\u0645\u0644\u0020\u0646\u06cc\u0633\u062a\u0646\u062f\u002e");return;}
  const demand=demands.sort((a:any,b:any)=>(Number(b.Priority??0)-Number(a.Priority??0))||((a.DueAtUtc?Date.parse(a.DueAtUtc):Number.MAX_SAFE_INTEGER)-(b.DueAtUtc?Date.parse(b.DueAtUtc):Number.MAX_SAFE_INTEGER)))[0];
  const order=orders.sort((a:any,b:any)=>(a.PlannedStartUtc?Date.parse(a.PlannedStartUtc):0)-(b.PlannedStartUtc?Date.parse(b.PlannedStartUtc):0))[0];
  if(!demand&&!order){this.notice.set("\u0647\u06cc\u0686\u0020\u062a\u0642\u0627\u0636\u0627\u06cc\u0020\u0628\u0627\u0632\u0020\u06cc\u0627\u0020\u0633\u0641\u0627\u0631\u0634\u0020\u062a\u0648\u0644\u06cc\u062f\u0020\u0628\u0627\u0020\u0645\u0642\u062f\u0627\u0631\u0020\u0628\u0627\u0642\u06cc\u0645\u0627\u0646\u062f\u0647\u0020\u06cc\u0627\u0641\u062a\u0020\u0646\u0634\u062f\u002e");return;}
  const productId=Number(demand?.ProductItemId??order?.ProductItemId??0);
  const quantity=demand?Math.max(0,Number(demand.Quantity??0)-Number(demand.PlannedQuantity??0)):Math.max(0,Number(order?.PlannedQuantity??0)-Number(order?.GoodQuantity??0)-Number(order?.ScrapQuantity??0));
  const jobId=String(demand?.DemandNumber??order?.OrderNumber??"").trim();
  if(!productId||!quantity||!jobId){this.notice.set("\u0647\u06cc\u0686\u0020\u062a\u0642\u0627\u0636\u0627\u06cc\u0020\u0628\u0627\u0632\u0020\u06cc\u0627\u0020\u0633\u0641\u0627\u0631\u0634\u0020\u062a\u0648\u0644\u06cc\u062f\u0020\u0628\u0627\u0020\u0645\u0642\u062f\u0627\u0631\u0020\u0628\u0627\u0642\u06cc\u0645\u0627\u0646\u062f\u0647\u0020\u06cc\u0627\u0641\u062a\u0020\u0646\u0634\u062f\u002e");return;}
  const today=new Date();
  const productRoutes=routes.filter((r:any)=>Number(r.ProductItemId)===productId&&(!r.EffectiveToUtc||Date.parse(r.EffectiveToUtc)>=today.getTime()));
  const centersById=new Map<number,any>(centers.map((c:any)=>[Number(c.Id),c] as [number,any]));
  const validRoutes=productRoutes.filter((r:any)=>centersById.has(Number(r.WorkCenterId)));
  if(!validRoutes.length){this.notice.set("\u0628\u0631\u0627\u06cc\u0020\u0645\u062d\u0635\u0648\u0644\u0020\u0627\u0646\u062a\u062e\u0627\u0628\u200c\u0634\u062f\u0647\u0020\u0645\u0633\u06cc\u0631\u0020\u0633\u0627\u062e\u062a\u0020\u0641\u0639\u0627\u0644\u0020\u0648\u0020\u0645\u0639\u062a\u0628\u0631\u0020\u067e\u06cc\u062f\u0627\u0020\u0646\u0634\u062f\u002e");return;}
  const machineInfo=new Map<string,{machine:PlanningMachine;dailyMinutes:number;center:any}>();
  for(const center of centers){
   if(!validRoutes.some((r:any)=>Number(r.WorkCenterId)===Number(center.Id)))continue;
   const code=String(center.Code??center.Id);
   const shiftMinutes=Math.max(1,Number(center.MinutesPerShift)||480);
   const dailyLimit=shiftMinutes*Math.max(1,Number(center.ShiftsPerDay)||1);
   const assetId=Number(center.MaintenanceAssetId??0);
   const orderIds=new Set(workOrders.filter((w:any)=>assetId>0&&Number(w.AssetId)===assetId).map((w:any)=>Number(w.Id)));
   const machineDowntime=downtime.filter((d:any)=>orderIds.has(Number(d.WorkOrderId)));
   const dailyMinutes:number[]=[];
   const windows:{start:number;end:number}[]=[];
   let runStart:number|null=null;
   for(let i=0;i<calendar.length;i++){
    const day=calendar[i];
    const date=String(day.WorkDate).slice(0,10);
    const blocked=machineDowntime.some((d:any)=>{const start=String(d.StartedAtUtc??"").slice(0,10);const end=String(d.EndedAtUtc??d.StartedAtUtc??"").slice(0,10);return start&&end&&start<=date&&end>=date;});
    const minutes=blocked?0:Math.min(Number(day.AvailableMinutes)||0,dailyLimit);
    dailyMinutes.push(minutes);
    if(minutes>0&&runStart===null)runStart=i;
    if(minutes<=0&&runStart!==null){windows.push({start:runStart,end:i});runStart=null;}
   }
   if(runStart!==null)windows.push({start:runStart,end:calendar.length});
   const usable=dailyMinutes.filter(x=>x>0);
   if(!windows.length||!usable.length)continue;
   machineInfo.set(code,{machine:{id:code,windows},dailyMinutes:Math.max(1,Math.min(...usable)),center});
  }
  const groups=new Map<number,any[]>();
  for(const route of validRoutes){const sequence=Number(route.Sequence)||0;const group=groups.get(sequence)??[];group.push(route);groups.set(sequence,group);}
  const operations:PlanningOperation[]=[];
  let laborEstimatedCount=0;
  const usedCodes=new Set<string>();
  for(const [sequence,alternatives] of Array.from(groups.entries()).sort((a,b)=>a[0]-b[0])){
   const durations:Record<string,number|null>={};
   let maxDuration=1;
   let periodMinutes=1;
   for(const route of alternatives){
    const center=centersById.get(Number(route.WorkCenterId));
    if(!center)continue;
    const code=String(center.Code??center.Id);
    const info=machineInfo.get(code);
    if(!info)continue;
    const totalMinutes=Math.max(0,Number(route.SetupMinutes??0)+Number(route.RunMinutesPerUnit??0)*quantity);
    const duration=Math.max(1,Math.ceil(totalMinutes/info.dailyMinutes));
    durations[code]=Math.min(durations[code]??Number.MAX_SAFE_INTEGER,duration);
    maxDuration=Math.max(maxDuration,duration);
    periodMinutes=Math.max(periodMinutes,info.dailyMinutes);
    usedCodes.add(code);
   }
   if(!Object.keys(durations).length)continue;
   const operationCodes=Array.from(new Set(alternatives.map((r:any)=>String(r.OperationCode??"")).filter((x:string)=>x)));
   const past=history.filter((h:any)=>operationCodes.includes(String(h.OperationCode??""))&&Number(h.InputQuantity??0)>0);
   const inputTotal=past.reduce((n:number,h:any)=>n+Number(h.InputQuantity??0),0);
   const laborTotal=past.reduce((n:number,h:any)=>n+Number(h.LaborMinutes??0),0);
   const energyTotal=past.reduce((n:number,h:any)=>n+Number(h.EnergyKwh??0),0);
   const laborPerUnit=inputTotal>0?laborTotal/inputTotal:null;
   const energyPerUnit=inputTotal>0?energyTotal/inputTotal:null;
   if(laborPerUnit===null)laborEstimatedCount++;
   const labor=laborPerUnit!==null?Number((laborPerUnit*quantity/(maxDuration*periodMinutes)).toFixed(2)):1;
   const energy=energyPerUnit!==null?Number((energyPerUnit*quantity/maxDuration).toFixed(2)):null;
   const operationCode=operationCodes[0]||("OP"+sequence);
   operations.push({id:"OP"+sequence+"-"+operationCode,machineDurations:durations,labor,energy,release:0});
  }
  const machines=Array.from(machineInfo.values()).filter(x=>usedCodes.has(x.machine.id)).map(x=>x.machine);
  if(!operations.length||!machines.length){this.notice.set("\u0628\u0631\u0627\u06cc\u0020\u0645\u062d\u0635\u0648\u0644\u0020\u0627\u0646\u062a\u062e\u0627\u0628\u200c\u0634\u062f\u0647\u0020\u0645\u0633\u06cc\u0631\u0020\u0633\u0627\u062e\u062a\u0020\u0641\u0639\u0627\u0644\u0020\u0648\u0020\u0645\u0639\u062a\u0628\u0631\u0020\u067e\u06cc\u062f\u0627\u0020\u0646\u0634\u062f\u002e");return;}
  const horizon=calendar.length;
  this.planJobId.set(jobId);
  this.planTimeHorizon.set(horizon);
  this.planLaborCapacity.set(Math.max(1,...operations.map(x=>x.labor??1)));
  const knownEnergy=operations.filter(x=>x.energy!==null).map(x=>Number(x.energy));
  const energyEstimated=knownEnergy.length>0&&operations.some(x=>x.energy===null);
  if(energyEstimated){const estimate=Number((knownEnergy.reduce((n,x)=>n+x,0)/knownEnergy.length).toFixed(2));for(const operation of operations)if(operation.energy===null)operation.energy=estimate;}
  const hasEnergy=operations.every(x=>x.energy!==null);
  this.planEnergyCapacity.set(hasEnergy?Math.max(1,...operations.map(x=>x.energy??0)):null);
  const dueDate=demand?.DueAtUtc?String(demand.DueAtUtc).slice(0,10):"";
  const duePeriod=dueDate?calendar.filter((d:any)=>String(d.WorkDate).slice(0,10)<=dueDate).length:0;
  this.planDuePeriod.set(duePeriod>0&&duePeriod<=horizon?duePeriod:null);
  this.planningMachines.set(machines);
  this.planningOperations.set(operations);
  let note="\u0627\u0632\u0020\u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc\u0020\u067e\u0648\u0631\u062a\u0627\u0644\u060c\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u0020\u0627\u0648\u0644\u06cc\u0647\u0020\u0633\u0641\u0627\u0631\u0634\u0020"+jobId+"\u0020\u0633\u0627\u062e\u062a\u0647\u0020\u0634\u062f\u061b\u0020"+machines.length+"\u0020\u0645\u0631\u06a9\u0632\u0020\u06a9\u0627\u0631\u06cc\u0020\u0648\u0020"+operations.length+"\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0628\u0627\u0631\u06af\u0630\u0627\u0631\u06cc\u0020\u0634\u062f\u002e\u0020";
  if(laborEstimatedCount>0)note+=" "+laborEstimatedCount+" \u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0628\u062f\u0648\u0646\u0020\u0633\u0627\u0628\u0642\u0647\u0020\u0646\u06cc\u0631\u0648\u06cc\u0020\u0627\u0646\u0633\u0627\u0646\u06cc\u0020\u062f\u0627\u0634\u062a\u061b\u0020\u06cc\u06a9\u0020\u0627\u067e\u0631\u0627\u062a\u0648\u0631\u0020\u0628\u0631\u0627\u06cc\u0020\u0647\u0631\u0020\u0631\u0648\u0632\u0020\u06a9\u0627\u0631\u06cc\u0020\u0628\u0631\u0622\u0648\u0631\u062f\u0020\u0634\u062f\u002e";
  if(energyEstimated)note+=" \u0628\u0631\u0627\u06cc \u0639\u0645\u0644\u06cc\u0627\u062a \u0641\u0627\u0642\u062f \u0633\u0627\u0628\u0642\u0647\u060c \u0645\u06cc\u0627\u0646\u06af\u06cc\u0646 \u0645\u0635\u0631\u0641 \u0633\u0627\u06cc\u0631 \u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0647\u200c\u0639\u0646\u0648\u0627\u0646 \u0628\u0631\u0622\u0648\u0631\u062f \u0627\u0648\u0644\u06cc\u0647 \u0627\u0633\u062a\u0641\u0627\u062f\u0647 \u0634\u062f.";
  if(!hasEnergy)note+="\u0628\u0631\u0627\u06cc\u0020\u0628\u062e\u0634\u06cc\u0020\u0627\u0632\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0633\u0627\u0628\u0642\u0647\u0020\u0645\u0635\u0631\u0641\u0020\u0627\u0646\u0631\u0698\u06cc\u0020\u0648\u062c\u0648\u062f\u0020\u0646\u062f\u0627\u0631\u062f\u061b\u0020\u0645\u0642\u062f\u0627\u0631\u0020\u0627\u0646\u0631\u0698\u06cc\u0020\u0631\u0627\u0020\u062a\u06a9\u0645\u06cc\u0644\u0020\u06a9\u0646\u06cc\u062f\u002e";
  this.notice.set(note);
 }

runSchedule():void{
  const jobId=this.planJobId().trim(),horizon=this.planTimeHorizon(),labor=this.planLaborCapacity(),energy=this.planEnergyCapacity(),machines=this.planningMachines(),operations=this.planningOperations();
  if(!jobId||horizon===null||!Number.isInteger(horizon)||horizon<1||horizon>240||labor===null||labor<0||energy===null||energy<0){this.notice.set("\u0634\u0646\u0627\u0633\u0647\u0020\u0633\u0641\u0627\u0631\u0634\u060c\u0020\u0627\u0641\u0642\u0020\u0632\u0645\u0627\u0646\u06cc\u0020\u0648\u0020\u0638\u0631\u0641\u06cc\u062a\u0020\u0646\u06cc\u0631\u0648\u06cc\u0020\u0627\u0646\u0633\u0627\u0646\u06cc\u0020\u0648\u0020\u0627\u0646\u0631\u0698\u06cc\u0020\u0631\u0627\u0020\u0628\u0627\u0020\u0645\u0642\u0627\u062f\u06cc\u0631\u0020\u0645\u0639\u062a\u0628\u0631\u0020\u0648\u0627\u0631\u062f\u0020\u06a9\u0646\u06cc\u062f\u002e");return;}
  if(!machines.length||!operations.length){this.notice.set("\u0628\u0631\u0627\u06cc\u0020\u0632\u0645\u0627\u0646\u200c\u0628\u0646\u062f\u06cc\u060c\u0020\u062f\u0633\u062a\u200c\u06a9\u0645\u0020\u06cc\u06a9\u0020\u0645\u0627\u0634\u06cc\u0646\u0020\u0648\u0020\u06cc\u06a9\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0648\u0627\u0642\u0639\u06cc\u0020\u0644\u0627\u0632\u0645\u0020\u0627\u0633\u062a\u002e");return;}
  if(new Set(machines.map(x=>x.id)).size!==machines.length||machines.some(x=>!x.id.trim())){this.notice.set("\u0634\u0646\u0627\u0633\u0647\u0020\u0645\u0627\u0634\u06cc\u0646\u200c\u0647\u0627\u0020\u0628\u0627\u06cc\u062f\u0020\u06cc\u06a9\u062a\u0627\u0020\u0648\u0020\u063a\u06cc\u0631\u062e\u0627\u0644\u06cc\u0020\u0628\u0627\u0634\u062f\u002e");return;}
  if(new Set(operations.map(x=>x.id)).size!==operations.length||operations.some(x=>!x.id.trim())){this.notice.set("\u0634\u0646\u0627\u0633\u0647\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u200c\u0647\u0627\u0020\u0628\u0627\u06cc\u062f\u0020\u06cc\u06a9\u062a\u0627\u0020\u0648\u0020\u063a\u06cc\u0631\u062e\u0627\u0644\u06cc\u0020\u0628\u0627\u0634\u062f\u002e");return;}
  const usedMachines=new Set<string>();const payloadOperations:any[]=[];
  for(const op of operations){
   const eligible:Record<string,number>={};
   for(const machine of machines){const duration=op.machineDurations[machine.id];if(duration!==null&&duration!==undefined){if(!Number.isInteger(duration)||duration<=0){this.notice.set("\u0645\u062f\u062a\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0631\u0648\u06cc\u0020\u0647\u0631\u0020\u0645\u0627\u0634\u06cc\u0646\u0020\u0628\u0627\u06cc\u062f\u0020\u0639\u062f\u062f\u0020\u0635\u062d\u06cc\u062d\u0020\u0645\u062b\u0628\u062a\u0020\u0628\u0627\u0634\u062f\u002e");return;}eligible[machine.id]=duration;usedMachines.add(machine.id);}}
   if(!Object.keys(eligible).length){this.notice.set("\u0628\u0631\u0627\u06cc\u0020\u0647\u0631\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u062f\u0633\u062a\u200c\u06a9\u0645\u0020\u06cc\u06a9\u0020\u0645\u0627\u0634\u06cc\u0646\u0020\u0645\u062c\u0627\u0632\u0020\u0648\u0020\u0645\u062f\u062a\u0020\u0627\u0646\u062c\u0627\u0645\u0020\u062a\u0639\u06cc\u06cc\u0646\u0020\u06a9\u0646\u06cc\u062f\u002e");return;}
   if(op.labor===null||op.energy===null||op.release===null||op.labor<0||op.energy<0||!Number.isInteger(op.release)||op.release<0||op.release>=horizon){this.notice.set("\u0646\u06cc\u0631\u0648\u06cc\u0020\u0627\u0646\u0633\u0627\u0646\u06cc\u060c\u0020\u0627\u0646\u0631\u0698\u06cc\u0020\u0648\u0020\u062f\u0648\u0631\u0647\u0020\u0622\u0632\u0627\u062f\u0633\u0627\u0632\u06cc\u0020\u0647\u0631\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0628\u0627\u06cc\u062f\u0020\u0645\u0639\u062a\u0628\u0631\u0020\u0648\u0020\u06a9\u0627\u0645\u0644\u0020\u0628\u0627\u0634\u062f\u002e");return;}
   payloadOperations.push({operation_id:op.id,eligible_machines:eligible,labor_per_period:op.labor,energy_per_period:op.energy,release_period:op.release});
  }
  const machineCalendars:Record<string,{start:number;end:number}[]>={};
  for(const machine of machines.filter(x=>usedMachines.has(x.id))){
   if(!machine.windows.length){this.notice.set("\u0628\u0631\u0627\u06cc\u0020\u0645\u0627\u0634\u06cc\u0646\u0020"+machine.id+"\u0020\u0647\u06cc\u0686\u0020\u0628\u0627\u0632\u0647\u0020\u062f\u0633\u062a\u0631\u0633\u200c\u067e\u0630\u06cc\u0631\u06cc\u0020\u062a\u0639\u0631\u06cc\u0641\u0020\u0646\u0634\u062f\u0647\u0020\u0627\u0633\u062a\u002e");return;}
   const windows=machine.windows.map(w=>({start:w.start,end:w.end})).sort((a,b)=>(a.start??-1)-(b.start??-1));
   for(let i=0;i<windows.length;i++){const w=windows[i];if(w.start===null||w.end===null||!Number.isInteger(w.start)||!Number.isInteger(w.end)||w.start<0||w.end<=w.start||w.end>horizon){this.notice.set("\u0628\u0627\u0632\u0647\u0020\u06a9\u0627\u0631\u06cc\u0020\u0645\u0627\u0634\u06cc\u0646\u0020"+machine.id+"\u0020\u0646\u0627\u0645\u0639\u062a\u0628\u0631\u0020\u0627\u0633\u062a\u061b\u0020\u0634\u0631\u0648\u0639\u0020\u0648\u0020\u067e\u0627\u06cc\u0627\u0646\u0020\u0628\u0627\u06cc\u062f\u0020\u062f\u0631\u0020\u0627\u0641\u0642\u0020\u0632\u0645\u0627\u0646\u06cc\u0020\u0642\u0631\u0627\u0631\u0020\u06af\u06cc\u0631\u0646\u062f\u002e");return;}if(i>0&&windows[i-1].end! > w.start){this.notice.set("\u0628\u0627\u0632\u0647\u200c\u0647\u0627\u06cc\u0020\u06a9\u0627\u0631\u06cc\u0020\u0645\u0627\u0634\u06cc\u0646\u0020"+machine.id+"\u0020\u0646\u0628\u0627\u06cc\u062f\u0020\u0647\u0645\u200c\u067e\u0648\u0634\u0627\u0646\u06cc\u0020\u062f\u0627\u0634\u062a\u0647\u0020\u0628\u0627\u0634\u0646\u062f\u002e");return;}}
   machineCalendars[machine.id]=windows as {start:number;end:number}[];
  }
  const job:any={job_id:jobId,operations:payloadOperations};if(this.planDuePeriod()!==null){if(!Number.isInteger(this.planDuePeriod())||this.planDuePeriod()! < 1||this.planDuePeriod()! > horizon){this.notice.set("\u0645\u0648\u0639\u062f\u0020\u062a\u062d\u0648\u06cc\u0644\u0020\u0628\u0627\u06cc\u062f\u0020\u062f\u0631\u0020\u0645\u062d\u062f\u0648\u062f\u0647\u0020\u0627\u0641\u0642\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u0020\u0628\u0627\u0634\u062f\u002e");return;}job.due_period=this.planDuePeriod();}
  const payload={jobs:[job],time_horizon:horizon,labor_capacity_per_period:labor,energy_capacity_per_period:energy,machine_calendars:machineCalendars,time_limit_seconds:this.planTimeLimit()};
  this.planningRequestJson.set(JSON.stringify(payload));this.scheduleResult.set(null);this.saving.set(true);
  this.post<any>("/api/umi-mom/planning/schedules",payload).subscribe({next:r=>{const result=r.result??r;this.scheduleResult.set(result);this.saving.set(false);this.notice.set("\u0628\u0631\u0646\u0627\u0645\u0647\u0020\u0632\u0645\u0627\u0646\u200c\u0628\u0646\u062f\u06cc\u0020\u0628\u0627\u0020\u0627\u0639\u062a\u0628\u0627\u0631\u0633\u0646\u062c\u06cc\u0020\u0645\u0633\u062a\u0642\u0644\u0020\u0645\u062d\u0627\u0633\u0628\u0647\u0020\u0634\u062f\u061b\u0020\u0637\u0648\u0644\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u0020"+result.makespan+"\u0020\u062f\u0648\u0631\u0647\u0020\u0627\u0633\u062a\u002e");this.loadScheduleRuns();},error:e=>{this.saving.set(false);this.scheduleResult.set(null);this.notice.set(e.status===422?"\u0628\u0627\u0020\u0645\u062d\u062f\u0648\u062f\u06cc\u062a\u200c\u0647\u0627\u06cc\u0020\u0641\u0639\u0644\u06cc\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u0020\u0642\u0627\u0628\u0644\u0020\u0627\u062c\u0631\u0627\u0020\u0646\u06cc\u0633\u062a\u061b\u0020\u0638\u0631\u0641\u06cc\u062a\u0020\u0645\u0646\u0627\u0628\u0639\u060c\u0020\u0645\u0627\u0634\u06cc\u0646\u200c\u0647\u0627\u06cc\u0020\u0645\u062c\u0627\u0632\u0020\u0648\u0020\u062a\u0642\u0648\u06cc\u0645\u0020\u06a9\u0627\u0631\u06cc\u0020\u0631\u0627\u0020\u0628\u0627\u0632\u0628\u06cc\u0646\u06cc\u0020\u06a9\u0646\u06cc\u062f\u002e":e.status===503?"\u0645\u0648\u062a\u0648\u0631\u0020\u0628\u0647\u06cc\u0646\u0647\u200c\u0633\u0627\u0632\u06cc\u0020\u062f\u0631\u0020\u062f\u0633\u062a\u0631\u0633\u0020\u0646\u06cc\u0633\u062a\u061b\u0020\u0627\u0631\u062a\u0628\u0627\u0637\u0020\u0633\u0631\u0648\u06cc\u0633\u0020\u0632\u0645\u0627\u0646\u200c\u0628\u0646\u062f\u06cc\u0020\u0631\u0627\u0020\u0628\u0631\u0631\u0633\u06cc\u0020\u06a9\u0646\u06cc\u062f\u002e":"\u062b\u0628\u062a\u0020\u0628\u0631\u0646\u0627\u0645\u0647\u0020\u0632\u0645\u0627\u0646\u200c\u0628\u0646\u062f\u06cc\u0020\u0627\u0646\u062c\u0627\u0645\u0020\u0646\u0634\u062f\u061b\u0020\u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627\u0020\u06cc\u0627\u0020\u062f\u0633\u062a\u0631\u0633\u06cc\u0020\u0631\u0627\u0020\u0628\u0631\u0631\u0633\u06cc\u0020\u06a9\u0646\u06cc\u062f\u002e");}});
 }

 scoreOpportunity():void{
  if(!this.oppCode().trim()||!this.oppTitle().trim()||!this.oppProduct().trim()||!this.oppSegment().trim()||!this.oppRegion().trim()||!this.oppUnit().trim()||!this.oppCurrency().trim()){this.notice.set('\u0634\u0646\u0627\u0633\u0647\u060c \u0645\u062d\u0635\u0648\u0644\u060c \u0628\u0627\u0632\u0627\u0631\u060c \u0645\u0646\u0637\u0642\u0647\u060c \u0648\u0627\u062d\u062f \u0648 \u0627\u0631\u0632 \u0641\u0631\u0635\u062a \u0631\u0627 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.');return;}
  if(this.oppCalibrationStatus()==='VALIDATED'&&(this.oppWinProbability()===null||this.oppHorizonDays()===null||!this.oppModelVersion().trim())){this.notice.set('\u0627\u062d\u062a\u0645\u0627\u0644 \u0628\u0631\u062f \u0641\u0642\u0637 \u0628\u0627 \u0645\u062f\u0644 \u06a9\u0627\u0644\u06cc\u0628\u0631\u0647\u200c\u0634\u062f\u0647\u060c \u0627\u0641\u0642 \u0648 \u0646\u0633\u062e\u0647 \u0645\u062f\u0644 \u0642\u0627\u0628\u0644 \u0627\u0633\u062a.');return;}
  this.saving.set(true);
  const payload={code:this.oppCode(),title:this.oppTitle(),productCode:this.oppProduct(),marketSegment:this.oppSegment(),regionCode:this.oppRegion(),unitCode:this.oppUnit(),currencyCode:this.oppCurrency(),expectedQuantity:this.oppQuantity(),expectedNetUnitPrice:this.oppPrice(),variableUnitCost:this.oppVariableCost(),incrementalCostIfWon:this.oppIncrementalCost(),acquisitionCost:this.oppAcquisitionCost(),winProbability:this.oppCalibrationStatus()==='VALIDATED'?this.oppWinProbability():null,winProbabilityHorizonDays:this.oppCalibrationStatus()==='VALIDATED'?this.oppHorizonDays():null,probabilityCalibrationStatus:this.oppCalibrationStatus(),probabilityModelVersion:this.oppCalibrationStatus()==='VALIDATED'?this.oppModelVersion():null,capacityStatus:this.oppCapacityStatus(),riskScore:this.oppRisk(),urgencyScore:this.oppUrgency(),dataQualityScore:this.oppDataQuality(),hardBlocker:this.oppHardBlocker()};
  this.post<{id:string;code:string;version:number}>('/api/umi-mom/market/opportunities',payload).subscribe({next:o=>this.post<any>('/api/umi-mom/market/opportunities/'+o.id+'/score',{}).subscribe({next:r=>{this.opportunityScore.set(r);this.saving.set(false);this.notice.set('\u0646\u0633\u062e\u0647 \u0627\u0645\u062a\u06cc\u0627\u0632\u062f\u0647\u06cc \u0641\u0631\u0635\u062a \u062b\u0628\u062a \u0634\u062f\u061b \u0627\u0645\u062a\u06cc\u0627\u0632 APS \u0628\u0647 \u062f\u0644\u06cc\u0644 \u0646\u0628\u0648\u062f \u0648\u0632\u0646 \u0645\u0635\u0648\u0628 \u0645\u062d\u0627\u0633\u0628\u0647 \u0646\u0634\u062f.');},error:()=>{this.saving.set(false);this.notice.set('\u0627\u0645\u062a\u06cc\u0627\u0632\u062f\u0647\u06cc \u0641\u0631\u0635\u062a \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f.')}}),error:()=>{this.saving.set(false);this.notice.set('\u062b\u0628\u062a \u0641\u0631\u0635\u062a \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f.')}});
 } loadConnectors():void{this.http.get<any[]>('/api/umi-mom/connectors').pipe(catchError(()=>of([]))).subscribe(x=>{this.connectorProfiles.set(x);if(this.connectorProfileId()===null&&x.length>0)this.connectorProfileId.set(x[0].id);if(this.connectorProfileId()!==null){this.loadConnectorSnapshots();if(this.dataMode()==='independent')this.loadOrganizationSnapshot();}else if(this.dataMode()==='independent'){this.organizationSnapshot.set(null);this.snapshotLoading.set(false);}});}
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
  this.post<any>('/api/umi-mom/connectors/'+id+'/import',{schema:this.connectorImportSchema(),table:this.connectorImportTable(),columns,rowLimit:this.connectorRowLimit(),targetKey:this.connectorImportTargetKey()||null}).subscribe({next:r=>{this.notice.set('\u0627\u0633\u0646\u067e\u200c\u0634\u0627\u062a \u0645\u0646\u0628\u0639 \u0628\u0627 \u062d\u0642 \u062e\u0648\u0627\u0646\u062f\u0646 \u0648 \u0647\u0634 \u0645\u0646\u0628\u0639 \u062b\u0628\u062a \u0634\u062f.');this.loadConnectorSnapshots();this.loadOrganizationSnapshot();},error:()=>this.notice.set('\u0648\u0627\u0631\u062f\u0633\u0627\u0632\u06cc \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f\u061b \u062c\u062f\u0648\u0644/\u0633\u062a\u0648\u0646 \u0628\u0627\u06cc\u062f \u062f\u0631 Allowlist \u0628\u0627\u0634\u062f.')});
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
