shader_type spatial;
// Indoor paint box: one material for a whole furnished storey. The vertex
// stream says what each face is made of (UV2.x), its chart is in metres (UV)
// and COLOR carries the pigment.
render_mode world_vertex_coords, cull_back, diffuse_burley, specular_schlick_ggx;
#include "res://assets/kav2-weather.gdshaderinc"

uniform vec4 ka_entry=vec4(0.);
uniform vec4 ka_entry_frame=vec4(0.);
uniform vec3 ka_entry_reach=vec3(0.);
uniform vec4 ka_story=vec4(0.);
uniform vec4 ka_sash_pos[3];
uniform vec4 ka_sash_frame[3];
uniform vec4 ka_sash_limit[3];
uniform float rainfall=0.;
uniform bool vfx=false;
varying vec3 site;
varying vec3 wall_n;
varying flat vec2 bahan;

float acak(vec2 p){return fract(sin(dot(p,vec2(41.3,289.1)))*43758.5453);}
float awan(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
    return mix(mix(acak(i),acak(i+vec2(1.,0.)),f.x),mix(acak(i+vec2(0.,1.)),acak(i+vec2(1.)),f.x),f.y);}
float garis(float x,float w){float d=abs(fract(x+.5)-.5),p=fwidth(x);return (1.-smoothstep(w,w+p*1.4,d))*(1.-smoothstep(.25,.8,p));}
vec3 warna_dua(float id){
    float k=mod(id,6.);
    if(k<1.)return vec3(.92,.80,.52);if(k<2.)return vec3(.93,.90,.82);if(k<3.)return vec3(.10,.17,.33);
    if(k<4.)return vec3(.80,.22,.13);if(k<5.)return vec3(.95,.62,.12);return vec3(.07,.33,.28);
}
void vertex(){site=VERTEX;wall_n=NORMAL;bahan=UV2;}
void fragment(){
    int k=int(bahan.x+.5);
    vec3 c=COLOR.rgb;vec2 q=UV;float dekat=1.-smoothstep(4.,11.,length(VERTEX));
    float kabur=awan(q*2.3+site.xz*.2)*.6+awan(q*7.1)*.4;
    float rough=.72,spec=.35,ao=1.,terang=0.,metal=0.;
    c*=.93+.13*kabur;
    if(k==0){ // painted plaster: brush, damp foot, a few settled hairlines
        float kuas=awan(vec2(q.x*3.,q.y*26.));c*=.97+.05*kuas*dekat;
        float kaki=1.-smoothstep(.0,.55,q.y+.25*awan(vec2(q.x*2.4,2.)));
        c=mix(c,c*vec3(.72,.66,.55),kaki*.42*step(.0,bahan.y));
        float retak=1.-smoothstep(.0,.006,abs(awan(q*1.6)-.5));c*=1.-.16*retak*dekat*step(.60,awan(q*.45));
        rough=.86;spec=.22;
    }else if(k==1){ // timber
        float s=awan(vec2(q.x*1.7,q.y*34.))+.5*awan(vec2(q.x*5.,q.y*90.));
        c*=.80+.27*s;c*=1.-.18*garis(q.y*9.+.6*awan(q*vec2(1.3,5.)),.045)*dekat;rough=.52;spec=.42;
    }else if(k==2){ // plain cloth
        c*=.92+.12*sin(q.x*900.)*sin(q.y*900.)*dekat;c*=.92+.12*awan(q*13.);rough=.96;spec=.12;
    }else if(k==3){metal=.55;rough=.34;spec=.6;c*=.93+.10*awan(vec2(q.x*4.,q.y*50.));
    }else if(k==4){rough=.13;spec=.6;c*=.98;
    }else if(k==5||k==11){ // laid tiles, sized by UV2.y
        float s=max(.05,bahan.y);vec2 g=q/s;vec2 sel=floor(g);float h=acak(sel);
        c*=.93+.12*h;
        if(k==11){vec2 p=abs(fract(g)-.5);vec2 a=vec2(max(p.x,p.y),min(p.x,p.y));
            float bunga=smoothstep(.02,.0,abs(length(p-vec2(.5))-.30)-.035)+smoothstep(.02,.0,a.x+a.y*.6-.17);
            float belah=smoothstep(.01,.0,abs(p.x+p.y-.44)-.012);
            c=mix(c,vec3(.90,.84,.70),clamp(bunga,0.,1.)*.86);c=mix(c,vec3(.16,.10,.09),belah*.75);}
        else c*=.97+.07*awan(g*5.+h*17.);
        float nat=max(garis(g.x,.0045/s),garis(g.y,.0045/s));
        c=mix(c,mix(vec3(.62,.60,.55),c*.5,.45),nat*.8);rough=mix(.20,.8,nat);spec=.52;
    }else if(k==6){rough=.38;spec=.45;
    }else if(k==7){ // pandan mat
        vec2 g=q/.022;float pola=step(.5,fract(floor(g.x)*.5+floor(g.y)*.5));
        float jalur=step(.62,fract(q.y/.30));c=mix(c,warna_dua(bahan.y),jalur*step(.35,fract(q.x/.11+floor(q.y/.03)*.5)));
        c*=.82+.24*pola*dekat+.12*(1.-dekat);rough=.88;spec=.2;
    }else if(k==8){ // batik and printed cloth
        vec3 d=warna_dua(bahan.y);float m=mod(floor(bahan.y/6.),4.);float a=0.;
        if(m<1.){vec2 p=q/.16;p.x+=step(1.,mod(floor(p.y),2.))*.5;vec2 f=fract(p)-.5;float th=atan(f.y,f.x);a=smoothstep(.03,-.02,length(f)-.23-.10*cos(th*5.));a-=smoothstep(.02,-.02,length(f)-.08);}
        else if(m<2.){vec2 p=vec2(q.x+q.y,q.x-q.y)/.10;a=smoothstep(.10,.02,abs(sin(p.x*3.14159)+.55*sin(p.y*6.2831))-.32);}
        else if(m<3.){vec2 p=abs(fract(q/.14)-.5);a=max(step(p.x,.10),step(p.y,.10))*.6+step(p.x,.10)*step(p.y,.10)*.35;}
        else{vec2 p=q/.09;a=step(.5,fract(p.x))*.85;a*=step(.18,fract(p.y*.4));}
        c=mix(c,d,clamp(a,0.,1.)*.9);c*=.92+.12*awan(q*11.);rough=.95;spec=.12;
    }else if(k==9){ // lit screen: soft picture made of large shapes
        vec2 p=q*3.4;float f=awan(p+vec2(TIME*.22,0.));vec3 g=mix(vec3(.10,.28,.60),vec3(.95,.62,.25),smoothstep(.35,.7,f));
        g=mix(g,vec3(.12,.42,.22),smoothstep(.5,.2,fract(q.y*2.1)+.3*awan(p*2.)));c=g;terang=.75;rough=.2;
    }else if(k==10){rough=.06;spec=.7;c*=.8+.35*smoothstep(.45,.55,fract((q.x+q.y)*1.4+.2));
    }else if(k==12){ // machine-woven rug
        vec3 d=warna_dua(bahan.y);vec2 f=abs(fract(q/.26)-.5);float a=step(abs(f.x+f.y-.32),.045)+step(length(f),.09);
        c=mix(c,d,clamp(a,0.,1.)*.85);c*=.86+.2*awan(q*60.);rough=.98;spec=.08;
    }else if(k==13){c*=.94+.07*sin(q.x*420.)*dekat;c*=1.-.35*garis(q.y/.30,.012);rough=.9;spec=.15;
    }else if(k==15){c*=.75+.4*awan(q*18.);rough=.55;spec=.35;
    }else if(k==16){ // printed packet
        float a=step(.55,fract(q.y/.11+.2));c=mix(c,warna_dua(bahan.y),a*.9);c=mix(c,vec3(.96),step(.86,fract(q.y/.11+.2)));rough=.32;spec=.45;
    }else if(k==17){terang=1.6;c=COLOR.rgb;}
    if(k!=9&&k!=17){float abu=dot(c,vec3(.30,.55,.15));c=mix(vec3(abu),c,.84)*.93+.016;}
    // Contact shade where wall, floor and goods meet.
    float up=wall_n.y;
    ALBEDO=c;ROUGHNESS=rough;SPECULAR=spec;METALLIC=metal*.5;
    if(vfx && k==3){
        float grain=awan(q*vec2(5.,145.));
        METALLIC=.76;ROUGHNESS=.16+.15*grain;SPECULAR=.57;
        ALBEDO=c*(.91+.13*grain);
    }else if(vfx && k==10){
        // Glassware and dormant mirror backing. Replace the painted diagonal
        // stripes with a real view-dependent specular response.
        ALBEDO=COLOR.rgb*vec3(.30,.37,.42);
        SPECULAR=.81;METALLIC=.32;ROUGHNESS=.055+.08*kabur;
        CLEARCOAT=.72;CLEARCOAT_ROUGHNESS=.045;
    }
    vec3 n=normalize(wall_n);
    vec3 glow=c*mix(vec3(.030,.026,.022),vec3(.045,.050,.058),.5+.5*up);
    if(ka_entry.w>.005){
        float aperture=ka_entrance_view(site-ka_entry.xyz,ka_entry_frame,ka_entry_reach);
        float facing=clamp(.54+.48*dot(n,-vec3(ka_entry_frame.x,0.,ka_entry_frame.y))+.22*n.y,0.,1.);
        glow+=c*vec3(.31,.38,.46)*aperture*ka_entry.w*facing;
    }
    if(ka_story.w>.002&&ka_story.z>.5){
        float lt=floor((site.y-ka_story.x+.012)/max(.1,ka_story.y));
        if(lt>=0.&&lt<ka_story.z){int f=int(lt);vec4 o=ka_sash_pos[f],j=ka_sash_frame[f];
            if(o.w>.003){float l=ka_window_diffuse(site-o.xyz,j,ka_sash_limit[f].xyz);
                float faces=clamp(.48+.42*dot(n,-vec3(j.x,0.,j.y))+.28*max(0.,n.y),0.,1.);
                glow+=c*vec3(.28,.36,.42)*l*o.w*ka_story.w*faces;}}
    }
    EMISSION=glow+c*terang;
}
