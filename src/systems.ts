export interface ShipSystemsInput { reactorKw:number; batteryKwh:number; batteryCharge:number; solarKw:number; loadKw:number; radiatorKw:number; crew:number; volumeM3:number; oxygenKg:number; }
export interface ShipSystemsState { batteryCharge:number; temperatureC:number; pressureKpa:number; oxygenKg:number; powerBalanceKw:number; powerFraction:number; }
export function stepSystems(input:ShipSystemsInput,state:ShipSystemsState,dt:number):ShipSystemsState{
 const generation=input.reactorKw+input.solarKw, balance=generation-input.loadKw;
 const charge= Math.max(0,Math.min(1,state.batteryCharge+balance*dt/3600/Math.max(.1,input.batteryKwh)));\n const batterySupply=balance<0?Math.min(-balance,input.batteryKwh*state.batteryCharge*3600/Math.max(1,dt)):0;\n const availablePower=generation+batterySupply;
 const thermalLoad=Math.max(0,input.loadKw)*.018+Math.max(0,input.reactorKw)*.025;
 const temperature=state.temperatureC+(thermalLoad-input.radiatorKw*.04)*dt/60;
 const oxygenUse=input.crew*.00084*dt/3600;
 const oxygen=Math.max(0,state.oxygenKg-oxygenUse);
 const oxygenRatio=Math.min(1,oxygen/Math.max(.001,input.oxygenKg));
 const pressure=Math.max(0,101.3*oxygenRatio*(input.volumeM3>0?1:0));
 return {batteryCharge:charge,temperatureC:temperature,pressureKpa:pressure,oxygenKg:oxygen,powerBalanceKw:balance,powerFraction:input.loadKw>0?Math.min(1,availablePower/input.loadKw):1};
}
export const initialSystemsState=():ShipSystemsState=>({batteryCharge:.92,temperatureC:22,pressureKpa:101.3,oxygenKg:850,powerBalanceKw:0,powerFraction:1});
