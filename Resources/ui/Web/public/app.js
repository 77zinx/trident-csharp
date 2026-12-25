/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
/* Trident Macro original frontend. AGPL-3.0-only. */
'use strict';
const $ = id => document.getElementById(id);
const icons = {
  fish:'<path d="M2.6 21.2 9 10.5Q14 2 21 4.5l-2 10.3"/><path d="m2.6 21.2 3.1-5.1" stroke-width="3"/><circle cx="9.4" cy="15.2" r="2.6"/><path d="M19 14.8v2.7a2.5 2.5 0 0 1-5 0v-1.2l1.6 1.1"/>',
  layers:'<path d="m12 3 9 5-9 5-9-5 9-5Z"/><path d="m3 12 9 5 9-5M3 16l9 5 9-5"/>',
  settings:'<circle cx="12" cy="12" r="3"/><path d="M19 12a7 7 0 0 0-.1-1.2l2-1.6-2-3.4-2.4.9a7 7 0 0 0-2-1.1L14 3h-4l-.5 2.6a7 7 0 0 0-2 1.1l-2.4-.9-2 3.4 2 1.6a7 7 0 0 0 0 2.4l-2 1.6 2 3.4 2.4-.9a7 7 0 0 0 2 1.1L10 21h4l.5-2.6a7 7 0 0 0 2-1.1l2.4.9 2-3.4-2-1.6c.1-.4.1-.8.1-1.2Z"/>',
  window_minimize:'<path d="M5 17h14"/>',
  window_maximize:'<rect x="5.5" y="5.5" width="13" height="13" rx=".7"/>',
  window_restore:'<path d="M9 5h10v10M5 9h10v10H5z"/>',
  window_close:'<path d="m6 6 12 12M18 6 6 18"/>',
  refresh:'<path d="M20 7v5h-5M4 17v-5h5"/><path d="M6 7a7 7 0 0 1 12-1l2 6M4 12l2 6a7 7 0 0 0 12-1"/>',
  play:'<path d="m9 5 11 7-11 7V5Z"/>',
  stop:'<rect x="6" y="6" width="12" height="12" rx="2"/>',
  chevron:'<path d="m6 9 6 6 6-6"/>',
  sliders:'<path d="M4 6h16M4 12h16M4 18h16"/><circle cx="8" cy="6" r="2" fill="var(--surface)"/><circle cx="15" cy="12" r="2" fill="var(--surface)"/><circle cx="10" cy="18" r="2" fill="var(--surface)"/>',
  totem:'<path fill="currentColor" fill-rule="evenodd" stroke="none" d="M9 2h6q1 0 1 1v6h6v4l-6 3v6H8v-6l-6-3V9h6V3q0-1 1-1Z M9.5 4h1.5v3.5H9.5Z M13 4h1.5v3.5H13Z M15.25 14a3.25 3.25 0 1 1-6.5 0 3.25 3.25 0 1 1 6.5 0Z M13.75 14a1.75 1.75 0 1 1-3.5 0 1.75 1.75 0 1 1 3.5 0Z"/>',
  magnifier:'<circle cx="10" cy="10" r="7.2"/><path d="m15.2 15.2 5.9 5.9" stroke-width="2.6"/><path d="M6.3 9.8a3.9 3.9 0 0 1 3.4-3.7" stroke-width="1.3"/>',
  aquarium:'<path d="M2 12C5 6.3 11 4.3 17 10l5-4-1.2 6 1.2 6-5-4C11 19.7 5 17.7 2 12Z" fill="currentColor" fill-opacity=".18"/><path d="M9 6.8 12 4l2.4 4.1M9 17.2l3 2.8 2.4-4.1M8.6 7.1a8 8 0 0 1 0 9.8" stroke-width="1.4"/><circle cx="6" cy="11.5" r="1.1" fill="currentColor" stroke="none"/>',
  relic:'<path fill="currentColor" fill-rule="evenodd" stroke="none" d="M8 2h8l2 2 4 10v4l-3 3-13 1-4-4v-4L6 4Z M5 16l3-3V8l3-5 5.5 4v7L15 15V8l-3.5-2.5-1.7 3V14l-2.5 2Z M10.5 11l2-1 1.8 1-2 1Z M3 16.5Q12 18 21 14v2Q12 20 3 18Z"/>',
  palette:'<path d="M12 3a9 9 0 1 0 0 18c2 0 2.6-1.8 1.6-3.2a2 2 0 0 1 1.6-3.3H18c2 0 3-1.5 3-3.5 0-4.4-4-8-9-8Z"/><g fill="currentColor" stroke="none"><circle cx="7" cy="12" r="1.3"/><circle cx="9" cy="8" r="1.3"/><circle cx="14" cy="7" r="1.3"/><circle cx="17.5" cy="10.5" r="1.3"/></g>',
  webhook:'<circle cx="12" cy="5" r="2.5"/><circle cx="5" cy="17" r="2.5"/><circle cx="19" cy="17" r="2.5"/><path d="M10.8 7.2 6.2 14.8M13.2 7.2l4.6 7.6M7.5 17h9"/>'
};
function icon(name) {return '<svg aria-hidden="true" viewBox="0 0 24 24">'+(icons[name]||'')+'</svg>';}
function hydrateIcons(root=document) {root.querySelectorAll('[data-icon]').forEach(el=>el.innerHTML=icon(el.dataset.icon));}
const tuning = [
 ['update_rate','Update rate',1,35,1,'1–35 ms','Interval between balancing updates.'],
 ['prediction_strength','Prediction strength',1,20,.1,'1–20','How far ahead the controller predicts movement.'],
 ['neutral_duty_cycle','Neutral duty cycle',.2,.6,.01,'0.20–0.60','Base hold versus release bias.'],
 ['close_threshold','Close threshold',.01,.1,.01,'0.01–0.10','Distance at which fine balancing begins.'],
 ['velocity_damping','Velocity damping',10,60,1,'10–60','Speed threshold for stronger correction.'],
 ['proportional_gain','Proportional gain',.1,1.5,.01,'0.10–1.50','Strength of the correction for position error.'],
 ['derivative_gain','Derivative gain',0,1,.01,'0.00–1.00','Strength of the correction for movement speed.'],
 ['edge_boundary','Edge boundary',.02,.3,.01,'0.02–0.30','Threshold for edge recovery.']
];
const totemNames=["Sundial Totem","Smokescreen Totem","Tempest Totem","Clearcast Totem","Aurora Totem","Windset Totem","Stormbringer Totem","Eclipse Totem","Starfall Totem","Rainbow Totem","Shiny Totem","Sparkling Totem","Northstar Borealis Totem","Mutation Totem"];
const totemIds=[0,1,2,3,4,5,6,7,8,9,19,20,33,34]; // Stable profile keys
const totemGroups={
 'weather-choice':['Weather condition',[1,2,3,5,6,7]],
 'server-events':['Server Events',[4,8,12,9]],
 'catch-effects':['Catch Effects',[13,11,10]]
};
const attributeNames=['Shiny','Sparkling','Alpha'];
const regularMutations=["Abyssal","Albino","Amber","Bioluminescent","Boreal","Coral","Crimson","Darkened","Decayed","Electric","Entrenched","Fallen","Fossilized","Frozen","Glossy","Greedy","Gusty","Hexed","Honey","Lunar","Midas","Mosaic","Mourned","Mythical","Negative","Petrified","Poisoned","Scorched","Shrouded","Silver","Spirit","Translucent","Vined"];
const eventMutations=["Awesome","Beached","Beachy","Birthday","Corn","Doomed","Eerie","Eldritch","Festive","Frightful","Ghastly","Gingerbread","Gravy","Grim","Jack-o'","Jingle Bell","Jolly","Liberty","Lucky Gold","Merry","Minty","New Years","Paradise","Peppermint","Popsicle","Pumpkin","Sinister","Spooky","Summer","Super-Tanned","Sweet","Tanned","Thankful","Tropical","Vile","Webbed"];
function mutationPicker(){
  return select('mutation','Target mutation',[['','Any mutation'],...regularMutations]);
}
const summaryFlags=[
 ['webhook_summary_fish','Fish caught / lost'],['webhook_summary_success_rate','Success rate'],
 ['webhook_summary_rod','Rod'],['webhook_summary_config','Active config'],
 ['webhook_summary_totem_state','Auto totem state'],['webhook_summary_totem_pops','Totems used'],
 ['webhook_summary_session_time','Session runtime'],['webhook_summary_cast_timeouts','Cast timeouts'],
 ['webhook_alert_totem_failed','Alert when a totem fails']
];
const themeKeys=[['accent_color','Accent'],['bg_color','Background'],['text_color','Text'],['border_color','Border']];
const hotkeys=[['start_macro','Start / stop macro'],['stop_appraise','Stop appraisal'],['fix_roblox','Reattach Roblox'],['reload','Reload interface']];
const addons=[
 {id:'Auto totems',slug:'totems',title:'Auto totems',description:'Set time and weather independently, then choose events and catch effects.',icon:'totem'},
 {id:'Appraisal',slug:'appraisal',title:'Appraisal',description:'Repeat appraisals until the target appears',icon:'magnifier'},
 {id:'Aquarium',slug:'aquarium',title:'Auto aquarium',description:'Feed fish and restock between catches.',icon:'aquarium'},
 {id:'Recharge',slug:'recharge',title:'Enchanting',description:'Manage how your rod uses relics.',icon:'relic'},
 {id:'Webhook',slug:'webhook',title:'Webhook',description:'Optional Discord summaries for Auto Fishing. Save each session.',icon:'webhook'}
];
const number=(id,label,min,max,step=1)=>'<label class="field-label"><span>'+label+'</span><input id="'+id+'" type="number" min="'+min+'" max="'+max+'" step="'+step+'" required></label>';
const select=(id,label,options)=>'<label class="field-label"><span>'+label+'</span><select id="'+id+'">'+options.map(v=>'<option value="'+(Array.isArray(v)?v[0]:v)+'">'+(Array.isArray(v)?v[1]:v)+'</option>').join('')+'</select></label>';
const toggle=(id,label)=>'<div class="form-row"><span>'+label+'</span><label class="switch" aria-label="'+label+'"><input type="checkbox" id="'+id+'"><span></span></label></div>';
const saveButton=(action,label='Save')=>'<button class="button primary" data-action="'+action+'">'+label+'</button>';
function body(slug) {
  switch(slug){
    case 'totems': {
      const picker=id=>{
        const [label,indices]=totemGroups[id];
        const slots=indices.map(i=>'<input hidden type="checkbox" id="totem-'+totemIds[i]+'"><small hidden id="slot-'+i+'">Not checked</small>').join('');
        const options=indices.map(i=>'<option value="'+i+'">'+totemNames[i].replace(/ Totem$/,'')+'</option>').join('');
        return '<div><div class="totem-heading"><label for="'+id+'">'+label+'</label>'+slots+'</div><select id="'+id+'"><option value="off">Off</option>'+options+'</select></div>';
      };
      return '<div class="totem-settings"><div><div class="totem-heading"><input hidden type="checkbox" id="totem-0"><select hidden id="totem-time"><option>Day</option><option>Night</option></select><small>Sundial · <span id="slot-0">Not checked</span></small></div>'
        +'<select aria-label="Time of day" id="sundial-choice"><option>Off</option><option>Day</option><option>Night</option></select></div>'
        +picker('weather-choice')+picker('server-events')+picker('catch-effects')+'</div>'
        +'<div class="totem-controls"><label class="form-row">Timeout (seconds)<input id="totem-timeout" type="number" min="1" max="120" step="1" required></label>'
        +toggle('totem-protect','Public server protection')+'</div>'
        +'<div class="actions totem-footer"><span class="help">Keep all selected totems in your hotbar.</span><button class="button" data-action="check_totems">Check hotbar</button>'+saveButton('totems')+'</div>';
    }
    case 'appraisal': return '<label class="field-label">Session limit in C$ (0 = unlimited)<input id="appraisal-limit" type="number" min="0" max="999999999999" value="0"></label>'
      +'<div id="mutation-panel" class="form-grid">'+mutationPicker()+'<label class="field-label"><span>Custom mutation</span><div class="inline-field"><input type="text" id="custom-mutation" maxlength="80" placeholder="Mutation name"><button type="button" class="small-button" id="add-mutation">Add</button></div></label></div>'
      +'<div id="attributes-panel"><div class="target-attributes">'+attributeNames.map(n=>'<label class="totem-option"><input type="checkbox" id="attr-'+n+'">'+n+'</label>').join('')+'</div>'+select('fish-size','Size',[['','Any size'],'Big','Giant'])+'</div><small id="target-summary" aria-live="polite"></small>'
      +'<div class="form-row"><span id="appraise-status" class="accent">Open the priced repeat option and start. Trident finds and clicks it. Use the start/stop hotkey to stop.</span></div><div class="actions"><button class="button" data-action="stop_appraise">Stop appraisal</button>'+saveButton('appraisal')+'</div>';
    case 'aquarium': return '<div class="form-grid aquarium-grid">'+number('aquarium-minutes','Repeat every (minutes)',1,1440)+toggle('aquarium-restock','Restock with in-game C$')+'</div><div class="actions">'+saveButton('aquarium')+'</div>';
    case 'recharge': return '<div class="form-grid recharge-grid">'+select('recharge-relic','Relic',[])+number('recharge-low','Recharge below (%)',0,100,.1)+number('recharge-high','Recharge up to (%)',0,100,.1)+'</div><p class="help">Consumes the selected visible relic. Requires an owned Enchant Anywhere pass.</p><div class="actions">'+saveButton('recharge')+'</div>';
    case 'webhook': return '<label class="field-label"><span>Webhook URL</span><input type="password" id="webhook-url" placeholder="https://…" maxlength="2048"></label>'
      +'<div class="form-grid" style="margin-top:10px">'+number('webhook-interval','Summary interval (minutes)',1,100000)+'</div><div class="toggle-grid">'+summaryFlags.map(([key,label])=>toggle(key,label)).join('')+'</div>'
      +'<div class="actions"><button class="button" data-action="webhook_test">Send test</button>'+saveButton('webhook')+'</div>';
  }
}
$('tuning-fields').innerHTML=tuning.map(([key,label,min,max,step,range,help])=>'<div class="tune-row"><div class="tune-copy"><label for="'+key+'" title="'+help+'">'+label+'</label><small>'+range+'</small></div><input id="'+key+'" aria-label="'+label+'" type="number" min="'+min+'" max="'+max+'" step="'+step+'" required></div>').join('');
$('casting-fields').innerHTML='<div class="form-grid">'+select('cast-mode','Cast mode',[['perfect','Perfect'],['short','Short'],['custom','Custom']])+number('cast-power-custom','Custom power (%)',1,100,.1)+number('cast-timeout','Cast timeout (seconds)',5,86400,.1)+number('pre-cast','Cycle start delay (ms)',0,86400000)+number('post-cast','Post-cast delay (ms)',0,86400000)+number('fishing-delay','Fishing action delay (ms)',0,86400000)+number('completion','Completion threshold (%)',0,100,.1)+number('shake','Shake interval (ms)',0,86400000)+'</div>'+toggle('cast-retry','Cast again on timeout')+'<div class="actions">'+saveButton('casting')+'</div>';
document.querySelector('.sidebar nav').insertAdjacentHTML('beforeend',addons.map(a=>'<button class="nav-item" data-page="'+a.slug+'" title="'+a.title+'" aria-label="'+a.title+'"><span class="nav-icon" data-icon="'+a.icon+'"></span><span>'+a.title+'</span></button>').join(''));
document.querySelector('.sidebar nav [data-page="webhook"]').insertAdjacentHTML('beforebegin','<button class="nav-item" data-page="appearance" title="Appearance" aria-label="Appearance"><span class="nav-icon" data-icon="palette"></span><span>Appearance</span></button>');
$('settings-page').insertAdjacentHTML('beforebegin',addons.map(a=>'<section class="page feature-page" id="'+a.slug+'-page" aria-labelledby="'+a.slug+'-title"><div id="addon-'+a.slug+'"><header class="page-header"><div><h1 id="'+a.slug+'-title">'+a.title+'</h1><p class="help">'+a.description+'</p></div><label class="feature-check"><span class="check-label" id="'+a.slug+'-state">Off</span><input type="checkbox" id="'+a.slug+'-enabled" aria-label="Enable '+a.title+'"></label></header><div class="surface"><div class="body-content" id="'+a.slug+'-fields">'+body(a.slug)+'</div></div></div></section>').join(''));
$('hotkey-fields').innerHTML=hotkeys.map(([name,label])=>'<div class="setting-row"><span>'+label+'</span><div class="hotkey-control"><input id="hk-'+name+'" data-hotkey="'+name+'" type="text" readonly placeholder="Press a key" aria-label="'+label+' hotkey"><button class="small-button" data-clear-hotkey="'+name+'">Clear</button></div></div>').join('');
$('appearance-fields').innerHTML='<div class="setting-row"><span>Theme</span><select id="theme-select" aria-label="Theme"></select></div><div class="palette">'+themeKeys.map(([key,label])=>'<label class="field-label"><span>'+label+'</span><div class="color-control"><input type="color" id="color-'+key+'" aria-label="'+label+' colour"><input type="text" id="hex-'+key+'" maxlength="6" aria-label="'+label+' hex"></div></label>').join('')+'</div>';
const altarTargets={
 'Enchant Relic':'Abyssal|Blessed|Breezed|Chaotic|Chronos|Clever|Controlled|Divine|Flashline|Ghastly|Hasty|Hunter|Insight|Long|Lucky|Momentum|Mutated|Noir|Quality|Resilient|Sacrificial|Scavenger|Scrapper|Sea King|Steady|Storming|Swift|Unbreakable|Wormhole',
 'Exalted Relic':'Anomalous|Ferocious|Herculean|Immortal|Mystical|Piercing|Quantum|Sea Overlord',
 'Cosmic Relic':'Cryogenic|Glittered|Overclocked|Sea Prince|Tenacity|Tryhard|Vicious|Wise'
};

function enchantSection(id,title,description,symbol){
 const el=document.createElement('div');
 el.className='accordion';
 el.id=id+'-panel';
 el.innerHTML='<div class="accordion-heading"><button class="accordion-title-button" type="button" aria-expanded="false" aria-controls="'+id+'-content"><span class="feature-icon" data-icon="'+symbol+'"></span><span class="feature-copy"><strong>'+title+'</strong><small>'+description+'</small></span></button>'
   +'<button class="chevron" type="button" aria-label="Toggle '+title+' settings" aria-expanded="false" aria-controls="'+id+'-content" data-icon="chevron"></button></div>'
   +'<div class="accordion-reveal" id="'+id+'-content" inert><div class="accordion-inner"></div></div>';
 return el;
}
const rechargeFields=$('recharge-fields');
const sections=rechargeFields.parentElement;
sections.className='accordion-list';
const altarPanel=enchantSection('altar','Auto Enchant','Roll for a target enchant at the Keepers Altar.','relic');
const rechargePanel=enchantSection('recharge','Sovereign Recharge','Recharge Keeperbound rod power while fishing.','refresh');
altarPanel.querySelector('.chevron').insertAdjacentHTML('beforebegin','<label class="feature-check"><span class="check-label" id="altar-state">Off</span><input type="checkbox" id="altar-enabled" aria-label="Enable Auto Enchant"></label>');
altarPanel.querySelector('.accordion-inner').innerHTML='<div class="body-content"><div class="form-grid">'+select('altar-relic','Relic',Object.keys(altarTargets))+select('altar-target','Primary enchant',[])+'</div><p class="help">Hold the selected relic. Auto Enchant may use all held relics.</p><p class="accent" id="altar-status" role="status"></p></div>';
$('recharge-enabled').setAttribute('aria-label','Enable Sovereign Recharge');
rechargePanel.querySelector('.chevron').before($('recharge-enabled').closest('.feature-check'));
rechargePanel.querySelector('.accordion-inner').append(rechargeFields);
sections.append(altarPanel,rechargePanel);
for(const panel of [altarPanel,rechargePanel]){
 const enable=panel.querySelector('input[type=checkbox]');
 enable.addEventListener('change',()=>{if(enable.checked)setAccordion(panel,true);});
}
function optionSection(key,title,content){
 const section=document.createElement('div');
 section.id=key+'-section';
 section.className='accordion option-section';
 section.innerHTML='<button type="button" class="accordion-heading" aria-expanded="false" aria-controls="'+key+'-options"><strong>'+title+'</strong><span class="option-value" id="'+key+'-value"></span><span class="chevron" data-icon="chevron"></span></button><div class="accordion-reveal" id="'+key+'-options" inert><div class="accordion-inner"></div></div>';
 content.before(section);
 section.querySelector('.accordion-inner').append(content);
}
optionSection('mutation','Mutation',$('mutation-panel'));
optionSection('attributes','Attributes',$('attributes-panel'));
for(const [id,title] of [['sundial-choice','Time of day'],...Object.entries(totemGroups).map(([key,[name]])=>[key,name])]){
 const picker=$(id),row=picker.parentElement;
 picker.setAttribute('aria-label',title);
 row.className='totem-picker';
 row.querySelector('label')?.remove();
 optionSection(id,title,row);
}
hydrateIcons();
let currentPage='fishing',toastTimer;
const dirty=new Set();
const bridge=window.chrome?.webview;
for(const [id,action] of [['window-minimize','window_minimize'],['window-maximize','window_toggle_maximize'],['window-close','window_close']]){
  const button=$(id);
  button.disabled=!bridge;
  button.addEventListener('click',()=>{if(bridge)bridge.postMessage({action});});
}
function displayWindowState(maximized){
  const button=$('window-maximize');
  const label=maximized?'Restore':'Maximize';
  button.setAttribute('aria-label',label);
  button.title=label;
  button.querySelector('[data-icon]').innerHTML=icon(maximized?'window_restore':'window_maximize');
}

$('appraisal-enabled').checked=false;
document.querySelector('#addon-appraisal .feature-check').title='Enable Auto Appraise in Auto Fishing';
const groupIds={tuning:'tuning-fields',casting:'casting-fields',totems:'totems-fields',appraisal:'appraisal-fields',aquarium:'aquarium-fields',recharge:'recharge-fields',webhook:'webhook-fields',appearance:'appearance-fields'};
for(const [group,id] of Object.entries(groupIds)) {
  $(id).addEventListener('input',()=>dirty.add(group));
  $(id).addEventListener('change',()=>dirty.add(group));
}
function showPage(page,openCasting=false){
  if(!['fishing',...addons.map(a=>a.slug),'appearance','settings'].includes(page))return;
  currentPage=page;
  document.querySelectorAll('.page').forEach(el=>el.classList.toggle('active',el.id===page+'-page'));
  document.querySelectorAll('.nav-item').forEach(el=>el.classList.toggle('active',el.dataset.page===page));
  $('workspace').scrollTop=0;
  if(openCasting){
    setAccordion($('casting-accordion'),true);
    setTimeout(()=>$('casting-accordion').scrollIntoView({behavior:'smooth',block:'nearest'}),80);
  }
}
document.querySelectorAll('.nav-item').forEach(el=>el.addEventListener('click',()=>showPage(el.dataset.page)));
function setAccordion(el,open){
  el.classList.toggle('open',open);
  el.querySelectorAll('[aria-expanded]').forEach(b=>b.setAttribute('aria-expanded',String(open)));
  el.querySelector('.accordion-reveal').inert=!open;
}
document.querySelectorAll('.accordion').forEach(el=>{
  const handler=()=>{
    const open=!el.classList.contains('open');
    setAccordion(el,open);
  };
  el.querySelectorAll('.accordion-title-button,button.chevron,button.accordion-heading').forEach(b=>b.addEventListener('click',handler));
});
function notify(text,error=false){
  if(!text)return;
  const toast=$('toast');
  toast.textContent=text;toast.classList.toggle('error',error);toast.classList.add('show');
  clearTimeout(toastTimer);toastTimer=setTimeout(()=>toast.classList.remove('show'),4500);
}
function setValue(id,v){const el=$(id);if(el&&v!==undefined&&v!==null&&el.value!==String(v))el.value=String(v);}
function setCheck(id,v){const el=$(id);if(el)el.checked=!!Number(v);}
function text(id,v){$(id).textContent=v??'—';}
function numeric(id){
  const el=$(id);
  if(!el.checkValidity()||el.value===''){el.focus();el.reportValidity();throw Error('Check the highlighted field.');}
  return Number(el.value);
}
function checked(id){return $(id).checked?1:0;}
function val(id){return $(id).value;}
function replaceOptions(id,options,value){
  const el=$(id);const arr=options.map(String);
  if(JSON.stringify([...el.options].map(o=>o.value))!==JSON.stringify(arr)){
    el.replaceChildren(...arr.map(v=>{const option=document.createElement('option');option.value=v;option.textContent=v;return option;}));
  }
  if(arr.includes(String(value)))el.value=String(value);
}
function formatHotkey(h){
  if(!h)return 'Not assigned';
  return h.replace(/[\^!+#]/g,c=>({'^':'Ctrl + ','!':'Alt + ','+':'Shift + ','#':'Win + '})[c]);
}
function applyPalette(colors){
  if(!colors)return;
  const r=document.documentElement.style;
  const hex=(k,f)=>/^[a-fA-F0-9]{6}$/.test(colors[k]||'')?'#'+colors[k]:f;
  const bg=hex('bg_color','#101315'), accent=hex('accent_color','#78D9D4'), ink=hex('text_color','#edf3f3'), border=hex('border_color','#303a3d');
  bridge?.postMessage({action:'frame_color',background:border});
  r.setProperty('--bg',bg);r.setProperty('--accent',accent);r.setProperty('--text',ink);r.setProperty('--line',border);
  r.setProperty('--rail','color-mix(in srgb, '+bg+' 91%, '+border+')');
  r.setProperty('--surface','color-mix(in srgb, '+bg+' 75%, '+border+')');
  r.setProperty('--surface-hover','color-mix(in srgb, '+bg+' 57%, '+border+')');
  r.setProperty('--field','color-mix(in srgb, '+bg+' 52%, '+border+')');
  r.setProperty('--muted','color-mix(in srgb, '+ink+' 65%, '+bg+')');
  const n=parseInt(ink.slice(1),16),light=(((n>>16)&255)*.299+((n>>8)&255)*.587+(n&255)*.114)>128;
  document.documentElement.style.colorScheme=light?'dark':'light';
  const a=parseInt(accent.slice(1),16),al=(((a>>16)&255)*.299+((a>>8)&255)*.587+(a&255)*.114)>128;
  r.setProperty('--accent-ink',al?'#102122':'#ffffff');
}
function handleMessage(message){
  if(message?.type==='offset_catalog'){
    text('offset-source',message.source||'No secondary folder');
    $('online-offsets').checked=!!message.online;
  }
  if(!message||typeof message!=='object')return;
  if(!fishing && ['connection_probe','idle_rod','hotbar'].includes(message.type)){
    text('rod-slot',message.rodSlot?' · Slot '+message.rodSlot:'');
    totemNames.forEach((_,i)=>text('slot-'+i,message.slots?.[i]||'Not checked'));
    if(message.verified || message.type==='idle_rod'||message.type==='hotbar')text('rod-name',message.rod||'Rod not identified');
  }
  if(message.type==='idle_rod')return;
  if(message.type==='fishing')return renderFishing(message);
  if(message.type==='fish_toggle')return fishAction('start_stop');
  if(message.type==='connection_probe'){showProbe(message);return;}
  if(message.type==='offset_catalog'){showCatalog(message);return;}
  if(message.type==='window_state'){document.body.classList.toggle('window-max',!!message.maximized);
    document.body.style.setProperty('--rim-radius',((message.radiusPx||24)/window.devicePixelRatio)+'px');
    displayWindowState(!!message.maximized);return;}
  if(message.type==='shortcut_state'){
    for(const [name] of hotkeys)setValue('hk-'+name,formatHotkey(message.keys[name]));
    if(message.error)notify(message.error,true);
  }
  if(message.type==='hotbar'){
    totemNames.forEach((_,i)=>text('slot-'+i,message.slots?.[i]||'Not checked'));
    notify(message.error||'Hotbar checked',!!message.error);
  }
}
$('cast-mode').addEventListener('change',()=>{$('cast-power-custom').disabled=val('cast-mode')!=='custom';});
$('always-top').addEventListener('change',()=>{});
function targetList(){
  return [val('mutation'),...attributeNames.filter(n=>checked('attr-'+n)),val('fish-size')].filter(Boolean);
}
function showTargets(){
  const list=targetList();
  text('mutation-value',val('mutation')||'Any mutation');
  text('attributes-value',[...attributeNames.filter(n=>checked('attr-'+n)),val('fish-size')].filter(Boolean).join(' + ')||'Any attributes');
  text('target-summary',list.length?'Stop when all match: '+list.join(' + '):'Choose at least one mutation, attribute or size.');
}
function switchTargetTab(name){setAccordion($(name+'-section'),true);}
$('appraisal-fields').addEventListener('change',showTargets);
function restoreTargets(){
  const old=(localStorage.getItem('trident.mutation')||'').trim();
  const legacy=[...attributeNames,'Big','Giant'].find(n=>n.toLowerCase()===old.toLowerCase());
  let attrs=[];
  try{const a=JSON.parse(localStorage.getItem('trident.attributes'));if(Array.isArray(a))attrs=a;}catch{}
  if(legacy)attrs.push(legacy);
  for(const n of attributeNames)$('attr-'+n).checked=attrs.includes(n);
  $('fish-size').value=['Big','Giant'].find(n=>attrs.includes(n))||'';
  const name=legacy || eventMutations.some(n=>n.toLowerCase()===old.toLowerCase())?'':old;
  if(name && !regularMutations.includes(name))$('mutation').add(new Option(name,name));
  $('mutation').value=name;
  if(legacy)switchTargetTab('attributes');
  showTargets();
}$('add-mutation').addEventListener('click',()=>{
  const v=val('custom-mutation').trim();if(!v){notify('Enter a mutation name.',true);return;}
  if([...attributeNames,'Big','Giant'].some(n=>n.toLowerCase()===v.toLowerCase())){
    switchTargetTab('attributes');notify('Choose this in Attributes.',true);return;
  }
  const el=$('mutation');if(![...el.options].some(o=>o.value===v)){const option=document.createElement('option');option.value=v;option.textContent=v;el.append(option);}el.value=v;showTargets();$('custom-mutation').value='';dirty.add('appraisal');
});
function paletteValues(){
  const colors={};for(const [key]of themeKeys){const h=val('hex-'+key).replace(/^#/,'');if(!/^[0-9a-fA-F]{6}$/.test(h))throw Error('Use six-digit hex colours.');colors[key]=h;}return colors;
}
for(const [key]of themeKeys){
  $('color-'+key).addEventListener('input',()=>{setValue('hex-'+key,val('color-'+key).slice(1).toUpperCase());setValue('theme-select','Custom');dirty.add('appearance');try{applyPalette(paletteValues());}catch{}});
  $('hex-'+key).addEventListener('change',()=>{const h=val('hex-'+key).replace(/^#/,'');if(/^[0-9a-fA-F]{6}$/.test(h)){setValue('hex-'+key,h);setValue('color-'+key,'#'+h);setValue('theme-select','Custom');dirty.add('appearance');try{applyPalette(paletteValues());}catch{}}});
}
const keyMap={Escape:'Esc', ' ':'Space',ArrowUp:'Up',ArrowDown:'Down',ArrowLeft:'Left',ArrowRight:'Right',PageUp:'PgUp',PageDown:'PgDn'};
document.querySelectorAll('[data-hotkey]').forEach(el=>el.addEventListener('keydown',e=>{
  if(e.key==='Tab'&&!e.ctrlKey&&!e.altKey&&!e.shiftKey&&!e.metaKey)return;
  if(['Control','Shift','Alt','Meta'].includes(e.key))return;
  e.preventDefault();
  const k=keyMap[e.key]||e.key;
  if(!/^(?:[a-z0-9]|F(?:[1-9]|1[0-9]|2[0-4])|Esc|Tab|Space|Enter|Up|Down|Left|Right|Home|End|PgUp|PgDn|Insert|Delete|Backspace)$/i.test(k))return;
  const hotkey=(e.ctrlKey?'^':'')+(e.altKey?'!':'')+(e.shiftKey?'+':'')+(e.metaKey?'#':'')+k;
  bridge?.postMessage({action:'hotkey',name:el.dataset.hotkey,key:hotkey});el.blur();
}));
document.querySelectorAll('[data-clear-hotkey]').forEach(el=>el.addEventListener('click',()=>bridge?.postMessage({action:'hotkey',name:el.dataset.clearHotkey,key:''})));
function dialog(title,description,input=false){
  return new Promise(resolve=>{
    const el=$('confirm-dialog');text('dialog-title',title);text('dialog-description',description);
    $('dialog-input').hidden=!input;$('dialog-input').value='';el.returnValue='';
    el.showModal();if(input)$('dialog-input').focus();else $('dialog-confirm').focus();
    el.addEventListener('close',()=>resolve(el.returnValue==='confirm'?(input?val('dialog-input'):true):false),{once:true});
  });
}
async function handleAction(action){
 if(action==="webhook"||action==="webhook_test")return saveHook(action==="webhook_test");
 if(action.startsWith("config_")||["appearance","settings_folder","configs_folder","credits"].includes(action))return localAction(action);
 if(['start_stop','casting','tuning','totems','aquarium','recharge'].includes(action))return fishAction(action);
 if(action==='appraisal')return fishAction(action);
 if(['native_ui','stop_appraise','check_totems'].includes(action))bridge?.postMessage({action});
}
document.addEventListener('click',e=>{const el=e.target.closest('[data-action]');if(el&&!el.disabled)handleAction(el.dataset.action);});
let catalog=[];
function clientStatus(m){
  if(m.verified)return ['Connected','ok'];
  if(m.status==='Updating')return ['Updating','busy'];
  if(m.status==='Checking')return ['Checking Roblox','busy'];
  if(m.status==='Roblox not running')return ['Roblox closed','idle'];
  if(m.status==='Fisch not detected')return ['Waiting for Fisch','idle'];
  if(m.status==='Multiple clients')return ['Multiple clients','warning'];
  if(['No matching offsets','Incomplete offsets','64-bit build required'].includes(m.status))
    return [(m.detail||'').includes('Online check failed')?'Update unavailable':'Unsupported Roblox version','warning'];
  return ['Disconnected','warning'];
}
function showProbe(message){
  const [label,kind]=clientStatus(message);
  text('client-state',label);
  $('client-state').dataset.kind=kind;
  const checking=kind==='busy';
  $('online-offsets').disabled=checking||fishing||!bridge;
  text('probe-build',message.build||'—');
  text('probe-match',message.build?(message.matched?'Found':'Not found'):'—');
  text('probe-status',message.status||'Not checked');
  $('probe-status').classList.toggle('accent',!!message.verified);
  text('probe-time',message.checkedAt||'—');
  text('probe-detail',message.detail||'');
  const missing=Array.isArray(message.missing)?message.missing:[];
  $('probe-missing').hidden=!missing.length;
  text('probe-missing',missing.length?'Missing: '+missing.join(', '):'');
  text('rod-name',message.rod||(message.verified?'Rod not identified':label));
  text('fishing-probe',kind==='warning'?label+' - See Settings > Advanced.':label);
  $('fishing-status').title='OFF — '+(message.status||'Not checked');
  document.querySelectorAll('[data-offset-action="reattach_rod"],[data-offset-action="probe_connection"],[data-offset-action="offset_import"]').forEach(el=>el.disabled=checking||!bridge);
  if(message.matched&&catalog.some(e=>e.version===message.build)){
    $('offset-version').value=message.build;renderOffsetDetails();
  }
}

function showCatalog(message){
  catalog=Array.isArray(message.versions)?message.versions:[];
  const field=$('offset-version'), previous=field.value;
  field.replaceChildren(...catalog.map(entry=>{const option=document.createElement('option');option.value=entry.version;option.textContent=entry.version;return option;}));
  if(catalog.some(e=>e.version===previous))field.value=previous;
  field.disabled=!catalog.length;
  renderOffsetDetails();
  if(message.message)text('offset-message',message.message);
}
function renderOffsetDetails(){
  const entry=catalog.find(e=>e.version===$('offset-version').value);
  text('offset-categories',entry?.categories??'—');
  text('offset-count',entry?.entries??'—');
  text('offset-zeroes',entry?.zeroes??'—');
  text('offset-validation',entry?(entry.valid?'JSON format checked. Live compatibility not verified.':entry.error):'No saved JSON files. Import a file to get started.');
}
$('offset-version').addEventListener('change',renderOffsetDetails);
document.querySelectorAll('[data-offset-action]').forEach(el=>{el.disabled=!bridge;el.addEventListener('click',()=>bridge?.postMessage({action:el.dataset.offsetAction}));});
for(const page of ['fishing',...addons.map(a=>a.slug),'appearance','settings']){
  $(page+'-page').querySelectorAll('input,select,button[data-action],button[data-clear-hotkey],#add-mutation').forEach(el=>el.disabled=true);
}
if(bridge){bridge.addEventListener('message',e=>handleMessage(e.data));showPage('fishing');}



replaceOptions('recharge-relic',['Enchant Relic','Exalted Relic','Crested Relic','Dune Relic','Invincible Relic','Song of the Deep','Cosmic Relic','Empyrean Relic'],'Enchant Relic');
function normalizeLullaby(v){
 return v==='Prismatic/Serenity'?'Prismatic':v==='Strenghtening'?'Strengthening':v;
}
const fishDefaults={
 'auto-equip':true,'equip-key':'T',
 'recharge-enabled':false,'recharge-relic':'Enchant Relic','recharge-low':20,'recharge-high':80,
 update_rate:21,prediction_strength:7.5,neutral_duty_cycle:.5,close_threshold:.01,
 velocity_damping:38,proportional_gain:.42,derivative_gain:.55,edge_boundary:.1,
 'cast-mode':'perfect','cast-power-custom':96,'cast-timeout':15,'pre-cast':0,
 'post-cast':150,'fishing-delay':0,completion:99.7,shake:25,'cast-retry':true,'macro-mode':'active',lullaby:'Prismatic',
 'totems-enabled':false,...Object.fromEntries(totemNames.map((_,i)=>['totem-'+totemIds[i],false])),
 'totem-time':'Night','totem-timeout':10,'totem-protect':true,'aquarium-enabled':false,
 'aquarium-minutes':30,'aquarium-restock':false
};
let fishing=false,currentProfile='Current settings';
function monitorSelected(){return checked('appraisal-enabled')&&val('macro-mode')==='active';}
function startCaption(){
 return checked('altar-enabled')?'Start enchanting':monitorSelected()?'Start appraisal':'Start macro';
}
function updateMonitor(event){
 const changed=event?.target;
 if(changed?.checked && changed.id==='altar-enabled')$('appraisal-enabled').checked=false;
 if(changed?.checked && changed.id==='appraisal-enabled')$('altar-enabled').checked=false;
 text('altar-state',checked('altar-enabled')?'On':'Off');
 if(!checked('altar-enabled'))text('altar-status','');
 text('appraisal-state',checked('appraisal-enabled')?'On':'Off');
 if(!fishing)text('start-caption',startCaption());
}
$('appraisal-enabled').addEventListener('change',updateMonitor);
function updateModeHelp(){
 text('mode-help',val('macro-mode')==='passive'
   ?'You cast each time. Trident shakes and reels in the fish. Add-ons stay off.'
   :'Trident casts, shakes and reels automatically, then repeats.');
}
$('macro-mode').addEventListener('change',()=>{updateMonitor();updateModeHelp();});
updateModeHelp();
function renderTotems(){
 for(const [id,[,indices]] of Object.entries(totemGroups)){
   const selected=indices.find(i=>checked('totem-'+totemIds[i]));
   for(const i of indices){
     $('totem-'+totemIds[i]).checked=i===selected;
     $('slot-'+i).hidden=i!==selected;
   }
   $(id).value=selected??'off';
   $(id).disabled=fishing;
   text(id+'-value',$(id).selectedOptions[0].textContent);
 }
 $('sundial-choice').disabled=fishing;
 $('sundial-choice').value=checked('totem-0')?val('totem-time'):'Off';
 text('sundial-choice-value',val('sundial-choice'));
}
for(const [id,[,indices]] of Object.entries(totemGroups)){
 $(id).onchange=()=>{
   for(const i of indices)$('totem-'+totemIds[i]).checked=String(i)===val(id);
   dirty.add('totems');renderTotems();
 };
}
$('sundial-choice').onchange=()=>{
 const choice=val('sundial-choice');
 $('totem-0').checked=choice!=='Off';
 if(choice!=='Off')$('totem-time').value=choice;
 dirty.add('totems');renderTotems();
};
$('totem-time').addEventListener('change',renderTotems);
function updateAltar(){
 const relic=val('altar-relic');
 replaceOptions('altar-target',['Choose enchant',...altarTargets[relic].split('|')],'Choose enchant');
 $('altar-target').previousElementSibling.textContent=relic==='Cosmic Relic'?'Secondary enchant':'Primary enchant';
}
$('altar-relic').onchange=updateAltar;
updateAltar();
$('altar-enabled').addEventListener('change',updateMonitor);
function fishControls(running){
 updateModeHelp();
 for(const id of ["altar-enabled","altar-target","altar-relic"])$(id).disabled=running;

 fishing=running;

 for(const id of ['appraisal-enabled','appraisal-limit','mutation','custom-mutation','add-mutation','fish-size',...attributeNames.map(n=>'attr-'+n)])$(id).disabled=running;
 hookControls(running);
 for(const el of document.querySelectorAll('[data-hotkey],[data-clear-hotkey],[data-action="check_totems"],[data-action="native_ui"]'))el.disabled=running;
 document.querySelector('[data-action="stop_appraise"]').disabled=!running||!monitorSelected();
 for(const el of document.querySelectorAll('[data-action="recharge"],[data-action="totems"],[data-action="aquarium"],.config-actions button,#config-select'))el.disabled=running;
 for(const name of ["totems","aquarium","recharge"])text(name+"-state",$(name+"-enabled").checked?"On":"Off");
 for(const id of Object.keys(fishDefaults))$(id).disabled=running;
 renderTotems();
 for(const id of ['online-offsets'])$(id).disabled=running||!bridge;
 for(const el of document.querySelectorAll('[data-offset-action^="release_"],[data-offset-action="offset_source"],[data-offset-action="offset_clear"]'))el.disabled=running||!bridge;
 $('cast-power-custom').disabled=running||val('cast-mode')!=='custom';
 $('start-button').disabled=false;
 for(const el of document.querySelectorAll('[data-action="casting"],#save-tuning,[data-offset-action="reattach_rod"],[data-offset-action="probe_connection"],[data-offset-action="offset_import"]'))el.disabled=running;
 text('start-caption',running?'Stop macro':startCaption());
 $('start-button').classList.toggle('stop',running);
 $('start-button').querySelector('[data-icon]').innerHTML=icon(running?'stop':'play');
}
function fishAction(action){
 const altar=action==='start_stop' && checked('altar-enabled');
 if(!bridge)return;
 if(fishing){
   if(action==='start_stop')bridge.postMessage({action:'fish_stop'});
   return;
 }
 try{
   const values={};
   for(const id of Object.keys(fishDefaults)){
     const el=$(id);
     values[id]=el.type==='checkbox'?el.checked:el.type==='number'&&!el.disabled?numeric(id):el.value;
   }
   if(!altar && !monitorSelected() && values["macro-mode"]==="active" && values["recharge-enabled"] && values["recharge-low"]>=values["recharge-high"])throw Error("Recharge upper threshold must exceed the lower threshold.");
   if(!altar && !monitorSelected()&&values["totems-enabled"] && values["macro-mode"]==="active" && !totemNames.some((_,i)=>values["totem-"+totemIds[i]]))throw Error("Choose at least one totem.");
   localStorage.setItem('trident.mutation',val('mutation'));
   localStorage.setItem('trident.attributes',JSON.stringify([...attributeNames.filter(n=>checked('attr-'+n)),val('fish-size')].filter(Boolean)));
   localStorage.setItem('trident.standard.v1',JSON.stringify(values));
   if(!altar && action!=='start_stop'){notify('Fishing settings saved');return;}
   const options={...values,passive:Number(values['macro-mode']==='passive'),retry:Number(values['cast-retry']),
     power:values['cast-mode']==='custom'?values['cast-power-custom']:values['cast-mode']==='short'?28:96};
   for(const id of ['macro-mode','cast-mode','cast-retry','cast-power-custom'])delete options[id];
   options["recharge-relic"]=$("recharge-relic").selectedIndex;
   options['equip-key']=values['equip-key'].charCodeAt(0);
   options.lullaby=Number($("lullaby").selectedOptions[0].dataset.mode);
   options.night=Number(values['totem-time']==='Night');delete options['totem-time'];
   for(const id in options)options[id]=Number(options[id]);
   if(options.passive)for(const key of ["aquarium-enabled","aquarium-restock","totems-enabled","recharge-enabled"])options[key]=0;
   if(altar){
     if(options.passive)throw Error("Select Auto Fishing for Auto Enchant.");
     if(!$("altar-target").selectedIndex)throw Error("Choose a target enchant.");
     for(const k of ["aquarium-enabled","totems-enabled","recharge-enabled"])options[k]=0;
     bridge.postMessage({action:"altar_start",options,altarRelic:val("altar-relic"),altarTarget:val("altar-target"),profile:currentProfile});
     return;
   }
   const mutation=monitorSelected()?targetList().join('\n'):'';
   if(monitorSelected()&&!mutation)throw Error('Choose a mutation, attribute or size first.');
   if(checked('appraisal-enabled') && !monitorSelected())throw Error('Select Auto Fishing for Auto Appraise.');
   const appraisalLimit=mutation?Number(val('appraisal-limit')):0;
   if(mutation && (!val('appraisal-limit') || !Number.isSafeInteger(appraisalLimit) || appraisalLimit<0 || appraisalLimit>999999999999))throw Error('Enter a valid whole C$ limit.');
   bridge.postMessage({action:'fish_start',options,mutation,appraisalLimit,profile:currentProfile});
 }catch(e){notify(e.message,true);}
}
function renderFishing(m){
 if(checked('altar-enabled'))text('altar-status',m.phase);
 if(m.running!==fishing)fishControls(m.running);
 if(m.appraisal)text('appraise-status',m.phase+(m.rod?' · '+m.rod:''));
 else if(m.rod){
   if($('rod-name').textContent!==m.rod)text('rod-slot','');
   text('rod-name',m.rod);
 }
 text('phase-text',m.running?'ON':'OFF');
 for(const id of ['phase-dot','fishing-status'])$(id).classList.toggle('running',m.running);
 text('fishing-probe',m.phase);
 text('input-state',m.running?m.phase:'Idle');
 text('totem-count',m.totems);text('caught',m.caught);text('lost',m.lost);
 text('rate',Math.round(100*m.caught/Math.max(1,m.caught+m.lost))+'%');
 text('cast-power',m.power<0?'—':m.power.toFixed(1)+'%');
 text('progress-value',m.progress<0?'—':m.progress.toFixed(1)+'%');
 $('progress-fill').style.width=Math.max(0,m.progress)+'%';
 $('progress-fill').parentElement.setAttribute('aria-valuenow',Math.max(0,m.progress));
}
if(bridge){
 restoreTargets();
 let saved;
 try{saved=JSON.parse(localStorage.getItem('trident.standard.v1'));}catch{}
 for(const [id,value] of Object.entries(fishDefaults)){
   if(saved && ["recharge-enabled","totems-enabled","aquarium-enabled","aquarium-restock"].includes(id))saved[id]=false;
   const el=$(id);
   el[el.type==='checkbox'?'checked':'value']=id==='lullaby'?normalizeLullaby(saved?.[id]??value):(saved?.[id]??value);
 }
 fishControls(false);
}

for(const id of ['auto-equip','equip-key','lullaby'])$(id).addEventListener('change',()=>{
 let settings={};
 try{settings=JSON.parse(localStorage.getItem('trident.standard.v1'))||{};}catch{}
 settings['auto-equip']=checked('auto-equip');
 settings['equip-key']=val('equip-key');
 settings.lullaby=val('lullaby');
 localStorage.setItem('trident.standard.v1',JSON.stringify(settings));
});
const palettes={
 Default:{accent_color:'5AA9FF',bg_color:'0F1115',text_color:'F5F7FA',border_color:'2A2F3A'},
 Crimson:{accent_color:'FF4C4C',bg_color:'1A0A0A',text_color:'F5E6E6',border_color:'3A1F1F'},
 Emerald:{accent_color:'3DDFA0',bg_color:'0A1512',text_color:'E6F5EF',border_color:'1F3A2D'},
 Amber:{accent_color:'FFB347',bg_color:'15120A',text_color:'F5F0E6',border_color:'3A331F'},
 Lavender:{accent_color:'B388FF',bg_color:'120E18',text_color:'EDE6F5',border_color:'2D1F3A'},
 Arctic:{accent_color:'88CFFF',bg_color:'E8EDF2',text_color:'1A1E24',border_color:'C0C8D4'},
 Slate:{accent_color:'78909C',bg_color:'1E272E',text_color:'CFD8DC',border_color:'37474F'},
 Trident:{accent_color:'78D9D4',bg_color:'101315',text_color:'EDF3F3',border_color:'303A3D'},
 Midnight:{accent_color:'83ACFF',bg_color:'0D1424',text_color:'EDF3FF',border_color:'303F5C'},
 Custom:null
};
function setPalette(colors){
 for(const [key] of themeKeys){
   setValue('color-'+key,'#'+colors[key]);setValue('hex-'+key,colors[key]);
 }
 applyPalette(colors);
}
function fromLegacyProfile(data){
 if(!('cast_mode' in data || 'cast_timeout_ms' in data || 'config_version' in data))return data;
 const converted={};
 if(['active','passive'].includes(String(data.macro_mode).toLowerCase()))converted['macro-mode']=data.macro_mode.toLowerCase();
 if(data.lullaby_mode)converted.lullaby=normalizeLullaby(data.lullaby_mode);
 if(data.cast_timeout_sec!=null)converted['cast-timeout']=Number(data.cast_timeout_sec);
 if(data.sundial_wait_sec!=null)converted['totem-timeout']=Number(data.sundial_wait_sec);
 for(const [key] of tuning)if(key in data)converted[key]=data[key];
 for(const [id,key] of Object.entries({'cast-mode':'cast_mode','cast-power-custom':'cast_power_custom','pre-cast':'pre_cast_delay_ms','post-cast':'post_cast_delay_ms','fishing-delay':'fishing_action_delay_ms',completion:'completion_threshold',shake:'shake_interval_ms','recharge-relic':'sovereign_recharge_relic','recharge-low':'sovereign_recharge_min_percent','recharge-high':'sovereign_recharge_max_percent'}))
   if(key in data)converted[id]=data[key];
 if('cast_timeout_ms' in data)converted['cast-timeout']=Number(data.cast_timeout_ms)/1000;
 if('cast_on_timeout' in data)converted['cast-retry']=Number(data.cast_on_timeout)===1;
 if('public_server_enabled' in data)converted['totem-protect']=Number(data.public_server_enabled)===1;
 totemNames.forEach((n,i)=>converted['totem-'+totemIds[i]]=data.auto_totem_name===n);
 return converted;
}
function loadProfile(data){
 data=fromLegacyProfile(data);
 if(fishing)return;
 const valid={};
 for(const [id,def] of Object.entries(fishDefaults)){
   if(data.tidePartial && !(id in data))continue;
   const el=$(id),value=id==='lullaby'?normalizeLullaby(data[id]??def):(data[id]??def);
   if(el.type==='checkbox' && typeof value!=='boolean')throw Error('Invalid '+id);
   if(el.type==='number' && (typeof value==='boolean'||String(value).trim()===''||!Number.isFinite(Number(value))||Number(value)<Number(el.min)||Number(value)>Number(el.max)))throw Error('Invalid '+id);
   if(el.tagName==='SELECT' && !Array.from(el.options).some(o=>o.value===value))throw Error('Invalid '+id);
   valid[id]=value;
 }
 for(const [id,v] of Object.entries(valid))$(id)[$(id).type==='checkbox'?'checked':'value']=v;
 for(const id of ['aquarium-restock','aquarium-enabled','totems-enabled','recharge-enabled'])$(id).checked=false;
 fishControls(false);
 notify(data.tidePartial?'Tide timers and totem choices imported. Add-ons remain off.':'Profile loaded. Enable add-ons manually.');
}
async function localAction(action){
 try{
   if(action==='appearance'){
     const colors=paletteValues();
     saveWallpaper();
     localStorage.setItem('trident.colors',JSON.stringify(colors));setPalette(colors);notify('Appearance saved');return;
   }
   const name=val('config-select');
   if(action==='config_delete' && !await dialog('Delete configuration','Delete '+name+'?'))return;
   let target=name;
   if(action==='config_new'){
     target=await dialog('New configuration','Choose a profile name.',true);
     if(!target)return;
   }
   const values={};
   if(['config_save','config_new','config_export'].includes(action)){
     for(const id of Object.keys(fishDefaults)){
       const el=$(id);values[id]=el.type==='checkbox'?el.checked:el.type==='number'?numeric(id):el.value;
     }
   }
   bridge.postMessage({action,name:target,values});
 }catch(e){notify(e.message,true);}
}
if(bridge){
 for(const slug of ['totems','aquarium','recharge']){
   $(slug+'-enabled').addEventListener('change',()=>text(slug+'-state',checked(slug+'-enabled')?'On':'Off'));
 }
 for(const el of document.querySelectorAll('#appearance-fields input,#theme-select,[data-action="appearance"],[data-action="settings_folder"],[data-action="configs_folder"],[data-action="credits"],#always-top'))el.disabled=false;
 replaceOptions('theme-select',Object.keys(palettes),'Trident');
 $('theme-select').addEventListener('change',()=>{const p=palettes[val('theme-select')];if(p)setPalette(p);});
 const colors=JSON.parse(localStorage.getItem('trident.colors')||'null');
 setPalette(colors||palettes.Trident);
 if(colors)setValue('theme-select','Custom');
 $('always-top').checked=localStorage.getItem('trident.top')==='true';
 function updateTop(){bridge.postMessage({action:'pin',enabled:$('always-top').checked});}
 $('always-top').addEventListener('change',()=>{localStorage.setItem('trident.top',$('always-top').checked);updateTop();});
 updateTop();
 bridge.addEventListener('message',e=>{
    const m=e.data;
    if(m.type!=='profiles')return;
    if(m.error){notify(m.error,true);return;}
    if(m.saved){currentProfile=m.name;notify('Profile saved');}
    replaceOptions('config-select',m.names.length?m.names:['No configs'],m.names.includes(m.name)?m.name:m.names[0]);
    if(m.data)try{loadProfile(m.data);currentProfile=m.imported?'Imported':m.name;}catch(err){notify(err.message,true);}
 });
 bridge.postMessage({action:'config_list'});
}


function hookControls(running){
 for(const el of document.querySelectorAll('#addon-webhook input,#addon-webhook [data-action]'))
   el.disabled=running;
}
function saveHook(test){
 try{
   const enabled=$('webhook-enabled').checked;
   if(test&&!enabled)throw Error('Enable the webhook first.');
   const options={action:'hook',test,enabled,url:val('webhook-url'),interval:numeric('webhook-interval')};
   for(const [id] of summaryFlags)options[id]=checked(id);
   bridge.postMessage(options);
 }catch(e){notify(e.message,true);}
}
if(bridge){
 setValue('webhook-interval',30);

 for(const id of ['webhook_summary_fish','webhook_summary_success_rate','webhook_summary_session_time'])setCheck(id,1);
 $('webhook-enabled').addEventListener('change',()=>{
    text('webhook-state',checked('webhook-enabled')?'Save to enable':'Off');
    if(!checked('webhook-enabled'))bridge.postMessage({action:'hook',test:false,enabled:false});
 });
 bridge.addEventListener('message',e=>{
   if(e.data.type==='hook_notice'){
     const ok=['Test delivered','Webhook settings applied for this session.'].includes(e.data.text);
     text('webhook-state',ok?(checked('webhook-enabled')?'On':'Off'):'Error');
     notify(e.data.text,!ok);
   }
 });

}



if(bridge){
 $('online-offsets').addEventListener('change',()=>bridge.postMessage({action:'online_offsets',enabled:checked('online-offsets')}));
}

// Keep the resized image in the local WebView profile, outside exported configs.
const saveWallpaper = (() => {
 const key='trident.wallpaper';
 const fields=$('appearance-fields');
 fields.insertAdjacentHTML('beforeend',`
   <div class="setting-row wallpaper-controls">
     <span>Background image</span>
     <input type="file" hidden id="wall-file" accept="image/jpeg,image/png,image/webp">
     <button type="button" class="inline-link" id="wall-remove">Remove</button>
     <button type="button" class="small-button" id="wall-pick">Choose image</button>
   </div>
   <label class="setting-row wallpaper-controls" for="wall-opacity">
     <span>Panel transparency</span>
     <input id="wall-opacity" type="range" min="0" max="100" value="45">
     <output id="wall-percent" for="wall-opacity"></output>
   </label>
   <label class="setting-row wallpaper-controls" for="window-transparency">
     <span>Window transparency</span>
     <input id="window-transparency" type="range" min="0" max="65" value="0">
     <output id="window-percent" for="window-transparency"></output>
   </label>`);
 const file=$('wall-file'), pick=$('wall-pick'), remove=$('wall-remove'), slider=$('wall-opacity');
 const windowSlider=$('window-transparency');
 windowSlider.value=localStorage.getItem('trident.windowTransparency') || '0';
 function previewWindow(){
   $('window-percent').textContent=windowSlider.value+'%';
   bridge?.postMessage({action:'window_transparency',percent:windowSlider.valueAsNumber});
 }
 windowSlider.oninput=previewWindow;
 previewWindow();
 let image='', loading=false;
 try {
   const saved=JSON.parse(localStorage.getItem(key));
   if(saved && /^data:image\/(webp|png);base64,[a-zA-Z0-9+/=]+$/.test(saved.image)){
     image=saved.image;
     slider.value=saved.panelTransparency ?? 45;
   }
 } catch { /* Keep the normal theme if the stored preference is corrupt. */ }
 function preview(){
   document.body.classList.toggle('has-wallpaper',!!image);
   document.body.style.setProperty('--panel-fill',(100-slider.valueAsNumber)+'%');
   $('wall-percent').textContent=slider.value+'%';
   remove.disabled=slider.disabled=!image || loading;
   pick.disabled=loading;
   pick.textContent=loading?'Loading…':image?'Change image':'Choose image';
 }
 function display(){
   if(image)document.body.style.setProperty('--wall-image','url("'+image+'")');
   else document.body.style.removeProperty('--wall-image');
   preview();
 }
 pick.onclick=()=>file.click();
 remove.onclick=()=>{image='';slider.value=45;display();};
 slider.oninput=preview;
 file.onchange=async()=>{
   const source=file.files[0];
   file.value='';
   if(!source)return;
   if(!['image/jpeg','image/png','image/webp'].includes(source.type)||source.size>25*1024*1024)
     return notify('Choose a JPG, PNG or WebP up to 25 MB.',true);
   loading=true;preview();
   let bitmap;
   try {
     bitmap=await createImageBitmap(source);
     const canvas=document.createElement('canvas');
     const scale=Math.min(1,1920/Math.max(bitmap.width,bitmap.height));
     canvas.width=Math.max(1,Math.round(bitmap.width*scale));
     canvas.height=Math.max(1,Math.round(bitmap.height*scale));
     const ctx=canvas.getContext('2d');
     ctx.imageSmoothingQuality='high';
     ctx.drawImage(bitmap,0,0,canvas.width,canvas.height);
     const data=canvas.toDataURL('image/webp',.88);
     if(data.length>4000000 || data==='data:,')throw new Error();
     image=data;
     
     display();
   } catch {notify('Could not load that image. Try a smaller JPG or PNG.',true);}
   finally {bitmap?.close();loading=false;preview();}
 };
 display();
 return ()=>{
   if(loading)throw new Error('Wait for the background to finish loading.');
   if(image)localStorage.setItem(key,JSON.stringify({image,panelTransparency:slider.valueAsNumber}));
   else localStorage.removeItem(key);
   localStorage.setItem('trident.windowTransparency',windowSlider.value);
 };
})();

// Transparent edge targets let the wallpaper extend under the resize handles.
if(bridge){
 for(const [edge,cursor] of [[1,'w'],[2,'e'],[4,'n'],[8,'s'],[5,'nw'],[6,'ne'],[9,'sw'],[10,'se']]){
   const grip=document.createElement('div');
   grip.className='resize-grip';
   const corner=cursor.length===2;
   Object.assign(grip.style,{
     left:edge&1?'0':edge&2?'auto':'0',right:edge&2?'0':edge&1?'auto':'0',
     top:edge&4?'0':edge&8?'auto':'0',bottom:edge&8?'0':edge&4?'auto':'0',
     width:corner?'14px':edge&3?'4px':'auto',height:corner?'14px':edge&12?'5px':'auto',
     cursor:cursor+'-resize'
   });
   grip.addEventListener('mousedown',e=>{
     if(e.button===0){e.preventDefault();bridge.postMessage({action:'resize_edge',edge});}
   });
   document.body.append(grip);
 }
}

// Make room below low fields before WebView opens the picker.
function reservePickerSpace(event){
 const field=event.target.closest('select');
 const workspace=$('workspace');
 if(!field || field.disabled || !workspace.contains(field) || field.matches(':open'))return;
 const needed=Math.min(320,field.options.length*34+12,workspace.clientHeight*.55)+14;
 const gap=workspace.getBoundingClientRect().bottom-field.getBoundingClientRect().bottom;
 if(gap>=needed)return;
 const shift=Math.ceil(needed-gap);
 const extra=shift-(workspace.scrollHeight-workspace.clientHeight-workspace.scrollTop);
 if(extra>0){
   const current=parseFloat(workspace.style.getPropertyValue('--picker-space'))||0;
   workspace.style.setProperty('--picker-space',(current+extra+1)+'px');
 }
 workspace.scrollTop+=shift;
}
if(CSS.supports('selector(select::picker(select))')){
 document.addEventListener('pointerdown',reservePickerSpace,true);
 document.addEventListener('keydown',e=>{
   if(['Enter',' ','ArrowDown','ArrowUp','F4'].includes(e.key))reservePickerSpace(e);
 },true);
 document.addEventListener('focusout',e=>{
   if(e.target.matches('select'))$('workspace').style.removeProperty('--picker-space');
 },true);
}

document.addEventListener('keydown',event=>{
 if(event.ctrlKey && !event.altKey && !event.shiftKey && event.key.toLowerCase()==='a' &&
    !event.target.closest('input,textarea,[contenteditable="true"]'))event.preventDefault();
});

// Only the native host can grant access. Saved keys are verified by the host.
if(bridge){
 const keyInput=$('license-key'),verify=$('license-verify'),status=$('license-status');
 let opened=false;
 const retry=$('license-retry');
 const getKey=$('license-get');
 function restoreKey(){
   retry.hidden=true;
   getKey.disabled=verify.disabled=keyInput.disabled=true;
   status.textContent='Checking saved key...';
   bridge.postMessage({action:'license_state'});
 }
 retry.addEventListener('click',restoreKey);
 getKey.addEventListener('click',()=>{
   if(!opened&&!verify.disabled)bridge.postMessage({action:'license_open_link'});
 });
 $('license-form').addEventListener('submit',e=>{
   e.preventDefault();
   if(opened||verify.disabled)return;
   status.classList.remove('copied');
   const key=keyInput.value.trim();
   if(!key){status.textContent='Enter your license key.';return;}
   getKey.disabled=verify.disabled=keyInput.disabled=true;
   retry.hidden=true;
   keyInput.value='';
   status.textContent='Verifying your key…';
   bridge.postMessage({action:'license_check',key});
 });
 bridge.addEventListener('message',e=>{
   const m=e.data;
   if(m.type==='license_link'&&!opened&&!verify.disabled){
     status.classList.toggle('copied',m.launched===true);
     status.textContent=m.launched?'Key page opened in your browser.':'Visit https://trident-macro.pages.dev/#key to get a key.';
     return;
   }
   if(m.type!=='license_result'||opened)return;
   status.classList.remove('copied');
   if(m.ok!==true){
     getKey.disabled=verify.disabled=keyInput.disabled=false;
     retry.hidden=!m.retry;
     status.textContent=m.error||'';
     keyInput.focus();return;
   }
   opened=true;
   $('license-info').textContent=(m.plan==='Lifetime'?'Lifetime':m.plan+' · Expires '+new Date(m.expires*1000).toLocaleString())+(m.error?' - '+m.error:'');
   $('license-gate').remove();
   document.querySelector('.shell').inert=false;
   document.body.classList.remove('locked');
   bridge.postMessage({action:'ready'});
   bridge.postMessage({action:'pin',enabled:$('always-top').checked});
   bridge.postMessage({action:'config_list'});
 });
 restoreKey();
}