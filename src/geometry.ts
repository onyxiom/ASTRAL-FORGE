import * as THREE from 'three';
export type ShapeKind='block'|'wedge'|'nose'|'wing'|'cylinder'|'room'|'corridor'|'engine'|'reactor'|'cockpit'|'turret';
export function createPartGeometry(shape:ShapeKind,size:[number,number,number]):THREE.BufferGeometry{
 const [w,h,d]=size;
 if(shape==='wedge'||shape==='nose'){
  const points=shape==='nose'?[[-w/2,-h/2,d/2],[w/2,-h/2,d/2],[0,h/2,d/2],[0,0,-d/2]]:[[-w/2,-h/2,d/2],[w/2,-h/2,d/2],[w/2,h/2,-d/2],[-w/2,h/2,-d/2]];
  const faces=shape==='nose'?[[0,1,2],[0,3,1],[1,3,2],[2,3,0]]:[[0,1,2],[0,2,3],[0,3,1],[1,3,2]];
  const vertices:number[]=[];for(const f of faces){const a=new THREE.Vector3(...points[f[0]] as [number,number,number]),b=new THREE.Vector3(...points[f[1]] as [number,number,number]),c=new THREE.Vector3(...points[f[2]] as [number,number,number]);vertices.push(...a.toArray(),...b.toArray(),...c.toArray());}
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(vertices,3));g.computeVertexNormals();return g;
 }
 if(shape==='wing'){const s=new THREE.Shape();s.moveTo(-w/2,-d/2);s.lineTo(w/2,-d/2);s.lineTo(w/2,d/2);s.lineTo(-w/2+w*.2,d/2);s.closePath();return new THREE.ExtrudeGeometry(s,{depth:h,bevelEnabled:true,bevelSegments:2,steps:1,bevelSize:.06,bevelThickness:.05});}
 if(shape==='cylinder'||shape==='engine')return new THREE.CylinderGeometry(w/2,w/2,d,24);
 if(shape==='room'||shape==='corridor'){const g=new THREE.BoxGeometry(w,h,d);return g;}
 return new THREE.BoxGeometry(w,h,d);
}
