import * as THREE from 'three';

export type ShapeKind='customHull'|'hull'|'block'|'wedge'|'nose'|'wing'|'cylinder'|'room'|'corridor'|'engine'|'reactor'|'cockpit'|'turret'|'sphere'|'cone'|'torus'|'pipe'|'dome'|'solarPanel'|'radiator'|'landingGear'|'cargoBay'|'antenna'|'freeform';


function polygonArea(loop:[number,number][]):number{return loop.reduce((sum,p,i)=>{const q=loop[(i+1)%loop.length];return sum+p[0]*q[1]-q[0]*p[1];},0)/2;}
function orientation(a:[number,number],b:[number,number],c:[number,number]):number{return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);}
function segmentsCross(a:[number,number],b:[number,number],c:[number,number],d:[number,number]):boolean{
 const eps=1e-8,o1=orientation(a,b,c),o2=orientation(a,b,d),o3=orientation(c,d,a),o4=orientation(c,d,b);
 return ((o1>eps&&o2< -eps)||(o1< -eps&&o2>eps))&&((o3>eps&&o4< -eps)||(o3< -eps&&o4>eps));
}
function validLoop(loop:[number,number][]):boolean{
 if(loop.length<3||loop.length>64||loop.some(p=>!Number.isFinite(p[0])||!Number.isFinite(p[1])))return false;
 if(Math.abs(polygonArea(loop))<1e-5)return false;
 for(let i=0;i<loop.length;i++)for(let j=i+1;j<loop.length;j++){
  if(j===i||j===(i+1)%loop.length||i===(j+1)%loop.length)continue;
  if(segmentsCross(loop[i],loop[(i+1)%loop.length],loop[j],loop[(j+1)%loop.length]))return false;
 }
 return true;
}
function insideLoop(point:[number,number],loop:[number,number][]):boolean{
 let inside=false;for(let i=0,j=loop.length-1;i<loop.length;j=i++){
  const a=loop[i],b=loop[j];if((a[1]>point[1])!==(b[1]>point[1])&&point[0]<(b[0]-a[0])*(point[1]-a[1])/(b[1]-a[1])+a[0])inside=!inside;
 }return inside;
}
function loopsOverlap(a:[number,number][],b:[number,number][]):boolean{
 for(let i=0;i<a.length;i++)for(let j=0;j<b.length;j++)if(segmentsCross(a[i],a[(i+1)%a.length],b[j],b[(j+1)%b.length]))return true;
 return insideLoop(a[0],b)||insideLoop(b[0],a);
}
function loopContained(inner:[number,number][],outer:[number,number][]):boolean{
 if(!inner.every(point=>insideLoop(point,outer)))return false;
 for(let i=0;i<inner.length;i++){
  const a=inner[i],b=inner[(i+1)%inner.length],mid:[number,number]=[(a[0]+b[0])/2,(a[1]+b[1])/2];
  if(!insideLoop(mid,outer))return false;
  for(let j=0;j<outer.length;j++)if(segmentsCross(a,b,outer[j],outer[(j+1)%outer.length]))return false;
 }
 return true;
}

/** Parametric metre-scale part geometry. Every generated geometry is centred on its local origin. */
export function createPartGeometry(shape:ShapeKind,size:[number,number,number],profile?:number[],profilePositions?:number[],profileHeight?:number[],outline?:[number,number][],cutouts?:[number,number][][],bevelRatio?:number,bevelSegments=2):THREE.BufferGeometry{
 const [w,h,d]=size;
 if(shape==='customHull'){
  const ratios=profile&&profile.length>=2?profile:[.2,.45,.75,.95,1,.95,.75,.45,.2];
  const positions=profilePositions&&profilePositions.length===ratios.length?profilePositions:ratios.map((_,i)=>i/(ratios.length-1));
  const ordered=ratios.map((ratio,i)=>({ratio,index:i,position:THREE.MathUtils.clamp(Number.isFinite(positions[i])?positions[i]:i/(ratios.length-1),0,1),height:profileHeight?.[i]??1}))
   .sort((a,b)=>a.position-b.position)
   .filter((item,i,list)=>i===0||item.position-list[i-1].position>1e-4);
  if(ordered.length<2)return new THREE.BoxGeometry(w,h,d);
  const section=[[-.42,-.5],[.42,-.5],[.5,-.32],[.5,.32],[.42,.5],[-.42,.5],[-.5,.32],[-.5,-.32]];
  const sample=(values:number[],segment:number,t:number)=>{
   const p0=values[Math.max(0,segment-1)],p1=values[segment],p2=values[segment+1],p3=values[Math.min(values.length-1,segment+2)];
   const t2=t*t,t3=t2*t;
   return .5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t2+(-p0+3*p1-3*p2+p3)*t3);
  };
  const widths=ordered.map(item=>THREE.MathUtils.clamp(item.ratio,.1,1.5));
  const heights=ordered.map(item=>THREE.MathUtils.clamp(item.height,.1,1.5));
  const rings:{z:number;points:THREE.Vector3[]}[]=[];
  const subdivisions=8;
  for(let segment=0;segment<ordered.length-1;segment++){
   for(let step=0;step<subdivisions;step++){
    const t=step/subdivisions;
    const position=THREE.MathUtils.lerp(ordered[segment].position,ordered[segment+1].position,t);
    const width=THREE.MathUtils.clamp(sample(widths,segment,t),.1,1.5);
    const height=THREE.MathUtils.clamp(sample(heights,segment,t),.1,1.5);
    const z=-d/2+d*position;
    rings.push({z,points:section.map(([x,y])=>new THREE.Vector3(x*w*width,y*h*height,z))});
   }
  }
  const last=ordered[ordered.length-1];
  rings.push({z:-d/2+d*last.position,points:section.map(([x,y])=>new THREE.Vector3(x*w*widths[widths.length-1],y*h*heights[heights.length-1],-d/2+d*last.position))});
  const vertices:number[]=[],indices:number[]=[];
  rings.forEach(ring=>ring.points.forEach(point=>vertices.push(...point.toArray())));
  const sides=section.length;
  for(let r=0;r<rings.length-1;r++)for(let j=0;j<sides;j++){
   const k=(j+1)%sides,a=r*sides+j,b=r*sides+k,c=(r+1)*sides+k,e=(r+1)*sides+j;
   indices.push(a,b,c,a,c,e);
  }
  const frontCenter=vertices.length/3;vertices.push(0,0,rings[0].z);
  const backCenter=vertices.length/3;vertices.push(0,0,rings[rings.length-1].z);
  for(let j=0;j<sides;j++){
   const k=(j+1)%sides;
   indices.push(frontCenter,j,k);
   const base=(rings.length-1)*sides;
   indices.push(backCenter,base+k,base+j);
  }
  const custom=new THREE.BufferGeometry();
  custom.setAttribute('position',new THREE.Float32BufferAttribute(vertices,3));
  custom.setIndex(indices);custom.computeVertexNormals();custom.computeBoundingBox();custom.computeBoundingSphere();
  return custom;
 }
 if(shape==='freeform'){
  const fallback:[number,number][]=[[-.5,-.35],[.2,-.5],[.5,-.1],[.25,.5],[-.35,.35],[-.5,0]];
  const candidate=outline&&validLoop(outline)?outline:fallback;
  const points=candidate.map(([x,y])=>[THREE.MathUtils.clamp(x,-.5,.5),THREE.MathUtils.clamp(y,-.5,.5)] as [number,number]);
  const path=new THREE.Shape();
  points.forEach(([x,y],i)=>{const px=x*w,py=y*h;if(i===0)path.moveTo(px,py);else path.lineTo(px,py);});
  path.closePath();
  const accepted:[number,number][][]=[];
  cutouts?.forEach(loop=>{
   const normalized=loop.map(([x,y])=>[THREE.MathUtils.clamp(x,-.48,.48),THREE.MathUtils.clamp(y,-.48,.48)] as [number,number]);
   if(!validLoop(normalized)||!loopContained(normalized,points)||accepted.some(other=>loopsOverlap(other,normalized)))return;
   const hole=new THREE.Path();
   normalized.forEach(([x,y],i)=>{const px=x*w,py=y*h;if(i===0)hole.moveTo(px,py);else hole.lineTo(px,py);});
   hole.closePath();path.holes.push(hole);accepted.push(normalized);
  });
  const bevel=Math.min(w,h,d)*THREE.MathUtils.clamp(bevelRatio??.025,0,.2);const geometry=new THREE.ExtrudeGeometry(path,{depth:d,steps:1,bevelEnabled:bevel>1e-5,bevelSegments:Math.round(THREE.MathUtils.clamp(bevelSegments,1,8)),bevelSize:bevel,bevelThickness:bevel,curveSegments:1});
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

/**
 * Revolves a closed 2D radial profile around the local Y axis.
 * Profile coordinates are [radius, height] in metres.
 */
export function createRevolutionGeometry(
 profile:[number,number][],
 segments=64,
 angle=Math.PI*2
):THREE.BufferGeometry{
 const safeSegments=Math.max(12,Math.min(256,Math.floor(segments)||64));
 const safeAngle=THREE.MathUtils.clamp(angle,Math.PI/18,Math.PI*2);
 if(profile.length<3||profile.some(([radius,height])=>!Number.isFinite(radius)||!Number.isFinite(height)||radius<0)||!validLoop(profile)){
  return new THREE.BufferGeometry();
 }
 const points=profile.map(([radius,height])=>new THREE.Vector2(radius,height));
 const first=points[0],last=points[points.length-1];
 if(first.distanceToSquared(last)>1e-10)points.push(first.clone());
 if(points.length<4)return new THREE.BufferGeometry();
 const geometry=new THREE.LatheGeometry(points,safeSegments,0,safeAngle);
 geometry.computeVertexNormals();
 geometry.computeBoundingBox();
 geometry.computeBoundingSphere();
 return geometry;
}
