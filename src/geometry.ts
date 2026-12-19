import * as THREE from 'three';

export type ShapeKind='customHull'|'hull'|'block'|'wedge'|'nose'|'wing'|'cylinder'|'room'|'corridor'|'engine'|'reactor'|'cockpit'|'turret'|'sphere'|'cone'|'torus'|'pipe'|'dome'|'solarPanel'|'radiator'|'landingGear'|'cargoBay'|'antenna'|'freeform';

/** Parametric metre-scale part geometry. Every generated geometry is centred on its local origin. */
export function createPartGeometry(shape:ShapeKind,size:[number,number,number],profile?:number[],profilePositions?:number[],profileHeight?:number[],outline?:[number,number][],cutouts?:[number,number][][]):THREE.BufferGeometry{
 const [w,h,d]=size;
 if(shape==='customHull'){
  const ratios=profile&&profile.length>=2?profile:[.2,.45,.75,.95,1,.95,.75,.45,.2];
  const positions=profilePositions&&profilePositions.length===ratios.length?profilePositions:ratios.map((_,i)=>i/(ratios.length-1));
  const ordered=ratios.map((ratio,i)=>({ratio,index:i,position:THREE.MathUtils.clamp(Number.isFinite(positions[i])?positions[i]:i/(ratios.length-1),0,1)})).sort((a,b)=>a.position-b.position);
  const stations=ordered.map(item=>-d/2+d*item.position);
  const section=[[-.42,-.5],[.42,-.5],[.5,-.32],[.5,.32],[.42,.5],[-.42,.5],[-.5,.32],[-.5,-.32]];
  const rings=stations.map((z,i)=>section.map(([x,y])=>new THREE.Vector3(x*w*THREE.MathUtils.clamp(ordered[i].ratio,.1,1.5),y*h*THREE.MathUtils.clamp(profileHeight?.[ordered[i].index]??1,.1,1.5),z)));
  const vertices:number[]=[];
  const tri=(a:THREE.Vector3,b:THREE.Vector3,c:THREE.Vector3)=>vertices.push(...a.toArray(),...b.toArray(),...c.toArray());
  for(let r=0;r<rings.length-1;r++)for(let j=0;j<section.length;j++){const k=(j+1)%section.length;const a=rings[r][j],b=rings[r][k],c=rings[r+1][k],e=rings[r+1][j];tri(a,b,c);tri(a,c,e);}
  const front=new THREE.Vector3(0,0,stations[0]),back=new THREE.Vector3(0,0,stations[stations.length-1]);
  for(let j=0;j<section.length;j++){const k=(j+1)%section.length;tri(front,rings[0][j],rings[0][k]);tri(back,rings[rings.length-1][k],rings[rings.length-1][j]);}
  const custom=new THREE.BufferGeometry();custom.setAttribute('position',new THREE.Float32BufferAttribute(vertices,3));custom.computeVertexNormals();return custom;
 }

 if(shape==='freeform'){
  const points=outline&&outline.length>=3?outline:[[-.5,-.35],[.2,-.5],[.5,-.1],[.25,.5],[-.35,.35],[-.5,0]];
  const path=new THREE.Shape();
  points.forEach(([x,y],i)=>{const px=THREE.MathUtils.clamp(x,-.5,.5)*w,py=THREE.MathUtils.clamp(y,-.5,.5)*h;if(i===0)path.moveTo(px,py);else path.lineTo(px,py);});
  path.closePath();
  cutouts?.forEach(loop=>{
   if(loop.length<3)return;
   const hole=new THREE.Path();
   loop.forEach(([x,y],i)=>{const px=THREE.MathUtils.clamp(x,-.48,.48)*w,py=THREE.MathUtils.clamp(y,-.48,.48)*h;if(i===0)hole.moveTo(px,py);else hole.lineTo(px,py);});
   hole.closePath();path.holes.push(hole);
  });
  const geometry=new THREE.ExtrudeGeometry(path,{depth:d,steps:1,bevelEnabled:true,bevelSegments:2,bevelSize:Math.min(w,h,d)*.025,bevelThickness:Math.min(w,h,d)*.025,curveSegments:1});
  geometry.translate(0,0,-d/2);geometry.computeVertexNormals();return geometry;
 }
 if(shape==='hull'){
  // Chamfered pressure hull with a tapered bow and stern, extruded along local Z.
  const profile=new THREE.Shape();
  profile.moveTo(-w*.34,-h*.5);profile.lineTo(w*.34,-h*.5);
  profile.lineTo(w*.5,-h*.24);profile.lineTo(w*.5,h*.24);
  profile.lineTo(w*.34,h*.5);profile.lineTo(-w*.34,h*.5);
  profile.lineTo(-w*.5,h*.24);profile.lineTo(-w*.5,-h*.24);profile.closePath();
  const g=new THREE.ExtrudeGeometry(profile,{depth:d,steps:1,bevelEnabled:true,bevelSegments:3,bevelSize:Math.min(w,h)*.035,bevelThickness:Math.min(w,h)*.035,curveSegments:2});
  g.translate(0,0,-d/2);g.computeVertexNormals();return g;
 }
 if(shape==='wedge'||shape==='nose'){
  const points=shape==='nose'?[[-w/2,-h/2,d/2],[w/2,-h/2,d/2],[0,h/2,d/2],[0,0,-d/2]]:[[-w/2,-h/2,d/2],[w/2,-h/2,d/2],[w/2,h/2,-d/2],[-w/2,h/2,-d/2]];
  const faces=shape==='nose'?[[0,1,2],[0,3,1],[1,3,2],[2,3,0]]:[[0,1,2],[0,2,3],[0,3,1],[1,3,2]];
  const vertices:number[]=[];
  for(const f of faces){
   const a=new THREE.Vector3(...points[f[0]] as [number,number,number]);
   const b=new THREE.Vector3(...points[f[1]] as [number,number,number]);
   const c=new THREE.Vector3(...points[f[2]] as [number,number,number]);
   vertices.push(...a.toArray(),...b.toArray(),...c.toArray());
  }
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(vertices,3));g.computeVertexNormals();return g;
 }
 if(shape==='wing'){
  const s=new THREE.Shape();s.moveTo(-w/2,-d/2);s.lineTo(w/2,-d/2);s.lineTo(w/2,d/2);s.lineTo(-w/2+w*.2,d/2);s.closePath();
  const g=new THREE.ExtrudeGeometry(s,{depth:h,bevelEnabled:true,bevelSegments:2,steps:1,bevelSize:Math.min(h,.06),bevelThickness:Math.min(h,.05)});
  g.translate(0,0,-h/2);return g;
 }
 if(shape==='cylinder'||shape==='engine')return new THREE.CylinderGeometry(w/2,w/2,d,32,1,false);
 if(shape==='sphere')return new THREE.SphereGeometry(w/2,40,28);
 if(shape==='cone')return new THREE.ConeGeometry(w/2,d,32,1,false);
 if(shape==='torus')return new THREE.TorusGeometry(w/2,Math.max(.05,h/8),16,64);
 if(shape==='pipe')return new THREE.CylinderGeometry(w/2,w/2,d,32,1,true);
 if(shape==='dome')return new THREE.SphereGeometry(w/2,40,24,0,Math.PI*2,0,Math.PI/2);
 if(shape==='solarPanel'||shape==='radiator'||shape==='landingGear'||shape==='cargoBay')return new THREE.BoxGeometry(w,h,d);
 if(shape==='antenna')return new THREE.CylinderGeometry(Math.max(.025,w*.025),Math.max(.06,w*.07),d,12,1,false);
 if(shape==='room'||shape==='corridor')return new THREE.BoxGeometry(w,h,d);
 return new THREE.BoxGeometry(w,h,d);
}
