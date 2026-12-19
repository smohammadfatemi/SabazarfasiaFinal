(() => {
  "use strict";
  const fa = new Intl.DateTimeFormat("en-US-u-ca-persian-nu-latn", {
    year: "numeric", month: "numeric", day: "numeric", timeZone: "UTC"
  });
  const digitsFa = new Intl.NumberFormat("fa-IR-u-nu-arabext", {useGrouping:false});
  const partsOf = (date) => {
    const parts = Object.fromEntries(fa.formatToParts(date).filter(x => x.type !== "literal").map(x => [x.type, Number(x.value)]));
    return {y:parts.year,m:parts.month,d:parts.day};
  };
  const tupleCompare = (a,b) => a.y-b.y || a.m-b.m || a.d-b.d;
  const utcDate = (y,m,d) => new Date(Date.UTC(y,m-1,d));
  const jalaliToDate = (jy,jm,jd) => {
    if (!Number.isInteger(jy)||!Number.isInteger(jm)||!Number.isInteger(jd)||jm<1||jm>12||jd<1||jd>31) return null;
    let lo = Date.UTC(jy+620,0,1)/86400000;
    let hi = Date.UTC(jy+623,0,1)/86400000;
    const target={y:jy,m:jm,d:jd};
    while(lo<hi){
      const mid=Math.floor((lo+hi)/2);
      const p=partsOf(new Date(mid*86400000));
      if(tupleCompare(p,target)<0) lo=mid+1; else hi=mid;
    }
    const result=new Date(lo*86400000);
    return tupleCompare(partsOf(result),target)===0 ? result : null;
  };
  const jalaliString = (date, withTime=false) => {
    const p=partsOf(date);
    const base=[digitsFa.format(p.y),digitsFa.format(p.m).padStart(2,"۰"),digitsFa.format(p.d).padStart(2,"۰")].join("/");
    if(!withTime) return base;
    return base+" "+new Intl.DateTimeFormat("fa-IR",{hour:"2-digit",minute:"2-digit",hour12:false,timeZone:"UTC"}).format(date);
  };
  const isoToDate = (value) => {
    const m=/^(\d{4})-(\d{2})-(\d{2})$/.exec(value||"");
    return m ? utcDate(+m[1],+m[2],+m[3]) : null;
  };
  const isoValue = (date) => [date.getUTCFullYear(),String(date.getUTCMonth()+1).padStart(2,"0"),String(date.getUTCDate()).padStart(2,"0")].join("-");
  const monthNames=["فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"];
  const weekNames=["ش","ی","د","س","چ","پ","ج"];
  const toAscii = value => value.replace(/[\u06F0-\u06F9\u0660-\u0669]/g,c=>String(c.charCodeAt(0)>=0x06f0?c.charCodeAt(0)-0x06f0:c.charCodeAt(0)-0x0660));
  const buildPicker = (source) => {
    if(source.dataset.jalaliReady==="1") return;
    source.dataset.jalaliReady="1";
    const hasTime=source.type==="datetime-local";
    const display=document.createElement("input");
    display.type="text"; display.className="jalali-date-display"; display.placeholder="۱۴۰۵/۰۱/۰۱";
    display.autocomplete="off"; display.inputMode="numeric"; display.dir="ltr"; display.required=source.required; source.required=false;
    display.setAttribute("aria-label",source.getAttribute("aria-label")||source.name||"تاریخ شمسی");
    const time=document.createElement("input"); if(hasTime){time.type="time";time.className="jalali-time-display";time.required=display.required;}
    const shell=document.createElement("span"); shell.className="jalali-date-shell";
    const button=document.createElement("button"); button.type="button"; button.className="jalali-date-toggle"; button.textContent="▦"; button.title="انتخاب تاریخ شمسی"; button.setAttribute("aria-label","انتخاب تاریخ شمسی");
    const panel=document.createElement("div"); panel.className="jalali-calendar"; panel.hidden=true; panel.dir="rtl";
    shell.append(display); if(hasTime){shell.append(time);if(source.value.length>=16)time.value=source.value.substring(11,16);} shell.append(button,panel);
    source.insertAdjacentElement("afterend",shell);
    source.classList.add("jalali-date-source");
    const datePart=()=>source.value?source.value.substring(0,10):"";
    const selected=isoToDate(datePart());
    let shown=selected?partsOf(selected):partsOf(new Date());
    const render=()=>{
      const first=jalaliToDate(shown.y,shown.m,1); if(!first)return;
      const next=shown.m===12?jalaliToDate(shown.y+1,1,1):jalaliToDate(shown.y,shown.m+1,1);
      const days=Math.round((next-first)/86400000);
      const offset=(first.getUTCDay()+1)%7;
      panel.replaceChildren();
      const head=document.createElement("div");head.className="jalali-calendar-head";
      const prev=document.createElement("button");prev.type="button";prev.textContent="‹";prev.setAttribute("aria-label","ماه قبل");
      const caption=document.createElement("strong");caption.textContent=digitsFa.format(shown.y)+" · "+monthNames[shown.m-1];
      const nextBtn=document.createElement("button");nextBtn.type="button";nextBtn.textContent="›";nextBtn.setAttribute("aria-label","ماه بعد");
      prev.addEventListener("click",()=>{if(--shown.m<1){shown.m=12;shown.y--;}render();});
      nextBtn.addEventListener("click",()=>{if(++shown.m>12){shown.m=1;shown.y++;}render();});
      head.append(prev,caption,nextBtn);panel.append(head);
      const grid=document.createElement("div");grid.className="jalali-calendar-grid";
      weekNames.forEach(n=>{const el=document.createElement("span");el.className="jalali-weekday";el.textContent=n;grid.append(el);});
      for(let i=0;i<offset;i++){const blank=document.createElement("span");blank.className="jalali-day-empty";grid.append(blank);}
      for(let d=1;d<=days;d++){
        const cell=document.createElement("button");cell.type="button";cell.textContent=digitsFa.format(d);
        const date=jalaliToDate(shown.y,shown.m,d);
        if(datePart()===isoValue(date))cell.classList.add("selected");
        cell.addEventListener("click",()=>{source.value=isoValue(date)+(hasTime?"T"+(time.value||"00:00"):"");source.dispatchEvent(new Event("change",{bubbles:true}));display.value=jalaliString(date);panel.hidden=true;});
        grid.append(cell);
      }
      panel.append(grid);
    };
    display.value=selected?jalaliString(selected):"";
    const commit=()=>{
      const m=/^(\d{3,4})\s*[/.-]\s*(\d{1,2})\s*[/.-]\s*(\d{1,2})$/.exec(toAscii(display.value).trim());
      if(!display.value.trim()){source.value="";display.setCustomValidity("");return !display.required;}
      const date=m?jalaliToDate(+m[1],+m[2],+m[3]):null;
      if(!date){display.setCustomValidity("تاریخ شمسی معتبر وارد کنید؛ نمونه: ۱۴۰۵/۰۱/۰۱");display.reportValidity();return false;}
      if(hasTime&&!time.value){time.setCustomValidity("Enter a valid time.");time.reportValidity();return false;} time.setCustomValidity("");source.value=isoValue(date)+(hasTime?"T"+time.value:"");display.value=jalaliString(date);display.setCustomValidity("");return true;
    };
    display.addEventListener("change",commit);
    display.addEventListener("blur",()=>{if(display.value)commit();});
    if(hasTime)time.addEventListener("change",commit);
    button.addEventListener("click",()=>{shown=datePart()?partsOf(isoToDate(datePart())):partsOf(new Date());panel.hidden=!panel.hidden;if(!panel.hidden)render();});
    source.form?.addEventListener("submit",event=>{if(!commit()){event.preventDefault();display.focus();}});
    source.addEventListener("change",()=>{const date=isoToDate(datePart());display.value=date?jalaliString(date):"";if(hasTime&&source.value.length>=16)time.value=source.value.substring(11,16);});
    source.addEventListener("reset",()=>setTimeout(()=>{const date=isoToDate(datePart());display.value=date?jalaliString(date):"";if(hasTime&&source.value.length>=16)time.value=source.value.substring(11,16);},0));
  };
  const localizeTextDates = () => {
    const walker=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT,{
      acceptNode(node){
        const p=node.parentElement;
        if(!p||/^(SCRIPT|STYLE|TEXTAREA|INPUT|CODE|PRE|NOSCRIPT)$/i.test(p.tagName)||p.closest(".jalali-date-shell"))return NodeFilter.FILTER_REJECT;
        return /\b(?:19|20|21)\d{2}[/-]\d{1,2}[/-]\d{1,2}(?:\s+\d{1,2}:\d{2})?\b/.test(node.nodeValue)?NodeFilter.FILTER_ACCEPT:NodeFilter.FILTER_REJECT;
      }
    });
    const nodes=[];while(walker.nextNode())nodes.push(walker.currentNode);
    nodes.forEach(node=>{
      node.nodeValue=node.nodeValue.replace(/\b((?:19|20|21)\d{2})[/-](\d{1,2})[/-](\d{1,2})(\s+\d{1,2}:\d{2})?\b/g,(all,y,m,d,time)=>{
        const date=utcDate(+y,+m,+d);if(Number.isNaN(date.getTime()))return all;
        return jalaliString(date,!!time)+(time||"");
      });
    });
  };
  const observeDynamicDates=()=>{
    if(typeof MutationObserver==="undefined"||!document.body)return;
    let queued=false;
    const observer=new MutationObserver(records=>{
      if(!records.some(r=>r.type==="childList"||r.type==="characterData"))return;
      if(queued)return;queued=true;
      queueMicrotask(()=>{queued=false;document.querySelectorAll('input[type="date"],input[type="datetime-local"]').forEach(buildPicker);localizeTextDates();});
    });
    observer.observe(document.body,{childList:true,subtree:true,characterData:true});
  };
  document.addEventListener("DOMContentLoaded",()=>{
    document.querySelectorAll('input[type="date"],input[type="datetime-local"]').forEach(buildPicker);
    localizeTextDates();
    observeDynamicDates();
  });
})();
