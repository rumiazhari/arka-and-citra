// Original tileable limewash study. Run from repository root with Node and ImageMagick 6.
import {execFileSync} from 'node:child_process';
const size = 2048;
let state = 7129;
const random = () => (state = Math.imul(1664525,state)+1013904223 >>> 0) / 4294967296;
function field(w,h) {
    const samples = Float32Array.from({length:w*h}, () => random()-.5);
    const at = (x,y) => samples[((y+h)%h)*w+(x+w)%w];
    return (u,v) => {
        const x=Math.floor(u*w), y=Math.floor(v*h), a=u*w-x, b=v*h-y;
        return (1-b)*((1-a)*at(x,y)+a*at(x+1,y))+b*((1-a)*at(x,y+1)+a*at(x+1,y+1));
    };
}
const cloud=field(5,5), warp=field(21,21), flakes=field(84,92), rain=field(240,12), bristle=field(91,690);
const pigment=new Uint8ClampedArray(size*size*3), matte=new Uint8ClampedArray(size*size);
for(let i=0;i<matte.length;i++){
    const u=i%size/size,v=Math.floor(i/size)/size;
    const x=u+.033*warp(u,v), y=v+.024*flakes(u,v);
    const mass=cloud(x,y)+.42*warp(x,y)+.3*rain(u,y)+.25*flakes(x,y);
    const loss=mass<-.32 ? 1 : 0;
    const light=201+67*mass+27*bristle(x,v+.015*warp(u,v))+18*(random()-.5)-35*loss;
    pigment[3*i]=light+6-14*loss;
    pigment[3*i+1]=light;
    pigment[3*i+2]=light-13-9*loss;
    matte[i]=217+49*mass-57*loss+18*flakes(x,y);
}
for(const [name,format,data] of [['lime','rgb',pigment],['rough','gray',matte]])
    execFileSync('convert',['-size',size+'x'+size,'-depth','8',format+':-','-quality','76','assets/clinic/'+name+'.webp'],{input:data});
