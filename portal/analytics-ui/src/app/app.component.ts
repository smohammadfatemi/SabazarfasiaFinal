import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { BaseChartDirective } from 'ng2-charts';
import { ChartData, ChartOptions } from 'chart.js';

type Metric = { label: string; value: number | null; unit?: string; href?: string; tone?: string };
type DashboardGroup = { key: string; title: string; subtitle: string; summary?: string; metrics: Metric[] };
type Trend = { month: number; monthLabel: string; netSales: number | null; costOfGoodsSold: number | null; operatingProfit: number | null; previousYearNetSales: number | null; previousYearCostOfGoodsSold: number | null; previousYearOperatingProfit: number | null };
type OpTrend = { month: number; monthLabel: string; productionCurrent: number; productionPrevious: number; purchaseCurrent: number; purchasePrevious: number; salesCurrent: number; salesPrevious: number; requestsCurrent: number; requestsPrevious: number };
type TadbirMonth = { month: number; monthLabel: string; invoiceCount: number; invoiceTotal: number; discountTotal: number };
type TadbirCustomer = { customerId: number; customerName: string; invoiceCount: number; invoiceTotal: number };
type TadbirProduct = { productCode: string; productName: string; quantity: number; netSales: number };
type Ratio = { code: string; name: string; value: number | null; unit: string; isAvailable: boolean; category: string; interpretation?: string; unavailableReason?: string; formula?: string };
type ExecutiveRatio = { code: string; name: string; value: number | null; unit: string; isAvailable: boolean; category?: string; interpretation?: string; formula?: string };
type RequestStats = { total: number; completed: number; inProgress: number; overdue: number; blocked: number; pending: number; completedPercent: number; pendingPercent: number; overduePercent: number; refreshedAt?: string };
type DashboardRequestStatus = { status: string; count: number };
type DashboardProductionStatus = { label: string; count: number; percent: number };
type DashboardPersonnelStatus = { label: string; count: number };
type DashboardRecentRequest = { code: string; subject: string; department: string; status: string; priority: string; createdAtPersian: string };
type DashboardHeavyTransaction = { id: number; number: string; amount: number; postedAtPersian: string; description: string };
type DashboardAlert = { title: string; description: string; href: string; tone: 'warning' | 'danger'; count?: number };
type ExecutiveKpi = { key: string; label: string; value: number | null; unit: string; href: string; tone: string; currency: boolean; comparison: string };
type AnalyticsPayload = {
  page: string; fiscalYear?: number; previousFiscalYear?: number; throughMonth?: number; refreshedAt?: string;
  metrics?: Metric[]; domainGroups?: DashboardGroup[]; financialTrend?: Trend[]; operationalTrend?: OpTrend[];
  tadbirMonthlySales?: TadbirMonth[]; tadbirTopCustomers?: TadbirCustomer[]; tadbirTopProducts?: TadbirProduct[];
  dataQuality?: { financeReady: boolean; totalJournals?: number; postedJournals: number; unbalancedPostedJournals: number; salesConnected: boolean; refreshedAt?: string };
  executiveRatios?: ExecutiveRatio[]; requestStats?: { total: number; open: number; critical: number; unassigned: number };
  requestStatuses?: DashboardRequestStatus[]; recentRequests?: DashboardRecentRequest[];
  productionStatusBreakdown?: DashboardProductionStatus[]; personnelStatusBreakdown?: DashboardPersonnelStatus[];
  projectStats?: { activeProjects: number; openTasks: number; overdueTasks: number; followUpsToday: number; overdueFollowUps: number; openOpportunities: number; weightedPipeline: number; currencyCode: string };
  managementDecisions?: { pendingCommercialApprovals: number; pendingFinanceApprovals: number };
  productionMetrics?: { openOrders: number; inProgressOrders: number; approvedBoms: number; qualityHoldOrders: number; goodQuantitySummary: string; scrapQuantitySummary: string; yieldSummary: string };
  personnelMetrics?: { total: number; active: number; former: number; statusReview: number; newHiresLast30Days: number };
  financeSnapshot?: { totalAssets: number; totalLiabilities: number; totalEquity: number; netSales: number; costOfGoodsSold: number; netProfit: number } | null;
  financialSnapshotStatus?: string; heavyTransactions?: DashboardHeavyTransaction[]; heavyTransactionThresholdRial?: number;
  monthComparison?: { currentMonthLabel: string; previousMonthLabel: string; productionCurrent: number; productionPrevious: number; purchaseCurrent: number; purchasePrevious: number; salesCurrent: number; salesPrevious: number; requestsCurrent: number; requestsPrevious: number } | null;
  ratios?: Ratio[]; availableRatioCount?: number; unavailableRatioCount?: number; overview?: boolean; selectedCategoryLabel?: string; previousPeriodLabel?: string; mappingFiscalPeriodId?: number; category?: string; fiscalPeriodId?: number; showUnavailable?: boolean; categoryOptions?: { key: string; label: string; count: number }[];
  postedJournalsThisPeriod?: number; monthlyJournalCounts?: { month: number; name: string; count: number }[]; monthlyJournalMaximum?: number;
  totalCount?: number; activeCount?: number; onLeaveCount?: number; suspendedCount?: number; inactiveCount?: number; terminatedCount?: number; pendingReviewCount?: number;
  departments?: { name: string; count: number }[]; hiringTrend?: { label: string; count: number }[];
  fromDate?: string; toDate?: string; totalOpeningDebit?: number; totalOpeningCredit?: number; totalPeriodDebit?: number; totalPeriodCredit?: number; totalDebitBalance?: number; totalCreditBalance?: number;
  rows?: { accountId: number; code: string; name: string; debitBalance: number; creditBalance: number }[];
  projectDays?: number; ganttPhases?: { name: string; offsetDays: number; durationDays: number; progressPercent: number }[];
  total?: number; completed?: number; inProgress?: number; overdue?: number; blocked?: number; pending?: number; completedPercent?: number; pendingPercent?: number; overduePercent?: number;
};

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [BaseChartDirective],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent implements OnInit {
  private readonly changeDetector = inject(ChangeDetectorRef);
  readonly dashboardReportNavLabel = '\u06af\u0632\u0627\u0631\u0634\u200c\u0647\u0627\u06cc \u0645\u062f\u06cc\u0631\u06cc\u062a\u06cc';
  readonly dashboardReportLinks = [
    { href: '#report-summary', label: '\u0646\u0645\u0627\u06cc \u06a9\u0644\u06cc' },
    { href: '#report-sales', label: '\u0641\u0631\u0648\u0634 \u0648 \u0645\u0634\u062a\u0631\u06cc\u0627\u0646' },
    { href: '#report-finance', label: '\u0645\u0627\u0644\u06cc \u0648 \u0628\u0648\u062f\u062c\u0647' },
    { href: '#report-operations', label: '\u0639\u0645\u0644\u06cc\u0627\u062a \u0648 \u062a\u0648\u0644\u06cc\u062f' },
    { href: '#report-people', label: '\u0645\u0646\u0627\u0628\u0639 \u0627\u0646\u0633\u0627\u0646\u06cc' },
    { href: '#report-projects', label: '\u067e\u0631\u0648\u0698\u0647\u200c\u0647\u0627 \u0648 \u0639\u0645\u0644\u06a9\u0631\u062f' },
    { href: '#report-service', label: '\u062e\u062f\u0645\u0627\u062a \u0648 \u062f\u0631\u062e\u0648\u0627\u0633\u062a\u200c\u0647\u0627' },
    { href: '#report-risks', label: '\u0631\u06cc\u0633\u06a9 \u0648 \u0647\u0634\u062f\u0627\u0631\u0647\u0627' },
    { href: '#report-charts', label: '\u0646\u0645\u0648\u062f\u0627\u0631\u0647\u0627\u06cc \u062a\u062d\u0644\u06cc\u0644\u06cc' },
    { href: '#report-chart-library', label: '\u06af\u0627\u0644\u0631\u06cc \u0646\u0645\u0648\u062f\u0627\u0631\u0647\u0627' },
  ];
  page = 'dashboard';
  payload: AnalyticsPayload = { page: 'dashboard' };
  readonly numberFormat = new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 1 });
  readonly compactNumberFormat = new Intl.NumberFormat('fa-IR', { notation: 'compact', maximumFractionDigits: 1 });
  // Keep Persian chart labels and legends at a readable 12px minimum.
  readonly chartOptions: ChartOptions<'line'> = {
    responsive: true, maintainAspectRatio: false, animation: { duration: 650 },
    interaction: { intersect: false, mode: 'index' },
    plugins: { legend: { display: true, position: 'bottom', labels: { usePointStyle: true, boxWidth: 7, padding: 12, font: { family: 'Vazirmatn, Tahoma, sans-serif', size: 12 } } },
      tooltip: { rtl: true, titleFont: { family: 'Vazirmatn, Tahoma' }, bodyFont: { family: 'Vazirmatn, Tahoma' } } },
    scales: { x: { grid: { display: false }, ticks: { font: { family: 'Vazirmatn, Tahoma', size: 12 }, maxRotation: 0 } },
      y: { grid: { color: '#edf1f5' }, ticks: { font: { family: 'Vazirmatn, Tahoma', size: 12 }, maxTicksLimit: 4 } } }
  };
  financialData: ChartData<'line'> = { labels: [], datasets: [] };
  financeAuditData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  financeStructureData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  tadbirCustomerRankData: ChartData<'bar'> = { labels: [], datasets: [] };
  tadbirProductRankData: ChartData<'bar'> = { labels: [], datasets: [] };
  dashboardRatioCharts: Array<{ unit: string; label: string; data: ChartData<'bar'> }> = [];
  dashboardRequestData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  dashboardProductionData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  dashboardPersonnelData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  financePieData: ChartData<'pie'> = { labels: [], datasets: [] };
  personnelPolarData: ChartData<'polarArea'> = { labels: [], datasets: [] };
  ratioRadarData: ChartData<'radar'> = { labels: [], datasets: [] };
  operationalScatterData: ChartData<'scatter'> = { datasets: [] };
  salesBubbleData: ChartData<'bubble'> = { datasets: [] };
  requestStackedData: ChartData<'bar'> = { labels: [], datasets: [] };
  requestStacked100Data: ChartData<'bar'> = { labels: [], datasets: [] };
  financeGaugeData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  emptyGaugeData: ChartData<'doughnut'> = { labels: ['No data'], datasets: [{ data: [1], backgroundColor: ['#dce6ec'], borderWidth: 0 }] };
  salesHeatmap: Array<{ month: number; label: string; value: number; intensity: number }> = [];
  productTreemap: Array<{ code: string; label: string; value: number; share: number }> = [];
  productShareData: ChartData<'bar'> = { labels: [], datasets: [] };
  tadbirInvoiceCountData: ChartData<'bar'> = { labels: [], datasets: [] };
  tadbirInvoiceAmountData: ChartData<'bar'> = { labels: [], datasets: [] };
  operationalData: Array<{ key: string; title: string; data: ChartData<'line'> }> = [];
  readonly dashboardChartChoices = [
    { key: 'financial', label: 'روند مالی و سودآوری' },
    { key: 'financial-ratios', label: 'تحلیل نسبت‌های مالی' },
    { key: 'finance-structure', label: '\u0633\u0627\u062e\u062a\u0627\u0631 \u062f\u0627\u0631\u0627\u06cc\u06cc \u0648 \u0633\u0631\u0645\u0627\u06cc\u0647' },
    { key: 'sales-customers-chart', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u0645\u0634\u062a\u0631\u06cc\u0627\u0646 \u0628\u0631\u062a\u0631' },
    { key: 'sales-products-chart', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u0645\u062d\u0635\u0648\u0644\u0627\u062a \u0628\u0631\u062a\u0631' },
    { key: 'finance-audit', label: 'سلامت و توازن اسناد مالی' },
    { key: 'requests-status', label: 'ترکیب وضعیت درخواست‌ها' },
    { key: 'production-status', label: 'ترکیب وضعیت تولید' },
    { key: 'personnel-status', label: 'ترکیب وضعیت پرسنل' },
    { key: 'ops-production', label: 'روند تولید' },
    { key: 'ops-purchase', label: 'روند خرید' },
    { key: 'ops-sales', label: 'روند پیش‌فاکتور فروش' },
    { key: 'ops-requests', label: 'روند درخواست‌ها' },
    { key: 'sales-count', label: 'تعداد فاکتورهای فروش' },
    { key: 'sales-amount', label: 'مبلغ فروش' },
    { key: 'sales-customers', label: 'رتبه‌بندی مشتریان' },
    { key: 'sales-products', label: 'رتبه‌بندی محصولات' },
    { key: 'finance-pie', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u062f\u0627\u06cc\u0631\u0647\u200c\u0627\u06cc \u0645\u0627\u0644\u06cc' },
    { key: 'finance-gauge', label: '\u0633\u0646\u062c\u0634 \u0633\u0644\u0627\u0645\u062a \u0627\u0633\u0646\u0627\u062f' },
    { key: 'ratio-radar', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u0631\u0627\u062f\u0627\u0631\u06cc \u0646\u0633\u0628\u062a\u200c\u0647\u0627' },
    { key: 'ops-scatter', label: '\u067e\u0631\u0627\u06a9\u0646\u062f\u06af\u06cc \u0641\u0631\u0648\u0634 \u0648 \u062a\u0648\u0644\u06cc\u062f' },
    { key: 'sales-bubble', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u062d\u0628\u0627\u0628\u06cc \u0645\u0634\u062a\u0631\u06cc\u0627\u0646' },
    { key: 'people-polar', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u0642\u0637\u0628\u06cc \u0648\u0636\u0639\u06cc\u062a \u067e\u0631\u0633\u0646\u0644' },
    { key: 'requests-stacked', label: '\u0645\u06cc\u0644\u0647\u200c\u0627\u06cc \u062a\u062c\u0645\u06cc\u0639\u06cc \u062f\u0631\u062e\u0648\u0627\u0633\u062a\u200c\u0647\u0627' },
    { key: 'sales-heatmap', label: '\u0646\u0642\u0634\u0647 \u062d\u0631\u0627\u0631\u062a\u06cc \u0641\u0631\u0648\u0634 \u0645\u0627\u0647\u0627\u0646\u0647' },
    { key: 'products-treemap', label: '\u062f\u0631\u062e\u062a\u200c\u0648\u0627\u0631\u0647 \u0633\u0647\u0645 \u0645\u062d\u0635\u0648\u0644\u0627\u062a' },
    { key: 'products-share', label: '\u0633\u0647\u0645 \u062f\u0631\u0635\u062f\u06cc \u0641\u0631\u0648\u0634 \u0645\u062d\u0635\u0648\u0644\u0627\u062a' },
    { key: 'finance-area', label: '\u0646\u0645\u0648\u062f\u0627\u0631 \u0646\u0627\u062d\u06cc\u0647\u0627\u06cc \u0631\u0648\u0646\u062f \u0645\u0627\u0644\u06cc' },
  ] as const;
  selectedDashboardCharts = new Set<string>(this.dashboardChartChoices.map(x => x.key));
  ratioData: ChartData<'bar'> = { labels: [], datasets: [] };
  ratioCharts: Array<{ unit: string; label: string; data: ChartData<'bar'> }> = [];
  requestData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  requestStatusData: ChartData<'bar'> = { labels: [], datasets: [] };
  financeJournalData: ChartData<'bar'> = { labels: [], datasets: [] };
  maxJournalMonth = '—';
  averageJournalsPerMonth = 0;
  personnelStatusData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  departmentData: ChartData<'bar'> = { labels: [], datasets: [] };
  hiringData: ChartData<'line'> = { labels: [], datasets: [] };
  trialBalanceData: ChartData<'bar'> = { labels: [], datasets: [] };
  ganttData: ChartData<'bar'> = { labels: [], datasets: [] };
  readonly miniChartOptions: ChartOptions<'line'> = { responsive: true, maintainAspectRatio: false, animation: { duration: 450 }, plugins: { legend: { display: true, position: 'bottom', labels: { usePointStyle: true, boxWidth: 6, padding: 6, font: { family: 'Vazirmatn, Tahoma', size: 8 } } }, tooltip: { rtl: true } }, scales: { x: { display: false, grid: { display: false } }, y: { display: false, grid: { display: false } } }, elements: { point: { radius: 0 } } };
  readonly requestDoughnutOptions: ChartOptions<'doughnut'> = { responsive: true, maintainAspectRatio: false, cutout: '68%', plugins: { legend: { position: 'bottom', labels: { usePointStyle: true, boxWidth: 8, font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, tooltip: { rtl: true } } };
  readonly pieChartOptions: ChartOptions<'pie'> = { responsive: true, maintainAspectRatio: false, animation: { duration: 700 }, plugins: { legend: { position: 'bottom', labels: { usePointStyle: true, boxWidth: 8, font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, tooltip: { rtl: true } } };
  readonly polarChartOptions: ChartOptions<'polarArea'> = { responsive: true, maintainAspectRatio: false, animation: { duration: 750 }, plugins: { legend: { position: 'bottom', labels: { usePointStyle: true, boxWidth: 8, font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, tooltip: { rtl: true } }, scales: { r: { ticks: { display: false }, grid: { color: '#e8edf2' } } } };
  readonly radarChartOptions: ChartOptions<'radar'> = { responsive: true, maintainAspectRatio: false, animation: { duration: 750 }, plugins: { legend: { display: false }, tooltip: { rtl: true } }, scales: { r: { beginAtZero: true, ticks: { display: false }, grid: { color: '#e8edf2' }, angleLines: { color: '#e8edf2' }, pointLabels: { font: { family: 'Vazirmatn, Tahoma', size: 12 } } } } };
  readonly scatterChartOptions: ChartOptions<'scatter'> = { responsive: true, maintainAspectRatio: false, animation: { duration: 700 }, plugins: { legend: { display: false }, tooltip: { rtl: true } }, scales: { x: { title: { display: true, text: '\u0641\u0631\u0648\u0634' }, grid: { color: '#edf1f5' } }, y: { title: { display: true, text: '\u0633\u0648\u062f \u0639\u0645\u0644\u06cc\u0627\u062a\u06cc' }, grid: { color: '#edf1f5' } } } };
  readonly bubbleChartOptions: ChartOptions<'bubble'> = { responsive: true, maintainAspectRatio: false, animation: { duration: 700 }, plugins: { legend: { display: false }, tooltip: { rtl: true } }, scales: { x: { title: { display: true, text: '\u062a\u0639\u062f\u0627\u062f \u0641\u0627\u06a9\u062a\u0648\u0631' }, grid: { color: '#edf1f5' } }, y: { title: { display: true, text: '\u0645\u0628\u0644\u063a \u0641\u0631\u0648\u0634' }, grid: { color: '#edf1f5' } } } };
  readonly stackedChartOptions: ChartOptions<'bar'> = { responsive: true, maintainAspectRatio: false, indexAxis: 'y', animation: { duration: 700 }, plugins: { legend: { position: 'bottom', labels: { usePointStyle: true, boxWidth: 8, font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, tooltip: { rtl: true } }, scales: { x: { stacked: true, beginAtZero: true, grid: { color: '#edf1f5' } }, y: { stacked: true, grid: { display: false } } } };
  readonly stacked100ChartOptions: ChartOptions<'bar'> = { responsive: true, maintainAspectRatio: false, indexAxis: 'y', animation: { duration: 700 }, plugins: { legend: { position: 'bottom', labels: { usePointStyle: true, boxWidth: 8, font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, tooltip: { rtl: true } }, scales: { x: { stacked: true, min: 0, max: 100, grid: { color: '#edf1f5' }, ticks: { callback: value => value + '%' } }, y: { stacked: true, grid: { display: false } } } };
  readonly gaugeChartOptions: ChartOptions<'doughnut'> = { responsive: true, maintainAspectRatio: false, rotation: -90, circumference: 180, cutout: '78%', plugins: { legend: { display: false }, tooltip: { rtl: true } } };
  readonly ganttOptions: ChartOptions<'bar'> = { responsive: true, maintainAspectRatio: false, indexAxis: 'y', plugins: { legend: { position: 'bottom', labels: { usePointStyle: true, boxWidth: 8, font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, tooltip: { rtl: true } }, scales: { x: { stacked: true, beginAtZero: true, title: { display: true, text: 'روز از شروع پروژه' }, ticks: { font: { family: 'Vazirmatn, Tahoma', size: 12 } } }, y: { stacked: true, grid: { display: false }, ticks: { font: { family: 'Vazirmatn, Tahoma', size: 12 } } } } };
  readonly ratioChartOptions: ChartOptions<'bar'> = {
    responsive: true, maintainAspectRatio: false, indexAxis: 'y',
    plugins: { legend: { display: false }, tooltip: { rtl: true } },
    scales: { x: { grid: { color: '#edf1f5' }, ticks: { font: { family: 'Vazirmatn, Tahoma', size: 12 } } },
      y: { grid: { display: false }, ticks: { font: { family: 'Vazirmatn, Tahoma', size: 12 } } } }
  };

  ngOnInit(): void {
    const host = document.querySelector('app-root');
    this.page = host?.getAttribute('data-page') ?? 'dashboard';
    const raw = document.getElementById('portal-analytics-data')?.textContent ?? '{}';
    try { this.payload = JSON.parse(raw) as AnalyticsPayload; }
    catch { this.payload = { page: this.page }; }
    if (this.page === 'dashboard') this.restoreDashboardChartSelection();
    if (this.page === 'ratios') this.prepareRatios(); else if (this.page === 'requests') this.prepareRequests(); else if (this.page === 'finance-journals') this.prepareFinanceJournals(); else if (this.page === 'personnel') this.preparePersonnel(); else if (this.page === 'trial-balance') this.prepareTrialBalance(); else if (this.page === 'project-gantt') this.prepareProjectGantt(); else this.prepareDashboard();
    host?.classList.add('analytics-ready');
    // Razor already rendered the complete tenant-scoped payload. Avoid a duplicate heavy
    // LiveData request during startup; refresh only while visible and less frequently on
    // the management dashboard.
    const refreshInterval = this.page === 'dashboard' ? 300_000 : 60_000;
    window.setInterval(() => {
      if (document.visibilityState === 'visible') void this.refreshLiveData();
    }, refreshInterval);
  }

  get hasFinancialTrend(): boolean {
    return (this.payload.financialTrend ?? []).some(x =>
      [x.netSales, x.costOfGoodsSold, x.operatingProfit, x.previousYearNetSales, x.previousYearCostOfGoodsSold, x.previousYearOperatingProfit]
        .some(value => value !== null && value !== undefined && Number(value) !== 0));
  }

  get hasFinanceAuditData(): boolean {
    return (this.payload.dataQuality?.postedJournals ?? 0) > 0;
  }

  get hasSalesAnalyticsData(): boolean {
    return (this.payload.tadbirMonthlySales?.length ?? 0) > 0
      || (this.payload.tadbirTopCustomers?.length ?? 0) > 0
      || (this.payload.tadbirTopProducts?.length ?? 0) > 0;
  }

  get hasDashboardRequestData(): boolean { return (this.payload.requestStatuses ?? []).some(item => item.count > 0); }
  get hasDashboardProductionData(): boolean { return (this.payload.productionStatusBreakdown ?? []).some(item => item.count > 0); }
  get hasDashboardPersonnelData(): boolean { return (this.payload.personnelStatusBreakdown ?? []).some(item => item.count > 0); }

  get executiveKpis(): ExecutiveKpi[] {
    const p = this.payload;
    const trend = p.financialTrend ?? [];
    const currentSales = trend.reduce((sum, item) => sum + (item.netSales ?? 0), 0);
    const previousSales = trend.reduce((sum, item) => sum + (item.previousYearNetSales ?? 0), 0);
    const salesComparison = previousSales !== 0
      ? ((currentSales - previousSales) / Math.abs(previousSales) * 100)
      : null;
    return [
      { key: 'sales', label: 'فروش خالص', value: p.financeSnapshot?.netSales ?? null, unit: 'ریال · دفتر کل قطعی', href: '/Finance/Statements', tone: 'finance', currency: true, comparison: salesComparison === null ? 'مقایسه سال قبل موجود نیست' : (salesComparison > 0 ? 'رشد ' : salesComparison < 0 ? 'کاهش ' : 'بدون تغییر ') + this.format(Math.abs(salesComparison)) + '٪ نسبت به دوره مشابه' },
      { key: 'profit', label: 'سود خالص', value: p.financeSnapshot?.netProfit ?? null, unit: 'ریال · دفتر کل قطعی', href: '/Finance/Statements', tone: 'profit', currency: true, comparison: 'هدف مصوب در سامانه ثبت نشده' },
      { key: 'production', label: 'سفارش باز تولید', value: p.productionMetrics?.openOrders ?? null, unit: 'سفارش · پورتال', href: '/Manufacturing/Orders', tone: 'operations', currency: false, comparison: 'وضعیت جاری سفارش‌ها' },
      { key: 'requests', label: 'درخواست باز سازمانی', value: p.requestStats?.open ?? null, unit: 'درخواست · شرکت فعال', href: '/Requests', tone: 'requests', currency: false, comparison: 'نیازمند پیگیری واحدهای مسئول' },
      { key: 'personnel', label: 'نیروی انسانی فعال', value: p.personnelMetrics?.active ?? null, unit: 'نفر · پرونده پرسنلی', href: '/Personnel/Analytics', tone: 'people', currency: false, comparison: 'بر پایه وضعیت پرونده‌ها' }
    ];
  }

  get availableTopMetrics(): Metric[] {
    return (this.payload.metrics ?? []).filter(metric => metric.value !== null && metric.value !== undefined && Number.isFinite(metric.value));
  }

  get availableDomainGroups(): DashboardGroup[] {
    return (this.payload.domainGroups ?? [])
      .map(group => ({ ...group, metrics: group.metrics.filter(metric => metric.value !== null && metric.value !== undefined && Number.isFinite(metric.value)) }))
      .filter(group => group.metrics.length > 0);
  }

  get availableExecutiveRatios(): ExecutiveRatio[] {
    return (this.payload.executiveRatios ?? []).filter(ratio => ratio.isAvailable && ratio.value !== null && Number.isFinite(ratio.value) && ratio.value !== 0);
  }

  get hasSelectedOperationalCharts(): boolean {
    return this.operationalData.some(chart => this.isDashboardChartSelected(chart.key));
  }

  get hasSelectedDashboardCharts(): boolean {
    return this.availableDashboardChartChoices.some(option => this.isDashboardChartSelected(option.key));
  }

  get dashboardAlerts(): DashboardAlert[] {
    const p = this.payload;
    const alerts: DashboardAlert[] = [];
    if ((p.managementDecisions?.pendingCommercialApprovals ?? 0) > 0) alerts.push({ title: 'پیش‌فاکتورهای منتظر تأیید بازرگانی', description: 'تأیید یا رد مرحله بازرگانی برای پیش‌فاکتورهای در انتظار تعیین تکلیف است.', href: '/CRM/Quotations', tone: 'warning', count: p.managementDecisions?.pendingCommercialApprovals });
    if ((p.managementDecisions?.pendingFinanceApprovals ?? 0) > 0) alerts.push({ title: 'پیش‌فاکتورهای منتظر تأیید مالی', description: 'بررسی مالی پیش‌فاکتورهای در انتظار تأیید باید انجام شود.', href: '/CRM/Quotations', tone: 'warning', count: p.managementDecisions?.pendingFinanceApprovals });
    if ((p.requestStats?.critical ?? 0) > 0) alerts.push({ title: 'درخواست‌های فوری', description: 'درخواست فوری در میز خدمت نیازمند رسیدگی است.', href: '/Requests', tone: 'danger', count: p.requestStats?.critical });
    if ((p.productionMetrics?.qualityHoldOrders ?? 0) > 0) alerts.push({ title: 'توقف کیفی تولید', description: 'سفارش تولید در وضعیت توقف کیفی قرار دارد.', href: '/Manufacturing/Orders', tone: 'danger', count: p.productionMetrics?.qualityHoldOrders });
    if ((p.projectStats?.overdueTasks ?? 0) > 0) alerts.push({ title: 'وظایف معوق پروژه', description: 'برنامه و مسئول اجرای وظایف عقب‌افتاده بازبینی شود.', href: '/Projects/TaskDesk', tone: 'warning', count: p.projectStats?.overdueTasks });
    if ((p.projectStats?.overdueFollowUps ?? 0) > 0) alerts.push({ title: 'پیگیری معوق مشتری', description: 'اقدام بعدی فرصت‌های فروش باید تعیین شود.', href: '/CRM/Customers', tone: 'warning', count: p.projectStats?.overdueFollowUps });
    if (p.financeSnapshot && p.financeSnapshot.netProfit < 0) alerts.push({ title: 'سود خالص منفی', description: 'درآمد، هزینه و بهای تمام‌شده بررسی شود.', href: '/Finance/Statements', tone: 'danger', count: 1 });
    if ((p.personnelMetrics?.statusReview ?? 0) > 0) alerts.push({ title: 'پرونده پرسنلی نیازمند بازبینی', description: 'وضعیت همکاری پیش از اتکا به آمار منابع انسانی تأیید شود.', href: '/Personnel/Analytics', tone: 'warning', count: p.personnelMetrics?.statusReview });
    if ((p.dataQuality?.unbalancedPostedJournals ?? 0) > 0) alerts.push({ title: 'اسناد حسابداری نامتوازن', description: 'اسناد قطعی نامتوازن باید پیش از اتکای مدیریتی بررسی شوند.', href: '/Finance/Journals', tone: 'danger', count: p.dataQuality?.unbalancedPostedJournals });
    return alerts;
  }

  get hasAlertInputs(): boolean {
    const p = this.payload;
    return !!(p.financeSnapshot || (p.requestStats?.total ?? 0) > 0 || (p.productionMetrics && [p.productionMetrics.openOrders, p.productionMetrics.inProgressOrders, p.productionMetrics.qualityHoldOrders].some(value => value > 0)) || (p.projectStats && [p.projectStats.activeProjects, p.projectStats.openTasks, p.projectStats.overdueTasks, p.projectStats.openOpportunities].some(value => value > 0)) || (p.personnelMetrics?.total ?? 0) > 0 || (p.dataQuality?.totalJournals ?? 0) > 0);
  }

  get hasFinanceSnapshot(): boolean { return !!this.payload.financeSnapshot; }
  get hasHeavyTransactions(): boolean { return (this.payload.heavyTransactions?.length ?? 0) > 0; }
  get hasRecentRequests(): boolean { return (this.payload.recentRequests?.length ?? 0) > 0; }

  get hasProjectOverview(): boolean {
    const p = this.payload.projectStats;
    return !!p && ([p.activeProjects, p.openTasks, p.overdueTasks, p.followUpsToday, p.overdueFollowUps, p.openOpportunities].some(value => value > 0) || p.weightedPipeline !== 0);
  }

  get hasProductionSummary(): boolean {
    const p = this.payload.productionMetrics;
    return !!p && (p.qualityHoldOrders > 0 || [p.goodQuantitySummary, p.scrapQuantitySummary, p.yieldSummary].some(value => !!value && value !== '—'));
  }

  get availableDashboardChartChoices(): ReadonlyArray<{ key: string; label: string }> {
    const available = new Set<string>();
    if (this.hasFinancialTrend) available.add('financial');
    if (this.availableExecutiveRatios.length > 0) available.add('financial-ratios');
    if (this.hasFinanceAuditData) available.add('finance-audit');
    if (this.payload.financeSnapshot) available.add('finance-structure');
    if (this.hasDashboardRequestData) available.add('requests-status');
    if (this.hasDashboardProductionData) available.add('production-status');
    if (this.hasDashboardPersonnelData) available.add('personnel-status');
    this.operationalData.forEach(chart => available.add(chart.key));
    if ((this.payload.tadbirMonthlySales?.length ?? 0) > 0) {
      available.add('sales-count');
      available.add('sales-amount');
    }
    if ((this.payload.tadbirTopCustomers?.length ?? 0) > 0) { available.add('sales-customers'); available.add('sales-customers-chart'); }
    if ((this.payload.tadbirTopProducts?.length ?? 0) > 0) { available.add('sales-products'); available.add('sales-products-chart'); }
    if (this.payload.financeSnapshot) available.add('finance-pie');
    if (this.hasFinanceAuditData) available.add('finance-gauge');
    if (this.hasFinancialTrend) available.add('finance-area');
    if (this.dashboardRatioCharts.length > 0) available.add('ratio-radar');
    if ((this.payload.operationalTrend?.length ?? 0) > 0) available.add('ops-scatter');
    if ((this.payload.tadbirTopCustomers?.length ?? 0) > 0) available.add('sales-bubble');
    if (this.hasDashboardPersonnelData) available.add('people-polar');
    if ((this.payload.requestStatuses?.length ?? 0) > 0) available.add('requests-stacked');
    if ((this.payload.tadbirMonthlySales?.length ?? 0) > 0) available.add('sales-heatmap');
    if ((this.payload.tadbirTopProducts?.length ?? 0) > 0) available.add('products-treemap');
    if ((this.payload.tadbirTopProducts?.length ?? 0) > 1) available.add('products-share');
    return this.dashboardChartChoices.filter(option => available.has(option.key));
  }

  gaugePercent(data: ChartData<'doughnut'>, kind: 'audit' | 'requests' | 'production' | 'personnel'): number | null {
    const labels = (data.labels ?? []).map(value => String(value).toLocaleLowerCase('fa-IR'));
    const values = (data.datasets[0]?.data ?? []).map(value => Number(value) || 0);
    const total = values.reduce((sum, value) => sum + value, 0);
    if (total <= 0) return null;
    if (kind === 'audit') return Math.round(values[0] / total * 100);
    const patterns: Record<Exclude<typeof kind, 'audit'>, RegExp> = {
      requests: /\u0628\u0633\u062a\u0647|\u062a\u06a9\u0645\u06cc\u0644|\u0627\u0646\u062c\u0627\u0645|\u062a\u0623\u06cc\u06cc\u062f|\u0645\u0635\u0648\u0628|closed|complete|done|approved/i,
      production: /\u062a\u06a9\u0645\u06cc\u0644|\u067e\u0627\u06cc\u0627\u0646|\u0628\u0633\u062a\u0647|\u062a\u062d\u0648\u06cc\u0644|finished|complete|closed/i,
      personnel: /\u0641\u0639\u0627\u0644|\u0634\u0627\u063a\u0644|active|employed/i
    };
    const index = labels.findIndex(label => patterns[kind as Exclude<typeof kind, 'audit'>].test(label));
    const measured = index >= 0 ? values[index] : Math.max(...values);
    return Math.round(measured / total * 100);
  }
  private prepareDashboard(): void {
    const audit = this.payload.dataQuality;
    this.financeAuditData = {
      labels: ['اسناد قطعی متوازن', 'اسناد قطعی نامتوازن'],
      datasets: [{ data: [Math.max(0, (audit?.postedJournals ?? 0) - (audit?.unbalancedPostedJournals ?? 0)), audit?.unbalancedPostedJournals ?? 0], backgroundColor: ['#5b1027', '#c84c4c'], borderWidth: 0, hoverOffset: 9, spacing: 3 }]
    };
    const finance = this.payload.financeSnapshot;
    this.financeStructureData = { labels: ['\u062f\u0627\u0631\u0627\u06cc\u06cc\u200c\u0647\u0627', '\u0628\u062f\u0647\u06cc\u200c\u0647\u0627', '\u062d\u0642\u0648\u0642 \u0645\u0627\u0644\u06a9\u0627\u0646\u0647'], datasets: [{ data: [finance?.totalAssets ?? 0, finance?.totalLiabilities ?? 0, finance?.totalEquity ?? 0], backgroundColor: ['#9a4b65', '#a17d89', '#6f6f72'], borderWidth: 0, hoverOffset: 8, spacing: 3 }] };
    const customers = (this.payload.tadbirTopCustomers ?? []).slice(0, 8);
    this.tadbirCustomerRankData = { labels: customers.map(x => x.customerName), datasets: [{ label: '\u0645\u0628\u0644\u063a \u0641\u0631\u0648\u0634', data: customers.map(x => x.invoiceTotal), backgroundColor: '#6f6f72', borderRadius: 6, barThickness: 13 }] };
    const products = (this.payload.tadbirTopProducts ?? []).slice(0, 8);
    this.tadbirProductRankData = { labels: products.map(x => x.productName), datasets: [{ label: '\u0641\u0631\u0648\u0634 \u062e\u0627\u0644\u0635', data: products.map(x => x.netSales), backgroundColor: '#9a4b65', borderRadius: 6, barThickness: 13 }] };
    const groupedRatios = new Map<string, ExecutiveRatio[]>();
    for (const ratio of this.availableExecutiveRatios) {
      const unit = ratio.unit || 'بدون واحد';
      const items = groupedRatios.get(unit) ?? [];
      items.push(ratio);
      groupedRatios.set(unit, items);
    }
    const ratioPalette = ['#5b1027', '#5b1027', '#9a4b65', '#7b3c51', '#a17d89', '#c84c4c'];
    this.dashboardRatioCharts = [...groupedRatios.entries()].map(([unit, items], groupIndex) => ({
      unit,
      label: unit === '%' ? 'نسبت‌های درصدی' : unit === 'برابر' ? 'نسبت‌های ضریبی' : unit === 'بار در دوره' ? 'نسبت‌های گردش' : 'شاخص‌ها بر حسب ' + unit,
      data: {
        labels: items.map(x => x.name),
        datasets: [{ label: unit, data: items.map(x => x.value as number), backgroundColor: items.map((_, i) => ratioPalette[(i + groupIndex) % ratioPalette.length]), borderRadius: 9, borderSkipped: false, barThickness: 18 }]
      }
    }));
    const requests = (this.payload.requestStatuses ?? []).filter(x => x.count > 0);
    this.dashboardRequestData = { labels: requests.map(x => x.status), datasets: [{ data: requests.map(x => x.count), backgroundColor: ['#5b1027', '#5b1027', '#9a4b65', '#7b3c51', '#a17d89', '#c84c4c'], borderWidth: 0, hoverOffset: 9, spacing: 3 }] };
    const production = (this.payload.productionStatusBreakdown ?? []).filter(x => x.count > 0);
    this.dashboardProductionData = { labels: production.map(x => x.label), datasets: [{ data: production.map(x => x.count), backgroundColor: ['#5b1027', '#5b1027', '#9a4b65', '#7b3c51', '#a17d89', '#c84c4c'], borderWidth: 0, hoverOffset: 9, spacing: 3 }] };
    const personnel = (this.payload.personnelStatusBreakdown ?? []).filter(x => x.count > 0);
    this.dashboardPersonnelData = { labels: personnel.map(x => x.label), datasets: [{ data: personnel.map(x => x.count), backgroundColor: ['#5b1027', '#9a4b65', '#a17d89', '#5b1027', '#7b3c51', '#c84c4c'], borderWidth: 0, hoverOffset: 9, spacing: 3 }] };
    const trends = this.payload.financialTrend ?? [];
    this.financialData = {
      labels: trends.map(x => x.monthLabel),
      datasets: [
        { label: 'فروش امسال', data: trends.map(x => x.netSales), borderColor: '#5b1027', backgroundColor: '#5b102724', fill: true, tension: .42, pointRadius: 3, pointHoverRadius: 6, pointBackgroundColor: '#fff', pointBorderWidth: 2, borderWidth: 3 },
        { label: 'فروش سال قبل', data: trends.map(x => x.previousYearNetSales), borderColor: '#5b102780', borderDash: [5, 4], tension: .35, pointRadius: 1, borderWidth: 1.5 },
        { label: 'سود عملیاتی', data: trends.map(x => x.operatingProfit), borderColor: '#5b1027', backgroundColor: '#5b102718', fill: true, tension: .42, pointRadius: 3, pointHoverRadius: 6, pointBackgroundColor: '#fff', pointBorderWidth: 2, borderWidth: 3 },
        { label: 'سود عملیاتی سال قبل', data: trends.map(x => x.previousYearOperatingProfit), borderColor: '#5b102780', borderDash: [5, 4], tension: .35, pointRadius: 1, borderWidth: 1.5 }
      ]
    };
    const sales = this.payload.tadbirMonthlySales ?? [];
    this.tadbirInvoiceCountData = { labels: sales.map(x => x.monthLabel), datasets: [
      { label: 'تعداد فاکتورهای فروش', data: sales.map(x => x.invoiceCount), backgroundColor: '#5b1027', borderRadius: 6, barThickness: 18 }
    ] };
    this.tadbirInvoiceAmountData = { labels: sales.map(x => x.monthLabel), datasets: [
      { label: 'مبلغ فاکتورهای فروش', data: sales.map(x => x.invoiceTotal), backgroundColor: '#5b1027', borderRadius: 6, barThickness: 18 }
    ] };
    const op = this.payload.operationalTrend ?? [];
    const configs: { key: string; title: string; current: keyof OpTrend; previous: keyof OpTrend; color: string }[] = [
      { key: 'ops-production', title: 'تولید', current: 'productionCurrent', previous: 'productionPrevious', color: '#5b1027' },
      { key: 'ops-purchase', title: 'خرید', current: 'purchaseCurrent', previous: 'purchasePrevious', color: '#5b1027' },
      { key: 'ops-sales', title: 'پیش‌فاکتور فروش', current: 'salesCurrent', previous: 'salesPrevious', color: '#9a4b65' },
      { key: 'ops-requests', title: 'درخواست‌ها', current: 'requestsCurrent', previous: 'requestsPrevious', color: '#7b3c51' }
    ];
    this.operationalData = configs
      .filter(c => op.some(x => Number(x[c.current] ?? 0) !== 0 || Number(x[c.previous] ?? 0) !== 0))
      .map(c => ({
        key: c.key,
        title: c.title,
        data: {
          labels: op.map(x => x.monthLabel),
          datasets: [
            { label: String(this.payload.fiscalYear ?? 'سال جاری'), data: op.map(x => Number(x[c.current])), borderColor: c.color, backgroundColor: c.color + '20', fill: true, tension: .35, pointRadius: 1.5, borderWidth: 1.8 },
            { label: String(this.payload.previousFiscalYear ?? 'سال قبل'), data: op.map(x => Number(x[c.previous])), borderColor: c.color + '80', borderDash: [4, 3], tension: .35, pointRadius: 0, borderWidth: 1.2 }
          ]
        }
      }));
    this.prepareReferenceCharts();
  }

  private prepareReferenceCharts(): void {
    const finance = this.payload.financeSnapshot;
    this.financePieData = {
      labels: ['\u062f\u0627\u0631\u0627\u06cc\u06cc\u200c\u0647\u0627', '\u0628\u062f\u0647\u06cc\u200c\u0647\u0627', '\u062d\u0642\u0648\u0642 \u0645\u0627\u0644\u06a9\u0627\u0646\u0647'],
      datasets: [{ data: [finance?.totalAssets ?? 0, finance?.totalLiabilities ?? 0, finance?.totalEquity ?? 0], backgroundColor: ['#9a4b65', '#a17d89', '#6f6f72'], borderWidth: 0, hoverOffset: 8 }]
    };
    this.personnelPolarData = {
      labels: [...(this.dashboardPersonnelData.labels ?? [])],
      datasets: [{ data: [...(this.dashboardPersonnelData.datasets[0]?.data as number[] ?? [])], backgroundColor: ['#5b1027', '#8a6d50', '#9a4b65', '#9aa4b2', '#8f3d4f', '#9a4b65'], borderWidth: 0 }]
    };
    const radar = this.dashboardRatioCharts[0];
    this.ratioRadarData = {
      labels: [...(radar?.data.labels ?? [])],
      datasets: [{ label: radar?.label ?? '', data: [...(radar?.data.datasets[0]?.data as number[] ?? [])], backgroundColor: 'rgba(91,16,39,.16)', borderColor: '#5b1027', pointBackgroundColor: '#5b1027', pointRadius: 3, borderWidth: 2 }]
    };
    const financialPoints = this.payload.financialTrend ?? [];
    const scatterPoints = financialPoints.map(x => ({ x: Number(x.netSales), y: Number(x.operatingProfit) })).filter(x => Number.isFinite(x.x) && Number.isFinite(x.y) && (x.x !== 0 || x.y !== 0));
    this.operationalScatterData = { datasets: [{ label: 'ÙØ±ÙˆØ´ Ø¯Ø± Ø¨Ø±Ø§Ø¨Ø± Ø³ÙˆØ¯ Ø¹Ù…Ù„ÛŒØ§ØªÛŒ', data: scatterPoints, backgroundColor: '#9a4b65', pointRadius: 5, pointHoverRadius: 8 }] };    const customers = (this.payload.tadbirTopCustomers ?? []).filter(x => x.invoiceTotal > 0);
    const maxCustomerValue = Math.max(1, ...customers.map(x => x.invoiceTotal));
    this.salesBubbleData = { datasets: [{ label: '\u0645\u0634\u062a\u0631\u06cc\u0627\u0646', data: customers.map(x => ({ x: x.invoiceCount, y: x.invoiceTotal, r: Math.max(4, Math.min(20, Math.round(Math.sqrt(x.invoiceTotal / maxCustomerValue) * 20))) })), backgroundColor: 'rgba(91,16,39,.62)', borderColor: '#5b1027' }] };
    const requests = (this.payload.requestStatuses ?? []).filter(x => x.count > 0);
    const palette = ['#5b1027', '#9a4b65', '#7b3c51', '#c84c4c', '#8a6d50', '#a17d89'];
    const requestTotal = Math.max(1, requests.reduce((sum, x) => sum + x.count, 0));
    this.requestStackedData = { labels: ['\u0648\u0636\u0639\u06cc\u062a \u06a9\u0644 \u062f\u0631\u062e\u0648\u0627\u0633\u062a\u200c\u0647\u0627'], datasets: requests.map((x, i) => ({ label: x.status, data: [x.count], backgroundColor: palette[i % palette.length], stack: 'requests' })) };
    this.requestStacked100Data = { labels: ['\u0633\u0647\u0645 \u0647\u0631 \u0648\u0636\u0639\u06cc\u062a'], datasets: requests.map((x, i) => ({ label: x.status, data: [Math.round(x.count / requestTotal * 1000) / 10], backgroundColor: palette[i % palette.length], stack: 'requests' })) };
    const audit = this.payload.dataQuality;
    const balanced = Math.max(0, (audit?.postedJournals ?? 0) - (audit?.unbalancedPostedJournals ?? 0));
    this.financeGaugeData = { labels: ['\u0627\u0633\u0646\u0627\u062f \u0645\u062a\u0648\u0627\u0632\u0646', '\u0627\u0633\u0646\u0627\u062f \u0646\u0627\u0645\u062a\u0648\u0627\u0632\u0646'], datasets: [{ data: [balanced, audit?.unbalancedPostedJournals ?? 0], backgroundColor: ['#5b1027', '#c84c4c'], borderWidth: 0, hoverOffset: 6 }] };
    const monthly = this.payload.tadbirMonthlySales ?? [];
    const maxMonth = Math.max(1, ...monthly.map(x => x.invoiceTotal));
    this.salesHeatmap = monthly.map(x => ({ month: x.month, label: x.monthLabel, value: x.invoiceTotal, intensity: Math.round(x.invoiceTotal / maxMonth * 100) }));
    const products = (this.payload.tadbirTopProducts ?? []).filter(x => x.netSales > 0).slice(0, 12);
    const totalProducts = Math.max(1, products.reduce((sum, x) => sum + x.netSales, 0));
    this.productTreemap = products.map(x => ({ code: x.productCode, label: x.productName, value: x.netSales, share: Math.max(12, Math.round(x.netSales / totalProducts * 100)) }));
    this.productShareData = { labels: ['\u0633\u0647\u0645 \u0641\u0631\u0648\u0634'], datasets: products.map((x, i) => ({ label: x.productName, data: [Math.round(x.netSales / totalProducts * 1000) / 10], backgroundColor: palette[i % palette.length], stack: 'products' })) };
  }

  private preparePersonnel(): void {
    const p = this.payload;
    this.personnelStatusData = { labels: ['فعال','مرخصی','تعلیق','غیرفعال','خاتمه همکاری','نیازمند بازبینی'], datasets: [{ data: [p.activeCount ?? 0,p.onLeaveCount ?? 0,p.suspendedCount ?? 0,p.inactiveCount ?? 0,p.terminatedCount ?? 0,p.pendingReviewCount ?? 0], backgroundColor: ['#5b1027','#8a6d50','#9a4b65','#9aa4b2','#8f3d4f','#9a4b65'], borderWidth: 0 }] };
    const departments = p.departments ?? [];
    this.departmentData = { labels: departments.map(x => x.name), datasets: [{ label: 'تعداد کارکنان', data: departments.map(x => x.count), backgroundColor: '#5b1027', borderRadius: 5, barThickness: 12 }] };
    const hiring = p.hiringTrend ?? [];
    this.hiringData = { labels: hiring.map(x => x.label), datasets: [{ label: 'جذب و استخدام', data: hiring.map(x => x.count), borderColor: '#5b1027', backgroundColor: '#5b102720', fill: true, tension: .35, pointRadius: 2, borderWidth: 2 }] };
  }

  private prepareProjectGantt(): void {
    const phases = this.payload.ganttPhases ?? [];
    this.ganttData = { labels: phases.map(x => x.name), datasets: [
      { label: 'فاصله از شروع پروژه (روز)', data: phases.map(x => x.offsetDays), backgroundColor: 'transparent', borderWidth: 0, stack: 'gantt', barThickness: 15 },
      { label: 'پیشرفت واقعی (روز)', data: phases.map(x => x.durationDays * Math.max(0, Math.min(100, x.progressPercent)) / 100), backgroundColor: '#5b1027', borderWidth: 0, stack: 'gantt', barThickness: 15 },
      { label: 'باقی‌مانده برنامه (روز)', data: phases.map(x => x.durationDays * (1 - Math.max(0, Math.min(100, x.progressPercent)) / 100)), backgroundColor: '#5b1027', borderWidth: 0, stack: 'gantt', barThickness: 15 }
    ] };
  }

  private prepareTrialBalance(): void {
    const rows = this.payload.rows ?? [];
    this.trialBalanceData = { labels: rows.map(x => x.code + ' · ' + x.name), datasets: [
      { label: 'مانده بدهکار', data: rows.map(x => x.debitBalance), backgroundColor: '#5b1027', borderRadius: 4, barThickness: 10 },
      { label: 'مانده بستانکار', data: rows.map(x => x.creditBalance), backgroundColor: '#5b1027', borderRadius: 4, barThickness: 10 }
    ] };
  }

  private prepareFinanceJournals(): void {
    const months = this.payload.monthlyJournalCounts ?? [];
    this.financeJournalData = { labels: months.map(x => x.name), datasets: [{ label: 'تعداد اسناد قطعی', data: months.map(x => x.count), backgroundColor: '#5b1027', borderRadius: 5, barThickness: 13 }] };
    const peak = [...months].sort((a, b) => b.count - a.count)[0];
    this.maxJournalMonth = peak && peak.count > 0 ? peak.name : '—';
    this.averageJournalsPerMonth = months.length ? months.reduce((sum, x) => sum + x.count, 0) / months.length : 0;
  }

  private prepareRequests(): void {
    const s = this.payload;
    const values = [s.completed ?? 0, s.inProgress ?? 0, s.blocked ?? 0, s.overdue ?? 0];
    this.requestData = { labels: ['تکمیل‌شده', 'در حال اجرا', 'متوقف', 'معوق'], datasets: [{ data: values, backgroundColor: ['#5b1027', '#5b1027', '#718096', '#c84c4c'], borderWidth: 0, hoverOffset: 5 }] };
    this.requestStatusData = { labels: ['تکمیل‌شده', 'در حال اجرا', 'متوقف', 'معوق'], datasets: [{ label: 'تعداد درخواست', data: values, backgroundColor: ['#5b1027', '#5b1027', '#718096', '#c84c4c'], borderRadius: 5, barThickness: 15 }] };
  }

  private prepareRatios(): void {
    const ratios = (this.payload.ratios ?? []).filter(x => x.isAvailable && x.value !== null);
    const grouped = new Map<string, Ratio[]>();
    for (const ratio of ratios) {
      const items = grouped.get(ratio.unit) ?? [];
      items.push(ratio);
      grouped.set(ratio.unit, items);
    }
    const palette = ['#5b1027', '#5b1027', '#9a4b65', '#7b3c51', '#a17d89', '#c84c4c'];
    this.ratioCharts = [...grouped.entries()].map(([unit, items], groupIndex) => ({
      unit,
      label: unit === '%' ? 'نسبت‌های درصدی' : unit === 'برابر' ? 'نسبت‌های ضریبی' : unit === 'بار در دوره' ? 'نسبت‌های گردش' : 'شاخص‌ها بر حسب ' + unit,
      data: {
        labels: items.map(x => x.name),
        datasets: [{ label: unit, data: items.map(x => x.value as number), backgroundColor: items.map((_, i) => palette[(i + groupIndex) % palette.length]), borderRadius: 9, borderSkipped: false, barThickness: 16 }]
      }
    }));
    this.ratioData = this.ratioCharts[0]?.data ?? { labels: [], datasets: [] };
  }

  private async refreshLiveData(): Promise<void> {
    try {
      const url = new URL(window.location.href);
      url.searchParams.set('handler', 'LiveData');
      const response = await fetch(url.toString(), { credentials: 'same-origin', headers: { 'Accept': 'application/json' } });
      if (!response.ok) return;
      const next = await response.json() as AnalyticsPayload;
      this.payload = next;
      if (this.page === 'ratios') this.prepareRatios(); else if (this.page === 'requests') this.prepareRequests(); else if (this.page === 'finance-journals') this.prepareFinanceJournals(); else if (this.page === 'personnel') this.preparePersonnel(); else if (this.page === 'trial-balance') this.prepareTrialBalance(); else if (this.page === 'project-gantt') this.prepareProjectGantt(); else this.prepareDashboard();
      this.changeDetector.detectChanges();
    } catch { /* Keep the last verified server snapshot visible during transient outages. */ }
  }

  ratioMeterWidth(ratio: Ratio): number {
    if (ratio.value === null) return 0;
    const scale = ratio.unit === '%' ? 100 : ratio.unit === 'برابر' ? 5 : ratio.unit === 'بار در دوره' ? 12 : 0;
    return scale > 0 ? Math.min(100, Math.abs(ratio.value) / scale * 100) : 0;
  }

  private dashboardChartStorageKey(): string {
    const userId = document.body?.dataset['dashboardUser'] || 'anonymous';
    return 'saba-dashboard-charts:v3:' + userId;
  }

  private restoreDashboardChartSelection(): void {
    try {
      const rawSelection = localStorage.getItem(this.dashboardChartStorageKey());
      if (!rawSelection) {
        this.selectedDashboardCharts = new Set(this.dashboardChartChoices.map(x => x.key));
        return;
      }
      const saved = JSON.parse(rawSelection) as unknown;
      if (!Array.isArray(saved)) return;
      const allowed = new Set<string>(this.dashboardChartChoices.map(x => x.key));
      this.selectedDashboardCharts = new Set(saved.filter((key): key is string => typeof key === 'string' && allowed.has(key)));
      for (const option of this.dashboardChartChoices) {
        if (!saved.includes(option.key)) this.selectedDashboardCharts.add(option.key);
      }
    } catch { this.selectedDashboardCharts = new Set(this.dashboardChartChoices.map(x => x.key)); }
  }

  isDashboardChartSelected(key: string): boolean { return this.selectedDashboardCharts.has(key); }

  setDashboardChartSelected(key: string, event: Event): void {
    const checked = (event.target as HTMLInputElement | null)?.checked === true;
    const next = new Set(this.selectedDashboardCharts);
    if (checked) next.add(key); else next.delete(key);
    this.selectedDashboardCharts = next;
    try { localStorage.setItem(this.dashboardChartStorageKey(), JSON.stringify([...next])); } catch {}
  }

  formatMetricValue(metric: Metric): string {
    if (metric.value === null || metric.value === undefined) return '';
    return metric.unit?.includes('ریال') || Math.abs(metric.value) >= 1_000_000
      ? this.compactNumberFormat.format(metric.value)
      : this.format(metric.value);
  }

  formatAmount(value: number | null | undefined): string {
    return value === null || value === undefined ? '' : this.compactNumberFormat.format(value);
  }

  domainHref(key: string): string {
    const links: Record<string, string> = {
      finance: '/Finance/Statements', procurement: '/Procurement/Orders', inventory: '/Warehouse',
      maintenance: '/Maintenance/WorkOrders', production: '/Manufacturing/Orders', quality: '/Manufacturing',
      sales: '/Sales', people: '/Personnel', projects: '/Projects', export: '/Sales', management: '/Reports/Builder'
    };
    return links[key] ?? '/Reports/Builder';
  }

  format(value: number | null | undefined): string { return value === null || value === undefined ? '—' : this.numberFormat.format(value); }
  trackByLabel(_index: number, item: Metric): string { return item.label; }
}
