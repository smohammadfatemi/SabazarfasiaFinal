(()=>{'use strict';
const panel=document.getElementById('portalIntelligencePanel');
const routeMap=[
 ['/CRM/QuotationTemplate','quotationtemplates'],['/CRM/Quotations','quotations'],
 ['/CRM/Calls','crmadmin'],['/CRM/IssabelConnection','crmadmin'],['/CRM/ImportCalls','crmadmin'],['/CRM/SalesReport','crmadmin'],
 ['/CRM','crm'],
 ['/Personnel/Integration','personnelintegration'],['/Personnel/Payroll','payroll'],['/Personnel','personnel'],
 ['/Admin/Integrations','integrations'],['/Admin/Memberships','memberships'],['/Admin/PasswordManagement','memberships'],
 ['/Admin/RolePermissions','rolepermissions'],['/Admin/UserGroups','usergroups'],['/Admin/Branding','branding'],['/Admin','governance'],
 ['/Reports/Updates','updates'],['/Reports','dashboard'],['/Projects/Roadmap','roadmap'],['/Projects','projects'],
 ['/Finance','finance'],['/Sales','sales'],['/Procurement','procurement'],['/Warehouse','warehouse'],['/Inventory','warehouse'],
 ['/Manufacturing','manufacturing'],['/ProductionPlanning','productionplanning'],['/Maintenance','maintenance'],['/Equipment','equipment'],
 ['/Technician','technician'],['/Requests','requests'],['/Correspondence','correspondence'],['/Communications','correspondence'],
 ['/Suggestions','suggestions'],['/Forms','forms'],['/KnowledgeBase','knowledgebase'],['/Notes','reminders'],
 ['/Notifications','notifications'],['/Messages','messages'],['/Activity','activity'],['/Profile','profile'],
 ['/PhoneDirectory','directory'],['/Companies/Select','governance'],['/','dashboard']
];
const supported=new Set(['finance','crm','crmadmin','quotations','quotationtemplates','sales','procurement','warehouse','manufacturing','productionplanning','maintenance','equipment','projects','roadmap','technician','requests','personnel','payroll','personnelintegration','forms','documents','correspondence','suggestions','reminders','notes','notifications','messages','knowledgebase','knowledge','dashboard','reports','governance','integrations','memberships','usergroups','rolepermissions','branding','profile','directory','activity','updates']);
function keyFor(path){const p=(path||'/').toLowerCase();for(const [prefix,key] of routeMap){if(prefix==='/'?p==='/':p===prefix.toLowerCase()||p.startsWith(prefix.toLowerCase()+'/'))return key;}return null;}
function badge(host,key){if(!host||host.querySelector(':scope > .portal-smart-badge'))return;const b=document.createElement('span');b.className='portal-smart-badge';b.textContent='هوشمند';b.title=supported.has(key)?'تحلیل داده‌محور این بخش':'پوشش تحلیلی این بخش در حال تکمیل است';b.setAttribute('aria-label',b.title);host.append(b);}
document.querySelectorAll('.side-link[href]').forEach(a=>{const key=keyFor(new URL(a.getAttribute('href'),location.origin).pathname);if(key)badge(a,key);});
document.querySelectorAll('.nav-group').forEach(g=>{const first=g.querySelector('.nav-group-links .side-link[href]');if(first){const key=keyFor(new URL(first.getAttribute('href'),location.origin).pathname);if(key)badge(g.querySelector(':scope > summary'),key);}});
document.querySelectorAll('.nav-subgroup').forEach(g=>{const first=g.querySelector('.nav-subgroup-links .side-link[href]');if(first){const key=keyFor(new URL(first.getAttribute('href'),location.origin).pathname);if(key)badge(g.querySelector(':scope > summary'),key);}});
if(!panel)return;
const key=keyFor(panel.dataset.path||location.pathname);
const host=panel.querySelector('[data-intelligence-items]');const state=panel.querySelector('[data-intelligence-state]');
function node(tag,cls,txt){const n=document.createElement(tag);if(cls)n.className=cls;if(txt!==undefined)n.textContent=txt;return n;}
if(!host)return;
if(!key){host.replaceChildren(node('div','portal-intelligence-empty','پوشش تحلیلی این صفحه هنوز به موتور هوشمندی متصل نشده است.'));if(state)state.textContent='پوشش در حال تکمیل';return;}
async function load(){try{if(state)state.textContent='در حال تحلیل داده‌های همین بخش';const response=await fetch('/api/intelligence/insights/'+encodeURIComponent(key),{credentials:'same-origin',headers:{Accept:'application/json'},cache:'no-store'});if(!response.ok)throw new Error('HTTP '+response.status);const items=await response.json();host.replaceChildren();if(!Array.isArray(items)||items.length===0){host.append(node('div','portal-intelligence-empty',supported.has(key)?'تحلیل داده‌های این بخش انجام شد؛ در حال حاضر هشدار عملیاتی فعالی پیدا نشد.':'قابلیت تحلیل داده‌محور این بخش هنوز به داده‌های عملیاتی متصل نشده است.'));if(state)state.textContent=supported.has(key)?'تحلیل انجام شد':'پوشش در حال تکمیل';return;}for(const item of items){const card=node('article','portal-intelligence-card is-'+(item.severity||'info'));const head=node('div','portal-intelligence-card-head');head.append(node('strong','',item.title||'بینش عملیاتی'));head.append(node('span','portal-intelligence-count',String(item.count??1)));card.append(head,node('p','',item.evidence||''),node('div','portal-intelligence-action','اقدام پیشنهادی: '+(item.recommendation||'بررسی مورد')));if(item.targetUrl){const link=node('a','', 'بررسی و اقدام');link.href=item.targetUrl;card.append(link);}host.append(card);}if(state)state.textContent=items.length+' هشدار/پیشنهاد';}catch(e){host.replaceChildren(node('div','portal-intelligence-empty','تحلیل هوشمند در این لحظه در دسترس نیست؛ عملیات اصلی ماژول مستقل از این بخش ادامه دارد.'));if(state)state.textContent='اتصال تحلیل برقرار نشد';}}
load();
})();