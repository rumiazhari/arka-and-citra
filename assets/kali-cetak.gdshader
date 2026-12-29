shader_type spatial;
// Print, paint, plastic, washing and wire. One material for the whole street
// front; the vertex stream says what each face is:
//   COLOR.r kind*16/255  COLOR.g age 0..1  COLOR.b seed  COLOR.a sway weight
//   UV atlas chart (solids: red, green)   UV2 0..1 on the sheet (solids: blue, glow)
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform sampler2D cetak : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec4 breeze;
uniform float hidup=0.;
instance uniform float nyala=1.;
varying flat vec4 jenis;
varying vec3 arah;

float acak(vec2 p){return fract(sin(dot(p,vec2(41.3,289.1)))*43758.5453);}
float awan(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
    return mix(mix(acak(i),acak(i+vec2(1.,0.)),f.x),mix(acak(i+vec2(0.,1.)),acak(i+vec2(1.)),f.x),f.y);}
float serat(vec2 p){return awan(p)*.55+awan(p*2.7+3.1)*.3+awan(p*7.3)*.15;}

void vertex(){
    jenis=COLOR;arah=NORMAL;
    if(COLOR.a>.004){
        float g=(.35+breeze.y)*hidup;float t=breeze.x;
        float w=sin(t*2.3+VERTEX.x*1.3+VERTEX.z*.9)+.5*sin(t*4.7+VERTEX.y*3.1+VERTEX.x*2.);
        VERTEX+=(NORMAL*w*.5+vec3(.4,0.,.25))*COLOR.a*.16*g;
    }
}
void fragment(){
    int k=int(jenis.r*255./16.+.5);float usia=jenis.g,s=jenis.b*61.;
    vec3 c;float rough=.8,spec=.3,metal=0.,terang=0.,lolos=0.;vec2 q=UV2;
    float dekat=1.-smoothstep(5.,14.,length(VERTEX));
    if(k==7||k==8){c=vec3(UV,UV2.x);if(k==7){float kedip=s>54.?step(.25,fract(sin(floor(TIME*11.)+s)*431.))*.85+.15:1.;terang=UV2.y*4.*nyala*kedip;c*=mix(.42,1.,nyala);rough=.25;spec=.55;}
        else{rough=.45;lolos=UV2.y;}}
    else if(k==6){ // woven wire, UV2 in metres
        vec2 g=vec2(q.x+q.y,q.x-q.y)/.052;vec2 d=abs(fract(g)-.5);vec2 p=fwidth(g);
        float tebal=.045;vec2 a=1.-smoothstep(vec2(tebal),vec2(tebal)+p*.9,.5-d);
        float m=max(a.x,a.y);float jauh=smoothstep(.35,.9,max(p.x,p.y));
        m=mix(m,step(acak(floor(FRAGCOORD.xy)),.20),jauh);if(m<.42)discard;
        c=mix(vec3(.50,.51,.50),vec3(.36,.19,.10),smoothstep(.45,.7,awan(q*5.+s))*(.4+usia));metal=.5;rough=.5;
    }else{
        vec4 t=texture(cetak,UV);c=t.rgb;if(t.a<.5)discard;
        vec2 px=UV*vec2(4096.,4608.);float n=serat(px*.021+s);
        // Light breaks down yellow and magenta dyes well before cyan.
        float pudar=usia*(k==5?.35:k==3?.25:.8);
        vec3 serap=1.-c;serap*=1.-pudar*vec3(.20,.42,.55);c=1.-serap;
        float alir=awan(vec2(px.x*.11+s,px.y*.006))*smoothstep(.0,.6,1.-q.y);
        if(k==0){ // paper: rain lifts it from the edges, hands pull it off in strips
            float tepi=min(min(q.x,1.-q.x),min(q.y,1.-q.y));
            float sisa=tepi*1.35+n*.95+.18*awan(vec2(px.x*.045+s,px.y*.011));
            float batas=usia*1.02-.06;if(sisa<batas)discard;
            float inti=1.-smoothstep(.0,.055,sisa-batas);c=mix(c,vec3(.90,.88,.82),inti*step(.12,usia)*.9);
            c*=.90+.14*awan(px*.35)*dekat;c*=1.-.30*smoothstep(.35,.8,alir)*usia;
            float lipat=awan(px*vec2(.05,.02)+9.);c*=.93+.12*lipat;rough=.93;spec=.12;lolos=.25;
            if(!FRONT_FACING)c=vec3(.84,.81,.73)*(.9+.12*n);
        }else if(k==1){ // printed vinyl
            c*=.84;            c*=.92+.12*n;c*=1.-.28*smoothstep(.45,.85,alir)*(.3+usia);rough=.42;spec=.4;lolos=.35;
            float retak=1.-smoothstep(.0,.012,abs(awan(px*.03+s)-.5));c=mix(c,vec3(.86,.84,.78),retak*usia*.55*dekat);
            if(!FRONT_FACING)c=mix(vec3(.80,.79,.74),c,.22);
        }else if(k==2){ // enamel over sheet iron
            float tepi=min(min(q.x,1.-q.x)*3.,min(q.y,1.-q.y));
            float karat=smoothstep(.34,.10,tepi*1.5+n*.55-usia*.22);
            c=mix(c,mix(vec3(.33,.14,.06),vec3(.17,.09,.05),n),karat*.92);
            float leleh=smoothstep(.62,.9,awan(vec2(px.x*.16+s,px.y*.008)))*usia;c=mix(c,c*vec3(.72,.50,.34),leleh*.7);
            c*=.94+.10*n;rough=mix(.30,.85,karat);spec=.5;
            if(!FRONT_FACING)c=vec3(.42,.40,.37)*(.8+.3*n);
        }else if(k==3){ // light box
            float tabung=.78+.30*exp(-pow((fract(q.y*2.)-.5)*3.,2.));c*=1.-.30*usia*smoothstep(.4,.8,n);
            terang=.55*tabung*nyala;rough=.22;spec=.5;
        }else if(k==4){float aus=n+.3*awan(px*.4);if(aus<usia*.75)discard;c*=.86+.2*n;rough=.9;spec=.1;
        }else{ // washing
            c*=.93+.10*awan(px*.6)*dekat+.05*n;rough=.95;spec=.10;lolos=.45;
            if(!FRONT_FACING)c*=.86;
        }
    }
    if(k!=7&&k!=3){float abu=dot(c,vec3(.30,.55,.15));c=mix(vec3(abu),c,.93)*.90;}
    ALBEDO=c;ROUGHNESS=rough;SPECULAR=spec;METALLIC=metal;BACKLIGHT=c*lolos;
    vec3 langit=mix(vec3(.026,.023,.021),vec3(.045,.064,.092),.5+.5*normalize(arah).y);
    EMISSION=c*terang+langit*sqrt(max(c,vec3(0.)));
}
