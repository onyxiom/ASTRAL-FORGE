import * as THREE from 'three';
import './style.css';

type PartKind = 'hull'|'engine'|'reactor'|'wing'|'turret'|'cockpit';
type Part = { id:string; kind:PartKind; name:string; x:number; y:number; z:number; mass:number; thrust:number; color:number; size:[number,number,number] };
const catalog:Record<PartKind,Omit<Part,'id'|'x'|'y'|'z'>> = {
  hull:{kind:'hull',name:'Bloc de coque',mass:12,thrust:0,color:0x64788c,size:[2,1,2]},
  engine:{kind:'engine',name:'Propulseur',mass:18,thrust:120000,color:0xe07843,size:[1,1,2]},
  reactor:{kind:'reactor',name:'Réacteur compact',mass:32,thrust:0,color:0x39b8a4,size:[1.5,1.5,1.5]},
  wing:{kind:'wing',name:'Aile',mass:8,thrust:0,color:0x52677d,size:[3,.25,1.2]},
  turret:{kind:'turret',name:'Tourelle',mass:14,thrust:0,color:0xb58a52,size:[1,1,1]},
  cockpit:{kind:'cockpit',name:'Cockpit',mass:10,thrust:0,color:0x6ba6c8,size:[1.6,1.2,1.6]}
};
let parts:Part[] = [
 {id:'core',...catalog.hull,x:0,y:0,z:0},
 {id:'cockpit',...catalog.cockpit,x:0,y:1,z:0},
 {id:'eng-l',...catalog.engine,x:-1,y:0,z:2},
 {id:'eng-r',...catalog.engine,x:1,y:0,z:2},
 {id:'reactor',...catalog.reactor,x:0,y:-1,z:0},
 {id:'wing-l',...catalog.wing,x:-2,y:0,z:-.2},
 {id:'wing-r',...catalog.wing,x:2,y:0,z:-.2}
];
let selected:string|null=null, active:PartKind='hull', counter=0, snap=true;\nconst undoStack:Part[][]=[], redoStack:Part[][]=[];\nfunction checkpoint(){undoStack.push(parts.map(p=>({...p})));if(undoStack.length>80)undoStack.shift();redoStack.length=0;}\nfunction undo(){if(!undoStack.length)return;redoStack.push(parts.map(p=>({...p})));parts=undoStack.pop()!;selected=null;rebuild();renderSelection();}\nfunction redo(){if(!redoStack.length)return;undoStack.push(parts.map(p=>({...p})));parts=redoStack.pop()!;selected=null;rebuild();renderSelection();}
const app=document.querySelector<HTMLDivElement>('#app')!;
app.innerHTML=`
<header class="topbar"><div class="brand"><div class="brand-mark">A</div><div><b>ASTRAL <span>FORGE</span></b><small>SHIP CONSTRUCTION SYSTEMS</small></div></div><div class="project"><span class="live-dot"></span> CHANTIER 01 <i>/</i> PROTOTYPE <span class="save-state">LOCAL SESSION</span></div><div class="top-actions"><button id="undo" title="Annuler">↶</button><button id="redo" title="Rétablir">↷</button><button id="save" class="outline">EXPORTER JSON</button><button id="load" class="primary">IMPORTER</button><input id="file" type="file" accept="application/json" hidden></div></header>
<main class="workspace"><aside class="left-panel"><div class="panel-head"><span>01 / COMPOSANTS</span><span class="muted">CATALOGUE</span></div><div class="section-label">STRUCTURE & SYSTÈMES</div><div id="catalog" class="catalog"></div><div class="hint"><b>ASSEMBLAGE</b><p>Sélectionne un module puis clique sur la grille pour le placer. Les positions sont exprimées en mètres.</p></div><div class="panel-foot">ASTRAL ENGINEERING DIVISION <span>v0.1.0</span></div></aside>
<section class="viewport"><div class="viewport-top"><div><span class="eyebrow">ENVIRONNEMENT DE CONCEPTION</span><h1>SHIPYARD <span>— 3D</span></h1></div><div class="view-controls"><button id="grid" class="toggle active">▦ GRILLE</button><button id="snap" class="toggle active">⌗ SNAP</button><button id="reset" class="toggle">CENTRER</button></div></div><div id="canvas-wrap"></div><div class="axis-legend"><span><i class="axis-x"></i> X / LATÉRAL</span><span><i class="axis-y"></i> Y / VERTICAL</span><span><i class="axis-z"></i> Z / LONGITUDINAL</span></div><div class="viewport-bottom"><span>CAMÉRA ORBITALE <b>•</b> PERSPECTIVE</span><span id="coords">X 0.0&nbsp;&nbsp; Y 0.0&nbsp;&nbsp; Z 0.0</span><span>ÉCHELLE 1:1 <b>•</b> 1 UNITÉ = 1 M</span></div></section>
<aside class="right-panel"><div class="panel-head"><span>02 / INGÉNIERIE</span><span class="muted">LIVE DATA</span></div><div class="ship-title"><span class="eyebrow">VÉHICULE ACTIF</span><h2>VESSEL <span>— 001</span></h2><div class="status"><span class="live-dot"></span> CONFIGURATION MODIFIABLE</div></div><div class="metrics"><div class="metric"><label>MASSE ESTIMÉE</label><strong id="mass">0 <small>t</small></strong><span>STRUCTURE + MODULES</span></div><div class="metric"><label>POUSSÉE TOTALE</label><strong id="thrust">0 <small>kN</small></strong><span>PROPULSEURS INSTALLÉS</span></div><div class="metric"><label>ACCÉLÉRATION</label><strong id="accel">0.00 <small>m/s²</small></strong><span>À POUSSÉE MAXIMALE</span></div><div class="metric"><label>RAPPORT POUSSÉE / POIDS</label><strong id="twr">0.00 <small>: 1</small></strong><span>GRAVITÉ TERRESTRE</span></div></div><div class="section-label">MODULE SÉLECTIONNÉ</div><div id="selection" class="selection"><span class="muted">AUCUN MODULE SÉLECTIONNÉ</span></div><div class="section-label">MANIFESTE DU VAISSEAU</div><div id="manifest" class="manifest"></div><div class="panel-foot">MODÈLE PHYSIQUE SIMPLIFIÉ <span>SI UN</span></div></aside></main>
<footer><span>ASTRAL FORGE <b>///</b> CONSTRUIRE SANS LIMITES</span><span>WEBGL RENDERER <b>•</b> THREE.JS</span><span id="parts-count">07 MODULES</span></footer>`;
const wrap=document.querySelector<HTMLDivElement>('#canvas-wrap')!;
const scene=new THREE.Scene(); scene.background=new THREE.Color(0x0b1119); scene.fog=new THREE.Fog(0x0b1119,35,100);
const camera=new THREE.PerspectiveCamera(48,1,.1,500); camera.position.set(12,10,16);
const renderer=new THREE.WebGLRenderer({antialias:true}); renderer.setPixelRatio(Math.min(devicePixelRatio,2)); renderer.shadowMap.enabled=true; renderer.shadowMap.type=THREE.PCFSoftShadowMap; renderer.toneMapping=THREE.ACESFilmicToneMapping; renderer.toneMappingExposure=1.15; wrap.appendChild(renderer.domElement);
scene.add(new THREE.HemisphereLight(0x9dbbd8,0x1b2531,2));
const key=new THREE.DirectionalLight(0xd8e8ff,3.2); key.position.set(8,14,9); key.castShadow=true; scene.add(key);
const rim=new THREE.DirectionalLight(0x3c8fbf,2); rim.position.set(-8,3,-10); scene.add(rim);
const grid=new THREE.GridHelper(80,80,0x35516a,0x1b2c3c); (grid.material as THREE.Material).transparent=true; (grid.material as THREE.Material).opacity=.55; scene.add(grid);
const floor=new THREE.Mesh(new THREE.PlaneGeometry(200,200),new THREE.MeshStandardMaterial({color:0x0a1018,metalness:.3,roughness:.85})); floor.rotation.x=-Math.PI/2; floor.position.y=-.56; floor.receiveShadow=true; scene.add(floor);
const shipGroup=new THREE.Group(); scene.add(shipGroup);
const raycaster=new THREE.Raycaster(), pointer=new THREE.Vector2(); let dragging=false,lastX=0,lastY=0,theta=Math.PI/4,phi=1.0,radius=23,target=new THREE.Vector3(0,0,0);
const meshes=new Map<string,THREE.Mesh>();
function material(color:number){return new THREE.MeshStandardMaterial({color,metalness:.72,roughness:.32});}
function rebuild(){shipGroup.clear();meshes.clear();for(const p of parts){const geo=new THREE.BoxGeometry(...p.size);const m=new THREE.Mesh(geo,material(p.color));m.position.set(p.x,p.y,p.z);m.castShadow=true;m.receiveShadow=true;m.userData.partId=p.id;shipGroup.add(m);meshes.set(p.id,m);
 const edges=new THREE.LineSegments(new THREE.EdgesGeometry(geo),new THREE.LineBasicMaterial({color:0x9db7c8,transparent:true,opacity:.32}));m.add(edges);
 if(p.kind==='engine'){const nozzle=new THREE.Mesh(new THREE.CylinderGeometry(.2,.42,.55,16),material(0x293d4e));nozzle.rotation.x=Math.PI/2;nozzle.position.z=.95;m.add(nozzle);const glow=new THREE.Mesh(new THREE.CircleGeometry(.23,20),new THREE.MeshBasicMaterial({color:0xff9a52}));glow.position.z=1.24;m.add(glow);}
 }updateSelection();updateStats();}
function updateSelection(){for(const [id,m] of meshes){const old=m.getObjectByName('selection');if(old)m.remove(old);if(id===selected){const outline=new THREE.LineSegments(new THREE.EdgesGeometry(new THREE.BoxGeometry(...parts.find(p=>p.id===id)!.size)),new THREE.LineBasicMaterial({color:0x64d9ff,linewidth:2}));outline.name='selection';m.add(outline);}}}
function updateStats(){const mass=parts.reduce((s,p)=>s+p.mass,0),thrust=parts.reduce((s,p)=>s+p.thrust,0),acc=mass?thrust/(mass*1000):0;const set=(id:string,v:string)=>{const e=document.getElementById(id);if(e)e.innerHTML=v;};set('mass',`${mass.toFixed(1)} <small>t</small>`);set('thrust',`${(thrust/1000).toFixed(0)} <small>kN</small>`);set('accel',`${acc.toFixed(2)} <small>m/s²</small>`);set('twr',`${(thrust/(mass*1000*9.81)).toFixed(2)} <small>: 1</small>`);set('parts-count',`${parts.length.toString().padStart(2,'0')} MODULES`);renderManifest();}
function renderManifest(){const el=document.getElementById('manifest')!;const counts=new Map<string,number>();parts.forEach(p=>counts.set(p.kind,(counts.get(p.kind)||0)+1));el.innerHTML=[...counts].map(([k,n])=>`<div class="manifest-row"><span><i style="background:#${catalog[k as PartKind].color.toString(16).padStart(6,'0')}"></i>${catalog[k as PartKind].name}</span><b>${n.toString().padStart(2,'0')}</b></div>`).join('')||'<span class="muted">AUCUN MODULE</span>';}
function renderSelection(){const el=document.getElementById('selection')!;const p=parts.find(x=>x.id===selected);if(!p){el.innerHTML='<span class="muted">AUCUN MODULE SÉLECTIONNÉ</span>';return;}el.innerHTML=`<div class="selected-name">${p.name}</div><div class="selected-grid"><label>POSITION X <input data-axis="x" type="number" step="1" value="${p.x}"></label><label>POSITION Y <input data-axis="y" type="number" step="1" value="${p.y}"></label><label>POSITION Z <input data-axis="z" type="number" step="1" value="${p.z}"></label></div><button id="delete-part" class="danger">SUPPRIMER LE MODULE</button>`;el.querySelectorAll('input').forEach(input=>input.addEventListener('change',()=>{const axis=input.getAttribute('data-axis') as 'x'|'y'|'z';checkpoint();p[axis]=Number((input as HTMLInputElement).value)||0;rebuild();renderSelection();}));document.getElementById('delete-part')?.addEventListener('click',removeSelected);}
function renderCatalog(){document.getElementById('catalog')!.innerHTML=(Object.keys(catalog) as PartKind[]).map(k=>{const p=catalog[k];return `<button class="part-card ${active===k?'chosen':''}" data-kind="${k}"><span class="part-icon" style="--part:#${p.color.toString(16).padStart(6,'0')}">${({hull:'▦',engine:'◉',reactor:'◇',wing:'◢',turret:'⌖',cockpit:'⬡'} as Record<PartKind,string>)[k]}</span><span><b>${p.name}</b><small>${p.mass} t · ${p.thrust? (p.thrust/1000)+' kN':'Structure'}</small></span><i>＋</i></button>`}).join('');document.querySelectorAll<HTMLButtonElement>('[data-kind]').forEach(b=>b.onclick=()=>{active=b.dataset.kind as PartKind;renderCatalog();});}
function removeSelected(){if(!selected)return;checkpoint();parts=parts.filter(p=>p.id!==selected);selected=null;rebuild();renderSelection();}
function addPart(x:number,y:number,z:number){checkpoint();const p={...catalog[active],id:`part-${++counter}`,x,y,z};parts.push(p);selected=p.id;rebuild();renderSelection();}
function resize(){const w=wrap.clientWidth,h=wrap.clientHeight;camera.aspect=w/h;camera.updateProjectionMatrix();renderer.setSize(w,h);}
function cameraUpdate(){camera.position.set(target.x+radius*Math.sin(phi)*Math.sin(theta),target.y+radius*Math.cos(phi),target.z+radius*Math.sin(phi)*Math.cos(theta));camera.lookAt(target);}
function animate(){requestAnimationFrame(animate);renderer.render(scene,camera);}resize();cameraUpdate();animate();window.addEventListener('resize',resize);
renderer.domElement.addEventListener('contextmenu',e=>e.preventDefault());
renderer.domElement.addEventListener('pointerdown',e=>{if(e.button===2){dragging=true;lastX=e.clientX;lastY=e.clientY;renderer.domElement.setPointerCapture(e.pointerId);return;}const rect=renderer.domElement.getBoundingClientRect();pointer.set(((e.clientX-rect.left)/rect.width)*2-1,-((e.clientY-rect.top)/rect.height)*2+1);raycaster.setFromCamera(pointer,camera);const hits=raycaster.intersectObjects(shipGroup.children,true);const hit=hits.find(h=>h.object instanceof THREE.Mesh && h.object.userData.partId);if(hit){selected=hit.object.userData.partId;updateSelection();renderSelection();return;}const groundHits=raycaster.intersectObject(floor);if(groundHits.length){const pt=groundHits[0].point;const round=(v:number)=>snap?Math.round(v):v;addPart(round(pt.x),0,round(pt.z));}});
renderer.domElement.addEventListener('pointermove',e=>{if(!dragging)return;theta-=(e.clientX-lastX)*.006;phi=Math.max(.15,Math.min(Math.PI-.15,phi+(e.clientY-lastY)*.006));lastX=e.clientX;lastY=e.clientY;cameraUpdate();});
renderer.domElement.addEventListener('pointerup',()=>dragging=false);
renderer.domElement.addEventListener('wheel',e=>{radius=Math.max(5,Math.min(70,radius+e.deltaY*.025));cameraUpdate();},{passive:true});
document.getElementById('snap')!.onclick=()=>{snap=!snap;document.getElementById('snap')!.classList.toggle('active',snap);};
document.getElementById('grid')!.onclick=()=>{grid.visible=!grid.visible;document.getElementById('grid')!.classList.toggle('active',grid.visible);};
document.getElementById('reset')!.onclick=()=>{target.set(0,0,0);theta=Math.PI/4;phi=1;radius=23;cameraUpdate();};
document.getElementById('save')!.onclick=()=>{const blob=new Blob([JSON.stringify({name:'VESSEL-001',unit:'metre',parts},null,2)],{type:'application/json'});const a=document.createElement('a');a.href=URL.createObjectURL(blob);a.download='astral-forge-vessel.json';a.click();URL.revokeObjectURL(a.href);};
document.getElementById('load')!.onclick=()=>document.getElementById('file')!.click();
document.getElementById('file')!.addEventListener('change',async e=>{const f=(e.target as HTMLInputElement).files?.[0];if(!f)return;try{const data=JSON.parse(await f.text());if(!Array.isArray(data.parts))throw new Error('Invalid file');checkpoint();parts=data.parts;selected=null;rebuild();renderSelection();}catch{alert('Fichier de vaisseau invalide.');}});
document.getElementById('undo')!.onclick=()=>alert('Historique détaillé : prochaine étape du prototype.');
document.getElementById('redo')!.onclick=()=>alert('Historique détaillé : prochaine étape du prototype.');
window.addEventListener('keydown',e=>{if(e.key==='Delete')removeSelected();if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='s'){e.preventDefault();document.getElementById('save')!.click();}});
renderCatalog();rebuild();renderSelection();
