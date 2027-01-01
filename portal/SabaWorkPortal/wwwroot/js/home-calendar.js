(() => {
'use strict';
const root=document.getElementById('portalDeskCalendar');if(!root)return;
const fa=new Intl.NumberFormat('fa-IR',{useGrouping:false});
const fmt=new Intl.DateTimeFormat('en-US-u-ca-persian-nu-latn',{year:'numeric',month:'numeric',day:'numeric',timeZone:'UTC'});
const months=['\u0641\u0631\u0648\u0631\u062f\u06cc\u0646','\u0627\u0631\u062f\u06cc\u0628\u0647\u0634\u062a','\u062e\u0631\u062f\u0627\u062f','\u062a\u06cc\u0631','\u0645\u0631\u062f\u0627\u062f','\u0634\u0647\u0631\u06cc\u0648\u0631','\u0645\u0647\u0631','\u0622\u0628\u0627\u0646','\u0622\u0630\u0631','\u062f\u06cc','\u0628\u0647\u0645\u0646','\u0627\u0633\u0641\u0646\u062f'];
const weeks=['\u0634\u0646\u0628\u0647','\u06cc\u06a9\u0634\u0646\u0628\u0647','\u062f\u0648\u0634\u0646\u0628\u0647','\u0633\u0647\u200c\u0634\u0646\u0628\u0647','\u0686\u0647\u0627\u0631\u0634\u0646\u0628\u0647','\u067e\u0646\u062c\u0634\u0646\u0628\u0647','\u062c\u0645\u0639\u0647'];
const pad=n=>String(n).padStart(2,'0'),parts=d=>Object.fromEntries(fmt.formatToParts(d).filter(x=>x.type!=='literal').map(x=>[x.type,+x.value]));
const cmp=(a,b)=>a.year-b.year||a.month-b.month||a.day-b.day;
function fromJ(y,m,d){let lo=Date.UTC(y+620,0,1)/86400000,hi=Date.UTC(y+623,0,1)/86400000,t={year:y,month:m,day:d};while(lo<hi){let mid=Math.floor((lo+hi)/2);if(cmp(parts(new Date(mid*86400000)),t)<0)lo=mid+1;else hi=mid;}let out=new Date(lo*86400000);return cmp(parts(out),t)===0?out:null;}
const now=new Date(),today=parts(new Date(Date.UTC(now.getFullYear(),now.getMonth(),now.getDate())));
let shown={y:today.year,m:today.month},selected=fromJ(today.year,today.month,today.day),events={},notes=[],audio=null;
const iso=d=>[d.getUTCFullYear(),pad(d.getUTCMonth()+1),pad(d.getUTCDate())].join('-');
const jkey=(y,m,d)=>y+'-'+pad(m)+'-'+pad(d);
const jtext=d=>{let p=parts(d);return fa.format(p.day)+' '+months[p.month-1]+' '+fa.format(p.year);};
root.innerHTML='<header class="deskcal-top"><div class="deskcal-title"><span class="deskcal-symbol">◷</span><div><span class="deskcal-kicker">برنامه‌ریز روزانه</span><h2>تقویم رومیزی</h2><p>تقویم شمسی، مناسبت‌ها و یادآوری‌های شخصی</p></div></div><div class="deskcal-actions"><button type="button" id="dcToday">امروز</button><button type="button" id="dcNotify">فعال‌سازی اعلان</button></div></header><div class="deskcal-date-strip" aria-label="تاریخ‌های روز انتخاب‌شده"><div class="deskcal-date-cell solar"><small>تاریخ خورشیدی</small><strong id="dcSolarDate">—</strong><span id="dcSolarWeekday">—</span></div><div class="deskcal-date-cell gregorian"><small>تاریخ میلادی</small><strong id="dcGregorianDate">—</strong><span id="dcGregorianWeekday">—</span></div><div class="deskcal-date-cell hijri"><small>تاریخ قمری ایران</small><strong id="dcHijriDate">—</strong><span id="dcHijriWeekday">—</span></div><div class="deskcal-date-cell zodiac"><small>برج فلکی</small><strong id="dcZodiac">—</strong><span>بر پایه ماه خورشیدی</span></div></div><div class="deskcal-main"><section class="deskcal-month"><div class="deskcal-monthbar"><button type="button" id="dcPrev" aria-label="ماه قبل">‹</button><strong id="dcMonth"></strong><button type="button" id="dcNext" aria-label="ماه بعد">›</button></div><div class="deskcal-grid" id="dcGrid"></div><div class="deskcal-legend"><span>● امروز</span><span>● تعطیل رسمی</span><span>● یادآوری</span></div></section><aside class="deskcal-side"><div class="deskcal-selected"><span>روز انتخاب‌شده</span><strong id="dcDate"></strong><small id="dcWeekday"></small></div><section><h3>مناسبت‌ها و تعطیلات</h3><div id="dcEvents">در حال دریافت مناسبت‌ها…</div></section></aside></div><section class="deskcal-reminders"><div class="deskcal-reminder-list"><h3>یادآوری‌های این روز</h3><div id="dcNotes">یادآوری‌ای ثبت نشده است.</div></div>'+(root.dataset.authenticated==='true'?'<form id="dcForm" method="post"><input type="hidden" name="__RequestVerificationToken" id="dcToken"><input type="hidden" name="ReminderDate" id="dcJDate"><input type="hidden" name="ReminderOffsetMinutes" id="dcOffset"><label for="dcText">متن یادآوری</label><textarea id="dcText" name="ReminderText" rows="2" maxlength="4000" required placeholder="متن یادآوری را بنویسید…"></textarea><label for="dcTime">ساعت یادآوری</label><input id="dcTime" name="ReminderTime" type="time" value="09:00" required><button class="deskcal-save" type="submit">ثبت یادآوری</button><small id="dcMessage" aria-live="polite"></small></form>':'<p class="deskcal-muted">برای ثبت یادآوری وارد حساب کاربری شوید.</p>')+'</section><div class="deskcal-toast" id="dcToast" hidden role="alert"></div>';
const $=id=>document.getElementById(id);
['solar','gregorian','hijri','zodiac'].forEach((kind,i)=>{const el=document.querySelector('.deskcal-date-cell.'+kind+' small');if(el)el.textContent=['\u062a\u0627\u0631\u06cc\u062e \u062e\u0648\u0631\u0634\u06cc\u062f\u06cc','\u062a\u0627\u0631\u06cc\u062e \u0645\u06cc\u0644\u0627\u062f\u06cc','\u062a\u0627\u0631\u06cc\u062e \u0642\u0645\u0631\u06cc','\u0628\u0631\u062c \u0641\u0644\u06a9\u06cc'][i];});
const zodiacHint=document.querySelector('.deskcal-date-cell.zodiac span:last-child');if(zodiacHint)zodiacHint.textContent='\u0628\u0631\u062c \u0645\u062a\u0646\u0627\u0638\u0631 \u0628\u0627 \u0645\u0627\u0647 \u062e\u0648\u0631\u0634\u06cc\u062f\u06cc';
$('dcToken')&&($('dcToken').value=document.querySelector('#calendarAntiforgery input[name="__RequestVerificationToken"]')?.value||'');
const notesOn=d=>notes.filter(n=>{if(n.isCompleted||!n.reminderAtUtc)return false;const r=new Date(n.reminderAtUtc);return r.getUTCFullYear()===d.getUTCFullYear()&&r.getUTCMonth()===d.getUTCMonth()&&r.getUTCDate()===d.getUTCDate();});
function render(){
 const first=fromJ(shown.y,shown.m,1),next=shown.m===12?fromJ(shown.y+1,1,1):fromJ(shown.y,shown.m+1,1),count=(next-first)/86400000|0;
 $('dcMonth').textContent=months[shown.m-1]+' '+fa.format(shown.y);
 const spDate=parts(selected), pad2=n=>String(n).padStart(2,'0');
 const solarWeek=new Intl.DateTimeFormat('fa-IR',{weekday:'long',timeZone:'UTC'}).format(selected);
 const fa2=n=>fa.format(n).padStart(2,'۰');
 const greg=new Intl.DateTimeFormat('en-CA',{timeZone:'UTC',year:'numeric',month:'2-digit',day:'2-digit'}).format(selected);
 const gregWeek=new Intl.DateTimeFormat('en-US',{weekday:'long',month:'long',day:'2-digit',year:'numeric',timeZone:'UTC'}).format(selected);
 const iranHijri=new Date(selected.getTime()); iranHijri.setUTCDate(iranHijri.getUTCDate()-1);
 const hijriParts=new Intl.DateTimeFormat('ar-SA-u-ca-islamic-umalqura-nu-latn',{timeZone:'UTC',year:'numeric',month:'2-digit',day:'2-digit'}).formatToParts(iranHijri);
 const hp=Object.fromEntries(hijriParts.filter(x=>x.type!=='literal').map(x=>[x.type,x.value]));
 const hijriWeekday=new Intl.DateTimeFormat('ar-SA',{weekday:'long',timeZone:'UTC'}).format(selected);
 const hijriMonthName=new Intl.DateTimeFormat('ar-SA-u-ca-islamic-umalqura',{month:'long',timeZone:'UTC'}).format(iranHijri);
 const zodiac=['\u062d\u0645\u0644','\u062b\u0648\u0631','\u062c\u0648\u0632\u0627','\u0633\u0631\u0637\u0627\u0646','\u0627\u0633\u062f','\u0633\u0646\u0628\u0644\u0647','\u0645\u06cc\u0632\u0627\u0646','\u0639\u0642\u0631\u0628','\u0642\u0648\u0633','\u062c\u062f\u06cc','\u062f\u0644\u0648','\u062d\u0648\u062a'][spDate.month-1];
 const set=(id,value)=>{const el=$(id);if(el)el.textContent=value;};
 set('dcSolarDate',fa.format(spDate.year)+'/'+fa2(spDate.month)+'/'+fa2(spDate.day));
 set('dcSolarWeekday',solarWeek+' - '+fa2(spDate.day)+' '+months[spDate.month-1]+' '+fa.format(spDate.year));
 set('dcGregorianDate',greg);
 set('dcGregorianWeekday',gregWeek);
 const ar2=n=>new Intl.NumberFormat('ar-SA-u-nu-arab',{minimumIntegerDigits:2,useGrouping:false}).format(Number(n));
 set('dcHijriDate',new Intl.NumberFormat('ar-SA-u-nu-arab',{useGrouping:false}).format(Number(hp.year))+'/'+ar2(hp.month)+'/'+ar2(hp.day));
 set('dcHijriWeekday',hijriWeekday+' - '+ar2(hp.day)+' '+hijriMonthName+' '+new Intl.NumberFormat('ar-SA-u-nu-arab',{useGrouping:false}).format(Number(hp.year)));
 const zodiacNode=$('dcZodiac');zodiacNode.replaceChildren();const zodiacMark=document.createElement('span');zodiacMark.className='zodiac-symbol';zodiacMark.setAttribute('aria-hidden','true');zodiacMark.textContent=["♈","♉","♊","♋","♌","♍","♎","♏","♐","♑","♒","♓"][spDate.month-1];const zodiacLabel=document.createElement('span');zodiacLabel.textContent=zodiac;zodiacNode.append(zodiacMark,zodiacLabel);

 const g=$('dcGrid');g.replaceChildren();weeks.forEach(w=>{let x=document.createElement('span');x.className='deskcal-weekday';x.textContent=w;g.append(x);});
 for(let i=0;i<(first.getUTCDay()+1)%7;i++){let x=document.createElement('span');x.className='deskcal-blank';g.append(x);}
 for(let d=1;d<=count;d++){let date=fromJ(shown.y,shown.m,d),key=jkey(shown.y,shown.m,d),b=document.createElement('button');b.type='button';b.className='deskcal-day';b.textContent=fa.format(d);const isPast=cmp(parts(date),today)<0;if(isPast){b.disabled=true;b.classList.add('is-past');b.setAttribute('aria-disabled','true');}if(iso(date)===iso(selected))b.classList.add('is-selected');if(cmp(parts(date),today)===0)b.classList.add('is-today');if(date.getUTCDay()===5)b.classList.add('is-friday');if((events[key]||[]).some(e=>e.is_holiday))b.classList.add('is-holiday');if(notesOn(date).length)b.classList.add('has-note');b.addEventListener('click',()=>{selected=date;render();});g.append(b);}
 const sp=parts(selected),dayKey=jkey(sp.year,sp.month,sp.day);
 $('dcDate').textContent=jtext(selected);$('dcWeekday').textContent=new Intl.DateTimeFormat('fa-IR',{weekday:'long',timeZone:'UTC'}).format(selected);$('dcJDate').value=dayKey;const pastSelected=cmp(sp,today)<0;const reminderForm=$('dcForm');if(reminderForm){reminderForm.querySelectorAll('textarea,input,button').forEach(el=>el.disabled=pastSelected);$('dcMessage').textContent=pastSelected?'برای روزهای گذشته امکان ثبت یادآور وجود ندارد.':'';}
 const ev=$('dcEvents');ev.replaceChildren();(events[dayKey]||[]).forEach(e=>{let p=document.createElement('p');p.className='deskcal-event'+(e.is_holiday?' is-holiday':'');p.textContent=e.description;ev.append(p);});if(!ev.childNodes.length)ev.textContent='برای این روز مناسبتی ثبت نشده است.';
 const nh=$('dcNotes');nh.replaceChildren();let ns=notesOn(selected).sort((a,b)=>Date.parse(a.reminderAtUtc)-Date.parse(b.reminderAtUtc));if(!ns.length)nh.textContent='یادآوری‌ای ثبت نشده است.';ns.forEach(n=>{
  const card=document.createElement('div');card.className='deskcal-note';
  const t=document.createElement('b');t.textContent=new Intl.DateTimeFormat('fa-IR',{hour:'2-digit',minute:'2-digit'}).format(new Date(n.reminderAtUtc));
  const body=document.createElement('span');body.textContent=n.body||n.title||'';
  card.append(t,body);
  if(root.dataset.authenticated==='true'){
    const del=document.createElement('button');del.type='button';del.className='deskcal-note-delete';del.textContent=String.fromCodePoint(0x062D,0x0630,0x0641);del.setAttribute('aria-label',String.fromCodePoint(0x062D,0x0630,0x0641,32,0x06CC,0x0627,0x062F,0x0622,0x0648,0x0631));
    del.addEventListener('click',async()=>{
      if(!window.confirm('\u0627\u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u062d\u0630\u0641 \u0634\u0648\u062f\u061f'))return;
      del.disabled=true;
      try{
        const fd=new FormData();fd.set('__RequestVerificationToken',$('dcToken')?.value||'');fd.set('ReminderId',String(n.id));
        const response=await fetch('/Calendar?handler=DeleteReminder',{method:'POST',body:fd,headers:{Accept:'application/json','X-Requested-With':'XMLHttpRequest'}});
        const result=await response.json().catch(()=>({success:false}));
        if(!response.ok||!result.success)throw new Error('\u062d\u0630\u0641 \u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f.');
        notes=notes.filter(x=>x.id!==n.id);
        localStorage.setItem('saba-calendar-alerted',JSON.stringify((JSON.parse(localStorage.getItem('saba-calendar-alerted')||'[]')).filter(x=>x!==n.id)));
        render();
      }catch(error){del.disabled=false;window.alert(error.message||'\u062e\u0637\u0627 \u062f\u0631 \u062d\u0630\u0641 \u06cc\u0627\u062f\u0622\u0648\u0631\u06cc.');}
    });
    card.append(del);
  }
  nh.append(card);
});
}
function sanitizeEvents(source){
 const clean={};
 Object.entries(source||{}).forEach(([day,items])=>{
  const seen=new Set();
  clean[day]=(items||[]).filter(item=>{
   const description=String(item.description||'').trim();
   if(!description||/^\[\s*[A-Za-z]+\s+\d{1,2}(?:\s+\d{4})?\s*\]$/i.test(description))return false;
   const key=description.replace(/\s+/g,' ').toLocaleLowerCase();
   if(seen.has(key))return false;
   seen.add(key);return true;
  });
 });
 return clean;
}async function load(){
 const key='saba-calendar-'+shown.y+'-'+shown.m;
 try{let c=JSON.parse(sessionStorage.getItem(key)||'null');if(c&&Date.now()-c.at<43200000)events=sanitizeEvents(c.data);else{let r=await fetch('/Calendar?handler=Events&year='+shown.y+'&month='+shown.m);if(!r.ok)throw 0;let p=await r.json();events=sanitizeEvents(p.events||{});sessionStorage.setItem(key,JSON.stringify({at:Date.now(),data:events}));}}catch{events={};}
 if(root.dataset.authenticated==='true'){try{let r=await fetch('/Calendar?handler=Notes');if(!r.ok)throw 0;notes=(await r.json()).notes||[];}catch{notes=[];}}
 render();checkAlarms();
}
function move(n){shown.m+=n;if(shown.m<1){shown.m=12;shown.y--;}if(shown.m>12){shown.m=1;shown.y++;}selected=fromJ(shown.y,shown.m,1);events={};render();load();}
$('dcPrev').onclick=()=>move(-1);$('dcNext').onclick=()=>move(1);$('dcToday').onclick=()=>{shown={y:today.year,m:today.month};selected=fromJ(today.year,today.month,today.day);load();};
$('dcNotify').onclick=async()=>{if(!('Notification'in window)){$('dcNotify').textContent='اعلان مرورگر پشتیبانی نمی‌شود';return;}let p=await Notification.requestPermission();$('dcNotify').textContent=p==='granted'?'اعلان‌ها فعال شد':'مجوز اعلان داده نشد';try{audio=audio||new(window.AudioContext||window.webkitAudioContext)();await audio.resume();}catch{}};
function beep(){try{audio=audio||new(window.AudioContext||window.webkitAudioContext)();if(audio.state==='suspended')audio.resume();let o=audio.createOscillator(),g=audio.createGain();o.type='sine';o.frequency.setValueAtTime(880,audio.currentTime);g.gain.setValueAtTime(.001,audio.currentTime);g.gain.linearRampToValueAtTime(.18,audio.currentTime+.04);g.gain.exponentialRampToValueAtTime(.001,audio.currentTime+1.15);o.connect(g);g.connect(audio.destination);o.start();o.stop(audio.currentTime+1.2);}catch{}}
let alarmQueue=[],alarmIndex=0;
function presentNextAlarm(){const toast=$('dcToast');if(alarmIndex>=alarmQueue.length){toast.hidden=true;toast.replaceChildren();alarmQueue=[];alarmIndex=0;return;}const n=alarmQueue[alarmIndex],total=alarmQueue.length,msg=n.body||n.title||'\u0632\u0645\u0627\u0646 \u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u0631\u0633\u06cc\u062f\u0647 \u0627\u0633\u062a',time=new Intl.DateTimeFormat('fa-IR',{hour:'2-digit',minute:'2-digit'}).format(new Date(n.reminderAtUtc));toast.hidden=false;toast.replaceChildren();const head=document.createElement('div');head.className='deskcal-alert-head';const icon=document.createElement('span');icon.className='deskcal-alert-icon';icon.textContent='\u23f0';const meta=document.createElement('div');meta.className='deskcal-alert-meta';const title=document.createElement('strong');title.textContent='\u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u0633\u0631\u0631\u0633\u06cc\u062f \u0634\u062f';const count=document.createElement('small');count.textContent='\u06cc\u0627\u062f\u0622\u0648\u0631\u06cc '+(alarmIndex+1)+' \u0627\u0632 '+total+' \u00b7 \u0633\u0627\u0639\u062a '+time;meta.append(title,count);head.append(icon,meta);const body=document.createElement('p');body.className='deskcal-alert-body';body.textContent=msg;const actions=document.createElement('div');actions.className='deskcal-alert-actions';const next=document.createElement('button');next.type='button';next.className='deskcal-alert-next';next.textContent=alarmIndex+1<total?'\u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u0628\u0639\u062f\u06cc':'\u0645\u062a\u0648\u062c\u0647 \u0634\u062f\u0645';next.onclick=()=>{alarmIndex++;presentNextAlarm();};actions.append(next);toast.append(head,body,actions);}
function checkAlarms(){let seen=[];try{seen=JSON.parse(localStorage.getItem('saba-calendar-alerted')||'[]');}catch{}const due=notes.filter(n=>!n.isCompleted&&n.reminderAtUtc&&Date.parse(n.reminderAtUtc)<=Date.now()&&!seen.includes(n.id)).sort((a,b)=>Date.parse(a.reminderAtUtc)-Date.parse(b.reminderAtUtc));if(!due.length)return;due.forEach(n=>{seen.push(n.id);const msg=n.body||n.title||'\u0632\u0645\u0627\u0646 \u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u0631\u0633\u06cc\u062f\u0647 \u0627\u0633\u062a',time=new Intl.DateTimeFormat('fa-IR',{hour:'2-digit',minute:'2-digit'}).format(new Date(n.reminderAtUtc));beep();if('Notification'in window&&Notification.permission==='granted')new Notification('\u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u067e\u0648\u0631\u062a\u0627\u0644 \u0635\u0628\u0627',{body:time+' \u00b7 '+msg,tag:'saba-note-'+n.id});});localStorage.setItem('saba-calendar-alerted',JSON.stringify(seen.slice(-500)));const wasEmpty=alarmIndex>=alarmQueue.length;alarmQueue.push(...due);if(wasEmpty){alarmIndex=0;presentNextAlarm();}}
$('dcForm')?.addEventListener('submit',async e=>{e.preventDefault();let text=$('dcText').value.trim(),time=$('dcTime').value;if(!text||!time)return;let p=parts(selected),local=new Date(selected.getUTCFullYear(),selected.getUTCMonth(),selected.getUTCDate(),+time.slice(0,2),+time.slice(3,5));if(local<=new Date()){$('dcMessage').textContent='\u0628\u0631\u0627\u06cc \u062b\u0628\u062a \u06cc\u0627\u062f\u0622\u0648\u0631\u060c \u0632\u0645\u0627\u0646 \u0622\u0646 \u0628\u0627\u06cc\u062f \u062f\u0631 \u0622\u06cc\u0646\u062f\u0647 \u0628\u0627\u0634\u062f.';return;}$('dcOffset').value=new Date().getTimezoneOffset();let fd=new FormData(e.currentTarget);fd.set('ReminderDate',jkey(p.year,p.month,p.day));$('dcMessage').textContent='در حال ثبت…';try{let r=await fetch('/Calendar?handler=Reminder',{method:'POST',body:fd,headers:{Accept:'application/json','X-Requested-With':'XMLHttpRequest'}}),v=await r.json();if(!r.ok||!v.success)throw Error(v.message||'ثبت یادآوری ناموفق بود.');$('dcText').value='';$('dcMessage').textContent='یادآوری ثبت شد.';await load();}catch(err){$('dcMessage').textContent=err.message;}});
render();load();setInterval(load,60000);window.addEventListener('focus',load);document.addEventListener('visibilitychange',()=>{if(!document.hidden)load();});window.addEventListener('pageshow',load);
})();