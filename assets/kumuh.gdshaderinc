// Weathering of a dense, humid, low-cost settlement. Every mask is a function
// of a physical driver: gravity (streaks), capillary rise (plinth), traffic
// (potholes, oil), or edge deposition (mud), sampled in world metres.
float ku_hash(vec2 p){
    vec3 a=fract(p.xyx*vec3(.1031,.1030,.0973));
    a+=dot(a,a.yzx+33.33);
    return fract((a.x+a.y)*a.z);
}
vec2 ku_hash2(vec2 p){return vec2(ku_hash(p),ku_hash(p+vec2(41.3,17.9)));}
float ku_noise(vec2 p){
    vec2 c=floor(p),f=fract(p);f=f*f*(3.-2.*f);
    return mix(mix(ku_hash(c),ku_hash(c+vec2(1.,0.)),f.x),
        mix(ku_hash(c+vec2(0.,1.)),ku_hash(c+1.),f.x),f.y);
}
float ku_fbm(vec2 p){
    return ku_noise(p)*.53+ku_noise(p*2.17+7.1)*.29+ku_noise(p*4.9+3.7)*.18;
}
// Work in linear light; Compatibility shades sRGB values directly.
vec3 ku_lin(vec3 c){return OUTPUT_IS_SRGB?pow(c,vec3(.4545)):c;}

// Bowl depth 0..1 of an isolated pothole. One candidate per 3.7 m cell.
float ku_hole(vec2 p,float chance){
    vec2 q=p/3.7;vec2 cell=floor(q-.5);float depth=0.;
    float rag=ku_noise(p*3.3)*.30+ku_noise(p*8.7)*.13;
    for(int i=0;i<2;i++)for(int j=0;j<2;j++){
        vec2 id=cell+vec2(float(i),float(j));
        float pick=ku_hash(id+3.7);
        if(pick>chance)continue;
        vec2 centre=(id+.5+(ku_hash2(id)-.5)*.42)*3.7;
        float r=.34+.72*ku_hash(id+9.1);
        vec2 d=(p-centre)*mix(vec2(1.,1.35),vec2(1.3,1.),step(.5,ku_hash(id+5.)));
        depth=max(depth,1.-length(d)/r-rag*.75+.12);
    }
    return clamp(depth,0.,1.);
}
// Voronoi border: fatigue ("crocodile") cracking of a flexed asphalt skin.
float ku_crack(vec2 p){
    vec2 c=floor(p),f=fract(p);float a=8.,b=8.;
    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
        vec2 g=vec2(float(i),float(j));
        float d=length(g+ku_hash2(c+g)-f);
        if(d<a){b=a;a=d;}else if(d<b)b=d;
    }
    return b-a;
}
// lane.x: signed metres from the crown, lane.y: half width, 0 off a road.
// Returns wet amount; edits pigment, normal tilt and roughness in place.
float ku_ground(int kind,vec2 p,vec2 lane,float grain,float rain,float px,
        inout vec3 c,inout vec2 tilt,inout float rough,inout float shade){
    float broad=ku_fbm(p*.37),mid=ku_fbm(p*1.6+11.),fine=ku_noise(p*13.);
    float near=1.-smoothstep(.02,.09,px);
    bool road=lane.y>.3;
    float edge=road?lane.y-abs(lane.x):1.;
    vec3 earth=mix(ku_lin(vec3(.105,.066,.036)),ku_lin(vec3(.20,.142,.086)),mid)*(.72+.4*grain);
    float wet=0.;
    if(kind==7){
        float l=dot(c,vec3(.3,.59,.11));
        c=mix(c,vec3(l)*vec3(1.05,1.,.91),.7)*(.40+.34*broad);
        // Bitumen patches laid square by hand over earlier failures.
        vec2 g=p/vec2(3.3,2.6);vec2 id=floor(g);vec2 f=fract(g);
        if(ku_hash(id+20.)>.66){
            vec2 lo=.08+.22*ku_hash2(id+2.),hi=.95-.28*ku_hash2(id+4.);
            vec2 b=min(f-lo,hi-f)*vec2(3.3,2.6)+(ku_noise(p*4.)-.5)*.12;
            float inside=smoothstep(-.02,.03,min(b.x,b.y));
            c=mix(c,c*mix(.48,1.42,ku_hash(id+8.)),inside);
            c*=1.-.42*near*(1.-smoothstep(.0,.045,abs(min(b.x,b.y))));
        }
        float tired=smoothstep(.54,.68,ku_fbm(p*.52+40.));
        float seam=1.-smoothstep(.015,.07+px*6.,ku_crack(p*6.7+mid*.8));
        c*=1.-.58*seam*tired*(.35+.65*near);shade*=1.-.3*seam*tired;
        float drip=smoothstep(.70,.86,ku_fbm(p*vec2(1.1,.9)+70.));
        c*=1.-.5*drip;rough=mix(rough,.44,drip*.6);
    }else{
        c*=(kind==14?.42:.30)+.34*broad;
        float slime=smoothstep(.50,.76,ku_fbm(p*.83+25.));
        c=mix(c,c*vec3(.46,.60,.36),slime*.75);
        float spit=step(.955,ku_noise(p*7.3))*near;c*=1.-.35*spit;
    }
    // Dust and silt settle out of the wheel path, against walls and kerbs.
    float silt=road?1.-smoothstep(.02,.70+.75*broad,edge-.95*(mid-.42)):smoothstep(.50,.70,broad*.7+mid*.36);
    if(kind==15)silt=.75;
    c=mix(c,earth,silt*(road?.92:.80));
    rough=mix(rough,.95,silt);
    float moss=smoothstep(.63,.80,ku_fbm(p*1.9+55.))*(road?1.-smoothstep(.05,.55,edge):.45);
    c=mix(c,ku_lin(vec3(.052,.078,.026)),moss*.7);
    float chance=kind==7?.70:kind==14?.24:road?.30:.30;
    if(road && lane.y<.75)chance*=.5;
    float d=ku_hole(p,chance);
    if(d>.001){
        float h=.045;
        tilt=vec2(ku_hole(p+vec2(h,0.),chance)-d,ku_hole(p+vec2(0.,h),chance)-d)/h*.13;
        float bowl=smoothstep(.02,.13,d);
        float rim=smoothstep(.0,.035,d)*(1.-smoothstep(.06,.17,d));
        float grit=ku_noise(p*41.)*near;
        vec3 rubble=earth*(.62+.34*fine+.75*smoothstep(.55,.8,grit));
        c=mix(c,rubble,bowl);
        c*=1.-.62*rim;shade*=1.-.45*bowl*(1.-smoothstep(.2,.7,d));
        float level=.24+.26*ku_hash(floor(p/11.))-.18*rain;
        float pool=smoothstep(level,level+.035,d);
        c=mix(c,ku_lin(vec3(.030,.024,.015)),pool*.94);
        c*=1.-.35*bowl*(1.-pool);
        tilt*=1.-pool;rough=mix(rough,.09,pool);wet=pool;
    }
    return wet;
}
// Vertical faces. along/up are metres; height is metres above grade, <0 if
// unsurveyed; age 0..1 is the lot's maintenance state.
void ku_wall(int kind,float along,float up,float height,float age,float grain,float px,vec2 facing,
        inout vec3 c,inout float rough,inout float relief,inout float shade){
    float near=1.-smoothstep(.02,.10,px);
    vec2 w=vec2(along+facing.x*31.,up+facing.y*17.);
    float broad=ku_fbm(w*.41),mid=ku_fbm(w*1.45+5.);
    // Rain-borne soot runs straight down and thins out below each ledge.
    float run=ku_fbm(vec2(along*2.9,up*.21)+facing*13.)*.68+ku_noise(vec2(along*11.,up*.5))*.32;
    float soot=smoothstep(.50-.10*age,.80,run)*(.38+.62*broad);
    c*=.70+.34*broad;
    float low=height>=0.?exp(-height*1.65):0.;
    if(kind==1 || kind==3){
        // Coat fails where salts crystallise: low walls and old lots first.
        float loss=ku_fbm(w*.72+9.)+.13*low+.10*age+.05*(mid-.5)+.055*(ku_noise(w*7.3)-.5)+.03*(ku_noise(w*19.)-.5);
        float bare=smoothstep(.665,.68,loss),scar=smoothstep(.61,.665,loss);
        vec3 render=ku_lin(vec3(.225,.212,.188))*(.68+.5*grain);
        c=mix(c,render,scar);
        if(bare>0.){
            float joint=ka_laid_joint(vec2(along,up),vec2(max(px,.0004)),vec2(.21,.07),.0065,.5);
            float unit=ku_hash(floor(vec2(along/.21+.5*mod(floor(up/.07),2.),up/.07)));
            vec3 clay=mix(ku_lin(vec3(.180,.070,.040)),ku_lin(vec3(.285,.125,.072)),unit)*(.7+.4*grain);
            c=mix(c,mix(clay,render*.62,joint*.8),bare);
            relief=mix(relief,1.,bare*.7);
        }
        shade*=1.-.42*near*smoothstep(.645,.665,loss)*(1.-smoothstep(.68,.70,loss));
        // Hand-made repairs in raw cement, never painted afterwards.
        float mend=smoothstep(.70,.715,ku_fbm(w*.55+90.));
        c=mix(c,render*1.12,mend*.85);
    }
    float mould=clamp(soot*(.44+.60*age)+low*(.36+.55*mid),0.,1.);
    vec3 algae=mix(ku_lin(vec3(.026,.030,.021)),ku_lin(vec3(.060,.080,.030)),smoothstep(.45,.72,mid)*low);
    c=mix(c,algae,mould*(kind==1 || kind==3?.80:kind==2?.66:kind==8?.30:.46));
    // Road splash carries silt to about knee height.
    float splash=height>=0.?1.-smoothstep(.02,.62,height+.30*(mid-.5)):0.;
    c=mix(c,ku_lin(vec3(.115,.078,.046)),splash*.52);
    rough=mix(rough,.93,mould*.6);
}
void ku_roof(int kind,vec2 slope,float age,float grain,inout vec3 c,inout float rough,inout float oxide){
    float broad=ku_fbm(slope*.45),mid=ku_fbm(slope*1.7+21.);
    float run=ku_fbm(vec2(slope.x*3.1,slope.y*.33)+4.);
    if(kind==6){
        float sheet=ku_hash(floor(slope/vec2(.80,1.8))+3.);
        c*=mix(.42,.98,sheet);
        float rust=smoothstep(.47,.74,mid*.55+run*.32+sheet*.26);
        vec3 iron=mix(ku_lin(vec3(.052,.027,.017)),ku_lin(vec3(.165,.078,.040)),mid)*(.7+.5*grain);
        c=mix(c,iron,rust*.90);oxide=max(oxide,rust);rough=mix(rough,.92,rust);
    }else{
        c=mix(vec3(dot(c,vec3(.3,.59,.11))),c,.74)*(.40+.50*broad);
        float tile=ku_hash(floor(slope/vec2(.225,.30))+8.);c*=.74+.42*tile;
        float lichen=smoothstep(.47,.72,run*.6+mid*.42);
        c=mix(c,ku_lin(vec3(.035,.035,.022)),lichen*.72);
        c=mix(c,ku_lin(vec3(.070,.088,.032)),smoothstep(.62,.80,mid)*.5);
    }
}
