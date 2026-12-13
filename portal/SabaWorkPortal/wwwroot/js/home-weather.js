(() => {
  "use strict";
  const locations = {
    tehran:[35.6892,51.3890],alborz:[35.8400,50.9391],isfahan:[32.6546,51.6680],
    fars:[29.5918,52.5837],"razavi-khorasan":[36.2972,59.6067],
    "east-azerbaijan":[38.0962,46.2738],"west-azerbaijan":[37.5527,45.0761],
    ardabil:[38.2498,48.2933],bushehr:[28.9234,50.8203],chaharmahal:[32.3256,50.8644],
    "south-khorasan":[32.8663,59.2211],"north-khorasan":[37.4747,57.3290],
    khuzestan:[31.3183,48.6706],zanjan:[36.6736,48.4787],semnan:[35.5769,53.3950],
    sistan:[29.4963,60.8629],qazvin:[36.2688,50.0041],qom:[34.6416,50.8746],
    kurdistan:[35.3149,46.9988],kerman:[30.2839,57.0834],kermanshah:[34.3142,47.0650],
    kohgiluyeh:[30.6682,51.5880],golestan:[36.8390,54.4342],gilan:[37.2808,49.5832],
    lorestan:[33.4878,48.3558],mazandaran:[36.5659,53.0586],markazi:[34.0954,49.7013],
    hormozgan:[27.1865,56.2808],hamadan:[34.7992,48.5146],yazd:[31.8974,54.3569],
    ilam:[33.6374,46.4227]
  };
  const names = {
    tehran:"\u062a\u0647\u0631\u0627\u0646",alborz:"\u0627\u0644\u0628\u0631\u0632",
    isfahan:"\u0627\u0635\u0641\u0647\u0627\u0646",fars:"\u0641\u0627\u0631\u0633",
    "razavi-khorasan":"\u062e\u0631\u0627\u0633\u0627\u0646 \u0631\u0636\u0648\u06cc",
    "east-azerbaijan":"\u0622\u0630\u0631\u0628\u0627\u06cc\u062c\u0627\u0646 \u0634\u0631\u0642\u06cc",
    "west-azerbaijan":"\u0622\u0630\u0631\u0628\u0627\u06cc\u062c\u0627\u0646 \u063a\u0631\u0628\u06cc",
    ardabil:"\u0627\u0631\u062f\u0628\u06cc\u0644",bushehr:"\u0628\u0648\u0634\u0647\u0631",
    chaharmahal:"\u0686\u0647\u0627\u0631\u0645\u062d\u0627\u0644 \u0648 \u0628\u062e\u062a\u06cc\u0627\u0631\u06cc",
    "south-khorasan":"\u062e\u0631\u0627\u0633\u0627\u0646 \u062c\u0646\u0648\u0628\u06cc",
    "north-khorasan":"\u062e\u0631\u0627\u0633\u0627\u0646 \u0634\u0645\u0627\u0644\u06cc",
    khuzestan:"\u062e\u0648\u0632\u0633\u062a\u0627\u0646",zanjan:"\u0632\u0646\u062c\u0627\u0646",
    semnan:"\u0633\u0645\u0646\u0627\u0646",sistan:"\u0633\u06cc\u0633\u062a\u0627\u0646 \u0648 \u0628\u0644\u0648\u0686\u0633\u062a\u0627\u0646",
    qazvin:"\u0642\u0632\u0648\u06cc\u0646",qom:"\u0642\u0645",kurdistan:"\u06a9\u0631\u062f\u0633\u062a\u0627\u0646",
    kerman:"\u06a9\u0631\u0645\u0627\u0646",kermanshah:"\u06a9\u0631\u0645\u0627\u0646\u0634\u0627\u0647",
    kohgiluyeh:"\u06a9\u0647\u06af\u06cc\u0644\u0648\u06cc\u0647 \u0648 \u0628\u0648\u06cc\u0631\u0627\u062d\u0645\u062f",
    golestan:"\u06af\u0644\u0633\u062a\u0627\u0646",gilan:"\u06af\u06cc\u0644\u0627\u0646",
    lorestan:"\u0644\u0631\u0633\u062a\u0627\u0646",mazandaran:"\u0645\u0627\u0632\u0646\u062f\u0631\u0627\u0646",
    markazi:"\u0645\u0631\u06a9\u0632\u06cc",hormozgan:"\u0647\u0631\u0645\u0632\u06af\u0627\u0646",
    hamadan:"\u0647\u0645\u062f\u0627\u0646",yazd:"\u06cc\u0632\u062f",ilam:"\u0627\u06cc\u0644\u0627\u0645"
  };
  const $ = id => document.getElementById(id);
  const select=$("homeWeatherProvince"),current=$("homeWeatherCurrent"),forecast=$("homeWeatherForecast");
  const refresh=$("homeWeatherRefresh"),updated=$("homeWeatherUpdated");
  if(!select||!current||!forecast)return;

  const weather = code => {
    if(code===0)return ["☀️","\u0622\u0633\u0645\u0627\u0646 \u0635\u0627\u0641"];
    if(code<=2)return ["🌤️","\u06a9\u0645\u06cc \u0627\u0628\u0631\u06cc"];
    if(code===3)return ["☁️","\u0627\u0628\u0631\u06cc"];
    if(code<=48)return ["🌫️","\u0645\u0647 \u0648 \u06af\u0631\u062f\u0648\u063a\u0628\u0627\u0631"];
    if(code<=57)return ["🌦️","\u0646\u0645 \u0646\u0645 \u0628\u0627\u0631\u0627\u0646"];
    if(code<=67)return ["🌧️","\u0628\u0627\u0631\u0627\u0646"];
    if(code<=77)return ["❄️","\u0628\u0631\u0641"];
    if(code<=82)return ["🌧️","\u0631\u06af\u0628\u0627\u0631"];
    if(code<=86)return ["🌨️","\u0628\u0631\u0641 \u0648 \u0628\u0627\u0631\u0627\u0646"];
    return ["⛈️","\u0631\u0639\u062f \u0648 \u0628\u0631\u0642"];
  };
  const faNumber = value => new Intl.NumberFormat("fa-IR",{maximumFractionDigits:0}).format(value);
  const dateLabel = iso => new Intl.DateTimeFormat("fa-IR-u-ca-persian",{weekday:"short",day:"numeric",month:"short"}).format(new Date(iso+"T12:00:00"));
  const node=(tag,className,text)=>{const el=document.createElement(tag);if(className)el.className=className;if(text!==undefined)el.textContent=text;return el;};
  let controller=null;
  async function load(){
    const key=select.value,coords=locations[key];if(!coords)return;
    if(controller)controller.abort();controller=new AbortController();
    refresh?.classList.add("is-loading");refresh?.setAttribute("aria-busy","true");
    current.replaceChildren(node("span","home-weather-loading","\u062f\u0631 \u062d\u0627\u0644 \u062f\u0631\u06cc\u0627\u0641\u062a \u0627\u0637\u0644\u0627\u0639\u0627\u062a \u0647\u0648\u0627\u0634\u0646\u0627\u0633\u06cc\u2026"));
    const url=new URL("https://api.open-meteo.com/v1/forecast");
    url.search=new URLSearchParams({
      latitude:String(coords[0]),longitude:String(coords[1]),
      current:"temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m",
      daily:"weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max",
      forecast_days:"4",timezone:"Asia/Tehran",temperature_unit:"celsius",wind_speed_unit:"kmh"
    }).toString();
    try{
      const response=await fetch(url,{headers:{Accept:"application/json"},signal:controller.signal,cache:"no-store"});
      if(!response.ok)throw new Error("weather-http-"+response.status);
      const data=await response.json();if(!data.current||!data.daily)throw new Error("weather-data-empty");
      const c=data.current,condition=weather(c.weather_code);
      const summary=node("div","home-weather-summary");
      summary.append(node("span","home-weather-condition-icon",condition[0]));
      const temp=node("div","home-weather-temperature");
      temp.append(node("strong","",faNumber(Math.round(c.temperature_2m))+"°"),node("span","",condition[1]));
      summary.append(temp);
      const metrics=node("div","home-weather-metrics");
      metrics.append(node("span","", "\u062d\u0633 \u0648\u0627\u0642\u0639\u06cc "+faNumber(Math.round(c.apparent_temperature))+"°"));
      metrics.append(node("span","", "\u0631\u0637\u0648\u0628\u062a "+faNumber(c.relative_humidity_2m)+"٪"));
      metrics.append(node("span","", "\u0628\u0627\u062f "+faNumber(Math.round(c.wind_speed_10m))+" \u06a9\u06cc\u0644\u0648\u0645\u062a\u0631/\u0633\u0627\u0639\u062a"));
      summary.append(metrics,node("small","home-weather-city",names[key]));
      current.replaceChildren(summary);
      forecast.replaceChildren();
      for(let i=0;i<data.daily.time.length;i++){
        const day=node("div","home-weather-day");
        const cond=weather(data.daily.weather_code[i]);
        day.append(node("span","home-weather-day-name",dateLabel(data.daily.time[i])));
        day.append(node("span","home-weather-day-icon",cond[0]));
        day.append(node("span","home-weather-day-range",faNumber(Math.round(data.daily.temperature_2m_max[i]))+"° / "+faNumber(Math.round(data.daily.temperature_2m_min[i]))+"°"));
        day.append(node("small","home-weather-rain", "\u0627\u062d\u062a\u0645\u0627\u0644 \u0628\u0627\u0631\u0634 "+faNumber(data.daily.precipitation_probability_max?.[i]??0)+"٪"));
        forecast.append(day);
      }
      try{localStorage.setItem("saba-weather-province",key);localStorage.setItem("saba-weather-cache:"+key,JSON.stringify({at:Date.now(),data}));}catch{}
      updated.textContent="\u0622\u062e\u0631\u06cc\u0646 \u0628\u0647\u200c\u0631\u0648\u0632\u0631\u0633\u0627\u0646\u06cc: "+new Intl.DateTimeFormat("fa-IR",{hour:"2-digit",minute:"2-digit"}).format(new Date());
    }catch(error){
      if(error.name==="AbortError")return;
      let cached=null;try{cached=JSON.parse(localStorage.getItem("saba-weather-cache:"+key)||"null");}catch{}
      current.replaceChildren(node("strong","home-weather-error",cached?"\u0627\u062a\u0635\u0627\u0644 \u0628\u0631\u0642\u0631\u0627\u0631 \u0646\u0634\u062f؛ \u0622\u062e\u0631\u06cc\u0646 \u062f\u0627\u062f\u0647 \u0630\u062e\u06cc\u0631\u0647\u200c\u0634\u062f\u0647 \u0646\u0645\u0627\u06cc\u0634 \u062f\u0627\u062f\u0647 \u0645\u06cc\u200c\u0634\u0648\u062f.":"\u062f\u0631\u06cc\u0627\u0641\u062a \u0627\u0637\u0644\u0627\u0639\u0627\u062a \u0647\u0648\u0627\u0634\u0646\u0627\u0633\u06cc \u0645\u0648\u0642\u062a\u0627\u064b \u0645\u0645\u06a9\u0646 \u0646\u06cc\u0633\u062a."));
      if(cached?.data?.current){
        const c=cached.data.current,cond=weather(c.weather_code),summary=node("div","home-weather-summary");
        summary.append(node("span","home-weather-condition-icon",cond[0]));
        const temp=node("div","home-weather-temperature");temp.append(node("strong","",faNumber(Math.round(c.temperature_2m))+"°"),node("span","",cond[1]));summary.append(temp,node("small","home-weather-city",names[key]));current.append(summary);
        forecast.replaceChildren();
        const d=cached.data.daily;
        for(let i=0;i<d.time.length;i++){const day=node("div","home-weather-day");day.append(node("span","home-weather-day-name",dateLabel(d.time[i])),node("span","home-weather-day-icon",weather(d.weather_code[i])[0]),node("span","home-weather-day-range",faNumber(Math.round(d.temperature_2m_max[i]))+"° / "+faNumber(Math.round(d.temperature_2m_min[i]))+"°"));forecast.append(day);}
        updated.textContent="\u062f\u0627\u062f\u0647 \u0630\u062e\u06cc\u0631\u0647\u200c\u0634\u062f\u0647";
      }
    }finally{refresh?.classList.remove("is-loading");refresh?.removeAttribute("aria-busy");}
  }
  try{const saved=localStorage.getItem("saba-weather-province");if(saved&&locations[saved])select.value=saved;}catch{}
  select.addEventListener("change",load);refresh?.addEventListener("click",load);load();
  window.setInterval(load,30*60*1000);
})();