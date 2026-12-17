(()=>{
 "use strict";
 const endField=/((^|[_-])(to|end|until|through)([_-]?date)?$)|((to|end|until|through)(date|at)?$)/i;
 const isEndDate=el=>{
  const name=el.getAttribute("name")||"";
  const id=el.id||"";
  const label=el.labels?[...el.labels].map(x=>x.textContent).join(" "):"";
  const context=(el.closest("label")?.textContent||el.parentElement?.textContent||"").slice(0,100);
  return endField.test(name)||endField.test(id)||/(تاریخ\s*(پایان|تا)|پایان\s*(بازه|دوره)|تا\s*تاریخ)/i.test(label+" "+context);
 };
 const todayIso=()=>{
  const d=new Date();
  return [d.getFullYear(),String(d.getMonth()+1).padStart(2,"0"),String(d.getDate()).padStart(2,"0")].join("-");
 };
 const apply=root=>{
  root.querySelectorAll('input[type="date"]').forEach(el=>{
   if(!isEndDate(el)||el.value||el.disabled||el.readOnly)return;
   el.value=todayIso();
   el.defaultValue=el.value;
   el.dispatchEvent(new Event("input",{bubbles:true}));
   el.dispatchEvent(new Event("change",{bubbles:true}));
   el.dataset.defaultedToToday="true";
  });
 };
 if(document.readyState==="loading")document.addEventListener("DOMContentLoaded",()=>apply(document),{once:true});
 else apply(document);
 new MutationObserver(records=>records.forEach(record=>record.addedNodes.forEach(node=>{
  if(node.nodeType===1){if(node.matches?.('input[type="date"]'))apply(node.parentElement||document);else apply(node);}
 }))).observe(document.documentElement,{childList:true,subtree:true});
})();