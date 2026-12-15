import {chromium} from 'playwright';
const browser=await chromium.launch({channel:'msedge',headless:true,args:['--enable-webgl','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
try{
const p=await browser.newPage({viewport:{width:390,height:844},deviceScaleFactor:1,isMobile:true,hasTouch:true});
const errs=[];p.on('pageerror',e=>errs.push(e.message));p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,3000));});
await p.goto(process.argv[2],{waitUntil:'domcontentloaded'});await p.waitForFunction(()=>window.__showcase?.ready||window.__showcase?.error,null,{timeout:90000});await p.waitForTimeout(2000);
const start=await p.evaluate(()=>window.__showcase);if(!start.ready)throw Error(JSON.stringify(start));
await p.screenshot({path:process.argv[3]});
const box=await p.locator('#joystick').boundingBox(),c=await p.context().newCDPSession(p);
let x=box.x+box.width/2,y=box.y+box.height/2;
await c.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x,y}]});await c.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x,y:y-40}]});await p.waitForTimeout(1800);await c.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});await p.waitForTimeout(400);
const after=await p.evaluate(()=>window.__showcase);
await c.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x:250,y:400}]});await c.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:330,y:380}]});await c.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});await p.waitForTimeout(600);
const looked=await p.evaluate(()=>window.__showcase);
await p.screenshot({path:process.argv[3].replace('.png','-moved.png')});
const move=Math.hypot(after.position[0]-start.position[0],after.position[2]-start.position[2]);
console.log(JSON.stringify({start,after,looked,move,look:Math.abs(looked.yaw-after.yaw),canvas:await p.locator('canvas').boundingBox(),errors:errs.slice(0,5)},null,2));
if(move<.08||Math.abs(looked.yaw-after.yaw)<.1||start.shaders<100||errs.length)process.exitCode=1;
}finally{await browser.close()}