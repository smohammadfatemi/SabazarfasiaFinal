(()=> {
 "use strict";
 const nav=document.querySelector(".sidebar-nav");
 if(!nav)return;
 nav.querySelectorAll(".nav-group > summary, .nav-group-links > .side-link, .sidebar-nav > .side-link").forEach(el=>{const label=el.querySelector("span:not(.group-icon):not(.group-chevron):not(.side-icon)");if(label&&!el.hasAttribute("title"))el.title=label.textContent.trim();});
 // Keep the parent group expanded after a full page navigation to one of its
 // child routes. The server marks the matching link as .active in the layout.
 const groups=[...nav.querySelectorAll(":scope > .nav-group")];
 const currentPath=window.location.pathname.toLowerCase().replace(/\/+$/,"")||"/";
 const pathMatches=link=>{
  const href=link.getAttribute("href");
  if(!href)return false;
  try{
   const target=new URL(href,window.location.origin).pathname.toLowerCase().replace(/\/+$/,"")||"/";
   return target!=="/" && (currentPath===target || currentPath.startsWith(target+"/"));
  }catch{return false;}
 };
 const activeGroup=groups.find(group=>
  group.querySelector(".nav-group-links > .side-link.active") ||
  [...group.querySelectorAll(".nav-group-links > .side-link")].some(pathMatches)
 );
 if(activeGroup && currentPath!=="/"){
  activeGroup.open=true;
  activeGroup.classList.add("has-active-child");
 }
 // Match the requested accordion behavior: opening one group closes its peers.
 groups.forEach(group=>group.addEventListener("toggle",()=>{
  if(!group.open)return;
  groups.forEach(other=>{if(other!==group)other.open=false;});
 }));
 const user=document.body.dataset.dashboardUser||"anonymous";
 const key="saba-sidebar-layout-v1:"+user;
 const min=40,max=96;
 let saved={};
 try{saved=JSON.parse(localStorage.getItem(key)||"{}")||{};}catch{saved={};}
 const save=()=>{try{localStorage.setItem(key,JSON.stringify(saved));}catch{}};
 const idOf=(el)=>el.dataset.menuLayoutId||(el.dataset.menuLayoutId=(el.classList.contains("nav-group")?"group":"link")+":"+((el.querySelector(":scope > summary span:not(.group-icon):not(.group-chevron),:scope > span:not(.side-icon)")?.textContent||el.textContent||"menu").trim().replace(/\s+/g," ").slice(0,90)));
 const apply=(el,target=el)=>{const id=idOf(el),v=Number(saved[id]);if(Number.isFinite(v)&&v>=min&&v<=max)target.style.setProperty("--user-menu-height",v+"px");};
 const attach=(el,kind)=>{
  if(el.dataset.layoutReady)return;el.dataset.layoutReady="1";const handleHost=kind==="group"?(el.querySelector(":scope > summary")||el):el;apply(el,handleHost);
  const grip=document.createElement("button");grip.type="button";grip.className="nav-layout-grip";grip.title="Drag to reorder";grip.setAttribute("aria-label","Drag to reorder menu");grip.textContent="⠿";grip.draggable=true;
  const resize=document.createElement("span");resize.className="nav-height-grip";resize.title="Drag to change menu height";resize.setAttribute("role","separator");resize.setAttribute("aria-orientation","horizontal");resize.setAttribute("aria-label","Resize menu height");
  handleHost.append(grip,resize);
  grip.addEventListener("dragstart",e=>{e.dataTransfer.effectAllowed="move";e.dataTransfer.setData("text/plain",idOf(el));el.classList.add("nav-dragging");});
  grip.addEventListener("dragend",()=>{el.classList.remove("nav-dragging");nav.querySelectorAll(".nav-drop-target").forEach(x=>x.classList.remove("nav-drop-target"));saveOrder();});
  el.addEventListener("dragover",e=>{const moving=nav.querySelector(".nav-dragging");if(!moving||moving===el||moving.parentElement!==el.parentElement)return;e.preventDefault();el.classList.add("nav-drop-target");});
  el.addEventListener("dragleave",()=>el.classList.remove("nav-drop-target"));
  el.addEventListener("drop",e=>{const moving=nav.querySelector(".nav-dragging");if(!moving||moving===el||moving.parentElement!==el.parentElement)return;e.preventDefault();el.classList.remove("nav-drop-target");const r=el.getBoundingClientRect();const after=e.clientY>r.top+r.height/2;el.parentElement.insertBefore(moving,after?el.nextSibling:el);saveOrder();});
  let startY=0,startH=0,active=false;
  resize.addEventListener("pointerdown",e=>{e.preventDefault();active=true;startY=e.clientY;startH=handleHost.getBoundingClientRect().height;resize.setPointerCapture(e.pointerId);el.classList.add("nav-resizing");});
  resize.addEventListener("pointermove",e=>{if(!active)return;const h=Math.max(min,Math.min(max,startH+e.clientY-startY));handleHost.style.setProperty("--user-menu-height",h+"px");saved[idOf(el)]=Math.round(h);});
  const stop=()=>{if(!active)return;active=false;el.classList.remove("nav-resizing");save();};
  resize.addEventListener("pointerup",stop);resize.addEventListener("pointercancel",stop);
 };
 const saveOrder=()=>{
  const order=[...nav.children].filter(x=>x.classList.contains("nav-group")).map(idOf);
  saved.__groups=order;
  for(const group of nav.querySelectorAll(".nav-group"))saved["__links:"+idOf(group)]=[...group.querySelectorAll(":scope > .nav-group-links > .side-link")].map(idOf);
  save();
 };
 const restoreOrder=()=>{
  const groupOrder=saved.__groups;
  if(Array.isArray(groupOrder)){const groups=[...nav.querySelectorAll(":scope > .nav-group")];for(const id of groupOrder){const el=groups.find(x=>idOf(x)===id);if(el)nav.append(el);}}
  for(const group of nav.querySelectorAll(".nav-group")){const order=saved["__links:"+idOf(group)];if(!Array.isArray(order))continue;const holder=group.querySelector(":scope > .nav-group-links");if(!holder)continue;const links=[...holder.querySelectorAll(":scope > .side-link")];for(const id of order){const el=links.find(x=>idOf(x)===id);if(el)holder.append(el);}}
 };
 restoreOrder();
 nav.querySelectorAll(":scope > .nav-group").forEach(g=>{attach(g,"group");g.querySelectorAll(":scope > .nav-group-links > .side-link").forEach(a=>attach(a,"link"));});
})();