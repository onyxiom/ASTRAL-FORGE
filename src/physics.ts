import * as THREE from 'three';

export type FlightMode = 'ascent' | 'orbit';
export interface FlightState {
 position:THREE.Vector3; velocity:THREE.Vector3; attitude:THREE.Quaternion;
 angularVelocity:THREE.Vector3; fuelKg:number; mode:FlightMode; time:number;
}
export interface FlightInput { throttle:number; pitch:number; yaw:number; roll:number; }
export interface FlightStats { altitude:number; speed:number; apoapsis:number; periapsis:number; dynamicPressure:number; gravity:number; }
const MU=3.986004418e14,EARTH_RADIUS=6_371_000,G0=9.80665;
const atmosphereDensity=(altitude:number)=>altitude>120000?0:1.225*Math.exp(-Math.max(0,altitude)/8500);

export const createFlightState=():FlightState=>({
 position:new THREE.Vector3(0,EARTH_RADIUS+150000,0),velocity:new THREE.Vector3(),
 attitude:new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0,0,-1),new THREE.Vector3(0,1,0)),
 angularVelocity:new THREE.Vector3(),fuelKg:12000,mode:'ascent',time:0
});

function accelerationAt(position:THREE.Vector3,velocity:THREE.Vector3,forward:THREE.Vector3,thrust:number,mass:number):THREE.Vector3{
 const r=Math.max(position.length(),EARTH_RADIUS),altitude=r-EARTH_RADIUS;
 const gravity=position.clone().normalize().multiplyScalar(-MU/(r*r));
 const speed=velocity.length(),density=atmosphereDensity(altitude);
 const drag=speed>1e-8?velocity.clone().multiplyScalar(-.5*density*speed*10/mass):new THREE.Vector3();
 return gravity.addScaledVector(forward,thrust/mass).add(drag);
}

/** Midpoint (RK2) translational integration with variable gravity, drag and finite propellant. */
export function stepFlight(state:FlightState,input:FlightInput,dt:number,dryMass:number,thrustN:number,isp:number):FlightState{
 const s:FlightState={...state,position:state.position.clone(),velocity:state.velocity.clone(),attitude:state.attitude.clone(),angularVelocity:state.angularVelocity.clone()};
 const h=THREE.MathUtils.clamp(dt,0,.05),throttle=THREE.MathUtils.clamp(input.throttle,0,1);
 const mass=Math.max(1,dryMass+s.fuelKg),actualThrust=s.fuelKg>0?Math.max(0,thrustN)*throttle:0;
 const forward=new THREE.Vector3(0,0,-1).applyQuaternion(s.attitude).normalize();
 const a0=accelerationAt(s.position,s.velocity,forward,actualThrust,mass);
 const midPosition=s.position.clone().addScaledVector(s.velocity,h*.5);
 const midVelocity=s.velocity.clone().addScaledVector(a0,h*.5);
 const aMid=accelerationAt(midPosition,midVelocity,forward,actualThrust,mass);
 s.position.addScaledVector(midVelocity,h);
 s.velocity.addScaledVector(aMid,h);
 const radius=s.position.length();
 if(radius<EARTH_RADIUS+10){
  const normal=s.position.clone().normalize();
  s.position.copy(normal.clone().multiplyScalar(EARTH_RADIUS+10));
  const inward=s.velocity.dot(normal);if(inward<0)s.velocity.addScaledVector(normal,-inward);
 }
 const turnRate=1.2;
 s.angularVelocity.set(input.pitch*turnRate,input.yaw*turnRate,input.roll*turnRate);
 const delta=new THREE.Quaternion().setFromEuler(new THREE.Euler(s.angularVelocity.x*h,s.angularVelocity.y*h,s.angularVelocity.z*h,'XYZ'));
 s.attitude.multiply(delta).normalize();
 const massFlow=actualThrust/(Math.max(1,isp)*G0);
 s.fuelKg=Math.max(0,s.fuelKg-massFlow*h);s.time+=h;
 return s;
}
export function flightStats(s:FlightState):FlightStats{
 const r=s.position.length(),v=s.velocity.length(),energy=v*v/2-MU/r;
 const h=s.position.clone().cross(s.velocity).length();
 const eccentricity=Math.sqrt(Math.max(0,1+2*energy*h*h/(MU*MU)));
 const semiMajor=Math.abs(energy)>1e-8?-MU/(2*energy):Infinity;
 const apo=Number.isFinite(semiMajor)&&energy<0?semiMajor*(1+eccentricity)-EARTH_RADIUS:Infinity;
 const peri=Number.isFinite(semiMajor)&&energy<0?semiMajor*(1-eccentricity)-EARTH_RADIUS:Math.max(0,r-EARTH_RADIUS);
 const altitude=r-EARTH_RADIUS,density=atmosphereDensity(altitude);
 return {altitude,speed:v,apoapsis:apo,periapsis:peri,dynamicPressure:.5*density*v*v,gravity:MU/(r*r)};
}
export const EARTH_R=EARTH_RADIUS;
