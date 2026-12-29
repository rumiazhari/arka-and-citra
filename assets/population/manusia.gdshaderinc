// Shared surface of every person: flat painted dyes, brush variation, inked
// folds and hatched shade. Distances are metres unless noted.
#include "res://assets/population/condition.gdshaderinc"
#include "res://assets/sky_access.gdshaderinc"
uniform vec4 wajah=vec4(1.,1.,1.,0.);   // mouth width, lip fullness, brow weight, age lines
uniform vec4 wajah2=vec4(0.,0.,1.,0.);  // woman, stubble, eye spacing, brow tilt
uniform vec4 wajah3=vec4(.7,.008,1.,1.);  // lid crease, mouth corner lift, upper and lower lip
uniform vec3 rambut : source_color=vec3(.1,.07,.05);
uniform vec3 iris : source_color=vec3(.17,.1,.07);
uniform float benih;
uniform int hias;
uniform vec4 dada=vec4(1.2,1.6,0.,0.);  // chest height, stature
varying vec3 site;
varying vec2 bidang;     // cloth coordinates in metres
varying float bahan;
varying float ruang;     // 0 deep in a fold, 1 on the ridge
varying float tinta;     // hatch coordinate, passed on to light()

float mh(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float mn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mh(i),mh(i+vec2(1,0)),f.x),mix(mh(i+vec2(0,1)),mh(i+vec2(1,1)),f.x),f.y);}
float garis(float d,float w){float e=fwidth(d)+1e-5;return 1.-smoothstep(w-e,w+e,abs(d));}
float isi(float d){float e=fwidth(d)+1e-5;return 1.-smoothstep(-e,e,d);}

// Print on cloth: returns the weight of the second dye. All motifs fade to
// their mean once a repeat is smaller than a few pixels.
float motif(int m,vec2 p,out vec3 kedua,vec3 dasar){
    float terang=dot(dasar,vec3(.3,.6,.1));
    kedua=terang>.22?dasar*.32:mix(dasar,vec3(.86,.74,.52),.72);
    float ulang=m==3?.075:m==4?.022:m==7?.07:m==2?.055:m==5?.05:.036;
    vec2 q=p/ulang;float pudar=smoothstep(.25,.75,length(fwidth(q)));
    vec2 i=floor(q),c=fract(q)-.5;float k=0.,rata=.3;
    if(m==1){vec2 e=abs(c)-.22;float a=length(e*mat2(vec2(.71,.71),vec2(-.71,.71))*vec2(1.7,1.));k=max(isi(a-.17)*(1.-isi(a-.10)),isi(length(c)-.06));}
    else if(m==2){float d=q.x*.8+q.y;float l=fract(d)-.5;float s=sin((q.x-q.y*.8)*7.);k=max(isi(abs(l+.12*s)-.14),garis(l-.44,.04));}
    else if(m==3){vec2 b=smoothstep(vec2(.24),vec2(.27),abs(c));k=b.x*.45+b.y*.45+.6*max(garis(c.x,.02),garis(c.y,.02));rata=.45;}
    else if(m==4){k=isi(abs(c.x)-.17);}
    else if(m==5){vec2 g=c-.22*(vec2(mh(i),mh(i+7.))-.5);float a=atan(g.y,g.x)+mh(i+3.)*6.;float r=length(g);k=isi(r-(.16+.07*cos(a*5.)));kedua=mix(kedua,vec3(.72,.22,.24),step(.6,mh(i+9.)));kedua=mix(kedua,vec3(.85,.6,.2),isi(r-.055));rata=.2;}
    else if(m==6){vec2 g=vec2(c.x,c.y+.12*sin(q.x*3.));float r=length(g*vec2(1.,1.6));k=max(garis(r-.36,.035),max(garis(r-.24,.03),isi(r-.10)));}
    else if(m==7){k=isi(abs(c.x)-.25);kedua=mix(vec3(.85,.83,.78),dasar*.25,step(.62,mh(vec2(benih,3.))));rata=.5;}
    else if(m==8){vec2 g=fract(q+vec2(.5*mod(i.y,2.),0.))-.5;k=isi(length(g)-.15);rata=.08;}
    else if(m==9){vec2 z=abs(fract(q*vec2(.6,.5))-.5);k=isi(abs(z.x+z.y-.36)-.05)+isi(z.x+z.y-.12);rata=.25;}
    return mix(clamp(k,0.,1.),rata,pudar);
}

vec3 muka(vec3 c,vec2 p,float depan){
    float ax=abs(p.x),w=wajah2.x;
    // Warmth where blood is near the surface, cool beard shadow.
    c*=mix(vec3(1.),vec3(1.10,.87,.82),.75*exp(-pow(length((vec2(ax,p.y)-vec2(.20,-.12))/vec2(.11,.09)),2.))*depan);
    c*=mix(vec3(1.),vec3(1.08,.86,.80),.6*exp(-pow(length((p-vec2(0.,-.14))/vec2(.07,.07)),2.))*depan);
    c*=mix(vec3(1.),vec3(.80,.86,.88),wajah2.y*smoothstep(-.17,-.26,p.y)*smoothstep(.33,.24,ax)*depan);
    // Lips: a cupid's bow above, one full curve below.
    float bw=.120*wajah.x,x=clamp(ax/bw,0.,1.),lengkung=1.-x*x;
    float seam=-.287+wajah3.y*x*x;
    float atas=seam+.032*wajah.y*wajah3.z*lengkung*(1.-.35*exp(-pow(ax/.018,2.))),bawah=seam-.047*wajah.y*wajah3.w*sqrt(max(0.,1.-x*x));
    float bibir=isi(max(p.y-atas,bawah-p.y))*step(ax,bw)*depan;
    c=mix(c,c*mix(vec3(.80,.60,.56),vec3(.86,.44,.44),w),bibir*.9);
    c=mix(c,c*.22,garis(p.y-seam,.0045)*step(ax,bw*1.06)*depan);
    // Ink: nostrils, nose wing, lid fold, laugh lines and forehead.
    float t=0.;
    t=max(t,.85*isi(length((vec2(ax,p.y)-vec2(.036,-.196))/vec2(1.6,.8))-.012));
    t=max(t,.45*garis(length(vec2(ax,p.y)-vec2(.064,-.160))-.038,.004)*step(.074,ax));
    float tua=wajah.w;
    vec2 lp=vec2(ax,p.y)-vec2(.104,-.18);float lw=lp.x-(-lp.y)*.42;
    t=max(t,(.18+.6*tua)*garis(lw,.0035)*smoothstep(.0,-.02,lp.y)*smoothstep(-.12,-.06,lp.y));
    t=max(t,tua*.55*(garis(p.y-.205-.01*sin(p.x*22.),.003)+garis(p.y-.255-.012*sin(p.x*19.+1.),.003))*smoothstep(.2,.13,ax));
    t=max(t,(.10+.5*tua)*garis(length((vec2(ax,p.y)-vec2(.166*wajah2.z,-.028))/vec2(1.35,.75))-.066,.0035)*step(p.y,-.045));
    t=max(t,tua*.5*garis(fract((p.y-ax*.35)*26.)-.5,.10)*smoothstep(.245,.262,ax)*smoothstep(.31,.29,ax)*smoothstep(.055,.02,abs(p.y+.005)));
    c=mix(c,c*vec3(.30,.22,.20),clamp(t,0.,1.)*depan);
    // Eyebrows: tapered brush stroke broken into hairs.
    float bx=(ax-.062)/.215,by=.094+.030*sin(clamp(bx,0.,1.)*2.5)-.022*bx+wajah2.w*(bx-.5)*.05;
    float tebal=.024*wajah.z*smoothstep(-.05,.18,bx)*(1.-.75*smoothstep(.35,1.05,bx));
    float bulu=.0022*sin(ax*330.+p.y*170.);
    float alis=isi(abs(p.y-by)+bulu-tebal)*step(0.,bx)*step(bx,1.05)*depan;
    c=mix(c,rambut*.8,alis*.93);
    return c;
}

vec3 mata(vec2 p){
    // p: angle from the pupil axis, radians.
    float r=length(p);vec3 c=mix(vec3(.80,.77,.70),vec3(.62,.50,.45),smoothstep(.45,1.1,abs(p.x)));
    float ir=.47;vec3 ic=iris*(.7+.9*smoothstep(.1,ir,r))*(.85+.3*sin(atan(p.y,p.x)*14.));
    c=mix(c,ic,isi(r-ir));c=mix(c,vec3(.01),garis(r-ir,.045));c=mix(c,vec3(.006),isi(r-.20));
    c=mix(c,vec3(1.),isi(length(p-vec2(-.15,.19))-.085));
    return c*mix(1.,.45,smoothstep(.12,.55,p.y));
}

vec4 lukis(vec2 bidang_kain,vec4 warna,vec2 uv,bool depan_muka,vec3 pos){
    vec3 c=pow(warna.rgb,vec3(2.2));int m=int(bahan+.5);float kasar=.9;
    if(m<11){
        vec3 k2;float k=m>1?motif(m-1,bidang_kain,k2,c):0.;if(m>1)c=mix(c,k2,(m==4||m==8?.86:.62)*k);
        if(m==1&&hias>0&&hias<4&&dada.z>.5){ // chest print
            vec2 g=vec2(uv.x,uv.y-dada.x);float s=0.;
            if(hias==1)s=isi(max(abs(g.x)-.10,abs(g.y)-.022));else if(hias==2)s=garis(length(g)-.062,.008)+isi(length(g)-.03);else s=isi(max(abs(g.x+g.y*.3)-.03,abs(g.y)-.07));
            c=mix(c,mix(c*.25,vec3(.75,.66,.48),step(dot(c,vec3(.3,.6,.1)),.2)),clamp(s,0.,1.)*step(abs(uv.x),.2));
        }
        // Broad brush marks, then the odd dry stroke.
        c*=.90+.20*mn(bidang_kain*vec2(16.,7.)+benih);
        float serat=mn(bidang_kain*vec2(150.,18.)+benih);c*=1.-.10*smoothstep(.62,.85,serat)*(1.-smoothstep(.3,.9,length(fwidth(bidang_kain*vec2(150.,18.)))));
        c*=mix(vec3(.40,.38,.50),vec3(1.07,1.05,1.),smoothstep(0.,.62,ruang));
        if(worn)c*=.74+.26*mn(bidang_kain*22.);
    }else if(m==20||m==21){
        kasar=.68;
        if(m==21){float d=depan_muka?1.:0.;vec2 s=vec2(uv.x*.93+.5,.495-uv.y*.8);c=muka(c,uv,d);c=mix(c,condition_color(c,s),d);}
        c*=.94+.12*mn(pos.xy*38.+benih);c*=mix(vec3(.66,.52,.50),vec3(1.),smoothstep(0.,.8,ruang));
    }else if(m==22){c=mata(uv);kasar=.25;}
    else if(m==23){
        float helai=sin(uv.x*46.+5.*mn(uv*vec2(9.,3.)));c*=.72+.62*smoothstep(.55,.98,helai);c*=mix(.45,1.1,ruang);kasar=.55;
    }else if(m==25){ // eyelid with lash line
        c=mix(c*vec3(.80,.70,.68),vec3(.012,.008,.008),uv.y>1.1?.45*(1.-smoothstep(1.2,1.26,uv.y)):1.-smoothstep(.10,.16,uv.y));
        c*=1.-.62*wajah3.x*garis(uv.y-.30-.05*cos(uv.x*1.1),.022)*step(uv.y,1.1);
    }else{c*=.86+.22*mn(pos.zy*30.+benih);kasar=.6;}
    if(detached)c=mix(c,vec3(dot(c,vec3(.3,.59,.11))),.3);
    return vec4(c,kasar);
}

// Three painted light steps. The middle step is broken up with pen hatching.
vec3 cahaya(vec3 n,vec3 l,float redam,vec3 lc,float titik){
    float d=dot(n,l),k=d*.5+.5;k*=mix(.35+.65*redam,redam,titik);
    float e=.035;float b=smoothstep(.40-e,.40+e,k)*.44+smoothstep(.62-e,.62+e,k)*.48+smoothstep(.78,.98,k)*.08;
    float ar=smoothstep(.30,.42,k)*(1.-smoothstep(.56,.64,k));
    float h=smoothstep(.10,.42,abs(fract(tinta)-.5)*2.);
    return lc*b*mix(1.,mix(.52,1.,h),ar);
}
