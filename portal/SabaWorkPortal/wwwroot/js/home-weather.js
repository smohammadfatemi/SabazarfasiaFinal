(() => {
  "use strict";
  const isEnglish = (document.documentElement.lang || "fa").toLowerCase().startsWith("en");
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
    tehran:"Tehran",alborz:"Alborz",isfahan:"Isfahan",fars:"Fars",
    "razavi-khorasan":"Razavi Khorasan","east-azerbaijan":"East Azerbaijan",
    "west-azerbaijan":"West Azerbaijan",ardabil:"Ardabil",bushehr:"Bushehr",
    chaharmahal:"Chaharmahal and Bakhtiari","south-khorasan":"South Khorasan",
    "north-khorasan":"North Khorasan",khuzestan:"Khuzestan",zanjan:"Zanjan",
    semnan:"Semnan",sistan:"Sistan and Baluchestan",qazvin:"Qazvin",qom:"Qom",
    kurdistan:"Kurdistan",kerman:"Kerman",kermanshah:"Kermanshah",
    kohgiluyeh:"Kohgiluyeh and Boyer-Ahmad",golestan:"Golestan",gilan:"Gilan",
    lorestan:"Lorestan",mazandaran:"Mazandaran",markazi:"Markazi",
    hormozgan:"Hormozgan",hamadan:"Hamadan",yazd:"Yazd",ilam:"Ilam"
  };
  const $ = id => document.getElementById(id);
  const select=$("homeWeatherProvince"),current=$("homeWeatherCurrent"),forecast=$("homeWeatherForecast");
  const refresh=$("homeWeatherRefresh"),updated=$("homeWeatherUpdated");
  if(!select||!current||!forecast)return;

  const weather = code => {
    if(code===0)return ["☀️",isEnglish?"Clear sky":"آسمان صاف"];
    if(code<=2)return ["🌤️",isEnglish?"Partly cloudy":"کمی ابری"];
    if(code===3)return ["☁️",isEnglish?"Overcast":"ابری"];
    if(code<=48)return ["🌫️",isEnglish?"Fog":"مه و گردوغبار"];
    if(code<=57)return ["🌦️",isEnglish?"Drizzle":"نم‌نم باران"];
    if(code<=67)return ["🌧️",isEnglish?"Rain":"باران"];
    if(code<=77)return ["❄️",isEnglish?"Snow":"برف"];
    if(code<=82)return ["🌧️",isEnglish?"Rain showers":"رگبار"];
    if(code<=86)return ["🌨️",isEnglish?"Snow showers":"برف و باران"];
    return ["⛈️",isEnglish?"Thunderstorm":"رعد و برق"];
  };
  const formatNumber = value => new Intl.NumberFormat(isEnglish?"en-US":"fa-IR",{maximumFractionDigits:0}).format(value);
  const dateLabel = iso => new Intl.DateTimeFormat(isEnglish?"en-US":"fa-IR-u-ca-persian",{weekday:"short",day:"numeric",month:"short"}).format(new Date(iso+"T12:00:00"));
  const node=(tag,className,text)=>{const el=document.createElement(tag);if(className)el.className=className;if(text!==undefined)el.textContent=text;return el;};
  let controller=null;
  async function load(){
    const key=select.value,coords=locations[key];if(!coords)return;
    if(controller)controller.abort();controller=new AbortController();
    refresh?.classList.add("is-loading");refresh?.setAttribute("aria-busy","true");
    current.replaceChildren(node("span","home-weather-loading",isEnglish?"Loading weather data…":"در حال دریافت اطلاعات هواشناسی…"));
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
      temp.append(node("strong","",formatNumber(Math.round(c.temperature_2m))+"°"),node("span","",condition[1]));
      summary.append(temp);
      const metrics=node("div","home-weather-metrics");
      metrics.append(node("span","", (isEnglish?"Feels like ":"حس واقعی ")+formatNumber(Math.round(c.apparent_temperature))+"°"));
      metrics.append(node("span","", (isEnglish?"Humidity ":"رطوبت ")+formatNumber(c.relative_humidity_2m)+(isEnglish?"%":"٪")));
      metrics.append(node("span","", (isEnglish?"Wind ":"باد ")+formatNumber(Math.round(c.wind_speed_10m))+(isEnglish?" km/h":" کیلومتر/ساعت")));
      summary.append(metrics,node("small","home-weather-city",isEnglish?names[key]:provinceNameFa(key)));
      current.replaceChildren(summary);
      forecast.replaceChildren();
      for(let i=0;i<data.daily.time.length;i++){
        const day=node("div","home-weather-day"),cond=weather(data.daily.weather_code[i]);
        day.append(node("span","home-weather-day-name",dateLabel(data.daily.time[i])));
        day.append(node("span","home-weather-day-icon",cond[0]));
        day.append(node("span","home-weather-day-range",formatNumber(Math.round(data.daily.temperature_2m_max[i]))+"° / "+formatNumber(Math.round(data.daily.temperature_2m_min[i]))+"°"));
        day.append(node("small","home-weather-rain",(isEnglish?"Rain chance ":"احتمال بارش ")+formatNumber(data.daily.precipitation_probability_max?.[i]??0)+(isEnglish?"%":"٪")));
        forecast.append(day);
      }
      try{localStorage.setItem("saba-weather-province",key);localStorage.setItem("saba-weather-cache:"+key,JSON.stringify({at:Date.now(),data}));}catch{}
      updated.textContent=isEnglish
        ?"Last updated: "+new Intl.DateTimeFormat("en-US",{hour:"2-digit",minute:"2-digit"}).format(new Date())
        :"آخرین به‌روزرسانی: "+new Intl.DateTimeFormat("fa-IR",{hour:"2-digit",minute:"2-digit"}).format(new Date());
    }catch(error){
      if(error.name==="AbortError")return;
      let cached=null;try{cached=JSON.parse(localStorage.getItem("saba-weather-cache:"+key)||"null");}catch{}
      current.replaceChildren(node("strong","home-weather-error",cached
        ?(isEnglish?"Connection unavailable; showing saved weather data.":"اتصال برقرار نشد؛ آخرین داده ذخیره‌شده نمایش داده می‌شود.")
        :(isEnglish?"Weather data is temporarily unavailable.":"دریافت اطلاعات هواشناسی موقتاً ممکن نیست.")));
      if(cached?.data?.current){
        const c=cached.data.current,cond=weather(c.weather_code),summary=node("div","home-weather-summary");
        summary.append(node("span","home-weather-condition-icon",cond[0]));
        const temp=node("div","home-weather-temperature");temp.append(node("strong","",formatNumber(Math.round(c.temperature_2m))+"°"),node("span","",cond[1]));summary.append(temp,node("small","home-weather-city",isEnglish?names[key]:provinceNameFa(key)));current.append(summary);
        forecast.replaceChildren();
        const d=cached.data.daily;
        for(let i=0;i<d.time.length;i++){const day=node("div","home-weather-day");day.append(node("span","home-weather-day-name",dateLabel(d.time[i])),node("span","home-weather-day-icon",weather(d.weather_code[i])[0]),node("span","home-weather-day-range",formatNumber(Math.round(d.temperature_2m_max[i]))+"° / "+formatNumber(Math.round(d.temperature_2m_min[i]))+"°"));forecast.append(day);}
        updated.textContent=isEnglish?"Cached data":"داده ذخیره‌شده";
      }
    }finally{refresh?.classList.remove("is-loading");refresh?.removeAttribute("aria-busy");}
  }
  function provinceNameFa(key){
    const selectOption=[...select.options].find(x=>x.value===key);
    return selectOption?.textContent||key;
  }
  try{const saved=localStorage.getItem("saba-weather-province");if(saved&&locations[saved])select.value=saved;}catch{}
  select.addEventListener("change",load);refresh?.addEventListener("click",load);load();
  window.setInterval(load,30*60*1000);
})();