import * as THREE from 'three';

export type FlightMode = 'surface' | 'orbit';
export interface FlightState {
  position: THREE.Vector3;
  velocity: THREE.Vector3;
  attitude: THREE.Quaternion;
  angularVelocity: THREE.Vector3;
  fuelKg: number;
  mode: FlightMode;
  time: number;
}
export interface FlightInput { throttle:number; pitch:number; yaw:number; roll:number; }
export interface FlightStats { altitude:number; speed:number; apoapsis:number; periapsis:number; dynamicPressure:number; gravity:number; }
const MU=3.986004418e14, EARTH_RADIUS=6_371_000, G0=9.80665;
export const createFlightState=():FlightState=>({
 position:new THREE.Vector3(0,EARTH_RADIUS+150000,0),velocity:new THREE.Vector3(0,0,0),
 attitude:new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0,0,-1),new THREE.Vector3(0,1,0)),angularVelocity:new THREE.Vector3(),fuelKg:12000,mode:'ascent',time:0
});
/** Newtonian point-mass integrator with finite propellant and a simple exponential-atmosphere drag model. */
export function stepFlight(state:FlightState,input:FlightInput,dt:number,massDry:number,thrustN:number,isp:number):FlightState{
 const s={...state,position:state.position.clone(),velocity:state.velocity.clone(),attitude:state.attitude.clone(),angularVelocity:state.angularVelocity.clone()};
 const throttle=THREE.MathUtils.clamp(input.throttle,0,1);
 const r=s.position.length(); const gravity=MU/Math.max(r*r,1);
 const radial=s.position.clone().normalize();
 const gravityAcc=radial.multiplyScalar(-gravity);
 const forward=new THREE.Vector3(0,0,-1).applyQuaternion(s.attitude);
 const mass=Math.max(1,massDry+s.fuelKg);
 const actualThrust=s.fuelKg>0?thrustN*throttle:0;
 const altitude=r-EARTH_RADIUS;
 const density=1.225*Math.exp(-Math.max(0,altitude)/8500);
 const speed=s.velocity.length();
 const dragAcc=s.velocity.lengthSq()>0?s.velocity.clone().normalize().multiplyScalar(-0.5*density*speed*speed*10/mass):new THREE.Vector3();
 const acceleration=gravityAcc.addScaledVector(forward,actualThrust/mass).add(dragAcc);
 s.velocity.addScaledVector(acceleration,dt);
 s.position.addScaledVector(s.velocity,dt);
 const nextRadius=s.position.length();if(nextRadius<EARTH_RADIUS+10){const normal=s.position.clone().normalize();s.position.copy(normal.clone().multiplyScalar(EARTH_RADIUS+10));const inward=s.velocity.dot(normal);if(inward<0)s.velocity.addScaledVector(normal,-inward);}
 const turnRate=1.2;
 const delta=new THREE.Quaternion().setFromEuler(new THREE.Euler(input.pitch*turnRate*dt,input.yaw*turnRate*dt,input.roll*turnRate*dt,'XYZ'));
 s.attitude.multiply(delta).normalize();
 const flow=actualThrust/(Math.max(1,isp)*G0);
 s.fuelKg=Math.max(0,s.fuelKg-flow*dt);
 s.time+=dt;
 return s;
}
export function flightStats(s:FlightState):FlightStats{
 const r=s.position.length(),v=s.velocity.length(),energy=v*v/2-MU/r;
 const h=s.position.clone().cross(s.velocity).length();
 const eccentricity=Math.sqrt(Math.max(0,1+2*energy*h*h/(MU*MU)));
 const a=Math.abs(energy)>1e-8?-MU/(2*energy):Infinity;
 const apo=Number.isFinite(a)&&energy<0?a*(1+eccentricity)-EARTH_RADIUS:Infinity;
 const peri=Number.isFinite(a)&&energy<0?a*(1-eccentricity)-EARTH_RADIUS:Math.max(0,r-EARTH_RADIUS);
 return {altitude:r-EARTH_RADIUS,speed:v,apoapsis:apo,periapsis:peri,dynamicPressure:.5*1.225*Math.exp(-Math.max(0,r-EARTH_RADIUS)/8500)*v*v,gravity:MU/(r*r)};
}
export const EARTH_R=EARTH_RADIUS;
