import * as THREE from 'three';

export type ShapeKind='hull'|'block'|'wedge'|'nose'|'wing'|'cylinder'|'room'|'corridor'|'engine'|'reactor'|'cockpit'|'turret';

/** Parametric metre-scale part geometry. Every generated geometry is centred on its local origin. */
export function createPartGeometry(shape:ShapeKind,size:[number,number,number]):THREE.BufferGeometry{
 const [w,h,d]=size;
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
 if(shape==='room'||shape==='corridor')return new THREE.BoxGeometry(w,h,d);
 return new THREE.BoxGeometry(w,h,d);
}
