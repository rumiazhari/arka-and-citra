import {chromium} from 'playwright';
const browser=await chromium.launch({channel:'msedge',headless:true,args:['--enable-webgl','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
try{
const p=await browser.newPage({viewport:{width:390,height:844},deviceScaleFactor:1,isMobile:true,hasTouch:true});
const errs=[];p.on('pageerror',e=>errs.push(e.message));p.on('console',m=>{if(m.type()==='error')errs.push(m.text());});
await p.goto(process.argv[2],{waitUntil:'domcontentloaded'});await p.waitForFunction(()=>window.__showcase?.ready||window.__showcase?.error,{timeout:60000});await p.waitForTimeout(900);
const start=await p.evaluate(()=>window.__showcase);if(!start.ready)throw Error(JSON.stringify(start));
await p.screenshot({path:process.argv[3]});
const box=await p.locator('#joystick').boundingBox();
const c=await p.context().newCDPSession(p);
let x=box.x+box.width/2,y=box.y+box.height/2;
await c.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x,y}]});
await c.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:x+40,y}]});
await p.waitForTimeout(1000);await c.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});await p.waitForTimeout(150);
const after=await p.evaluate(()=>window.__showcase);await p.screenshot({path:process.argv[3].replace('.png','-moved.png')});
console.log(JSON.stringify({start,after,move:Math.hypot(after.position[0]-start.position[0],after.position[2]-start.position[2]),canvas:await p.locator('canvas').boundingBox(),errors:errs},null,2));
if(Math.hypot(after.position[0]-start.position[0],after.position[2]-start.position[2])<.08||errs.length)process.exitCode=1;
}finally{await browser.close()}

