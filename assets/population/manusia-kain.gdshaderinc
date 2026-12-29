// GPU twin of src/Population/Kain.cs. Keep both in step.
uniform vec4 kaki[8];
uniform vec4 lapis[8];
const float KN_PI=3.14159265;
float kn_s(float a,float b,float x){x=clamp((x-a)/(b-a),0.,1.);return x*x*(3.-2.*x);}
vec3 kn_leg(vec3 h,vec3 k,vec3 a,float s){
    float t=(s-.5)/.06;
    if(abs(t)>=1.)return s<.5?mix(h,k,s*2.):mix(k,a,s*2.-1.);
    float u=t*.5+.5;return mix(h,k,.88)*((1.-u)*(1.-u))+k*(2.*u*(1.-u))+mix(k,a,.12)*(u*u);
}
float kn_se(float x,float n){return sign(x)*pow(abs(x)+1e-6,2./n);}
float kn_lipat(vec4 c,float q){
    float t=q+.010*sin(4.*KN_PI*q)*sin(c.z),g=abs(sin(KN_PI*c.y*t));
    return sqrt(g)*sqrt(sqrt(g))*(.74+.26*sin(6.*KN_PI*q+c.z));
}
float kn_wiru(float q){return kn_s(-.10,.050,q)*(1.-kn_s(.050,.062,q));}
// Point of layer l; keluar.x = depth of its folds here, keluar.y = hull girth.
vec3 kn_titik(int l,float a,float s,float angin,out vec2 keluar){
    float h=kaki[3].w,q=a/(2.*KN_PI)-round(a/(2.*KN_PI)),sn=sin(a),cs=cos(a);
    vec4 w=lapis[l*4],r=lapis[l*4+1],c=lapis[l*4+2],m=lapis[l*4+3];
    vec3 X=kaki[6].xyz,Y=kaki[7].xyz,turun=-Y,ayun=vec3(kaki[0].w,kaki[1].w,kaki[2].w);
    vec3 h0=kaki[0].xyz,h1=kaki[1].xyz,k0=kaki[2].xyz,k1=kaki[3].xyz,a0=kaki[4].xyz,a1=kaki[5].xyz;
    vec3 c0=kn_leg(h0,k0,a0,s),c1=kn_leg(h1,k1,a1,s);
    vec3 t1=normalize(k0-h0+k1-h1),t2=normalize(a0-k0+a1-k1);
    vec3 t=normalize(mix(mix(turun,t1,kn_s(0.,.14,s)),t2,kn_s(.40,.60,s)));
    vec3 x=normalize(X-t*dot(X,t)),f=cross(t,x),e=c1-c0;
    float dx=max(dot(e,x),1e-4*h),df=dot(e,f),L=sqrt(dx*dx+df*df);vec3 d=(x*dx+f*df)/L,n=(f*dx-x*df)/L;
    float rho=(mix(mix(r.x,r.y,kn_s(0.,.5,s)),r.z,kn_s(.45,1.,s))+.0020)*h,P=2.*KN_PI*rho+2.*L,sg=q<0.?-1.:1.,p=abs(q)*P;
    float along=min(p,L*.5)-clamp(p-L*.5-KN_PI*rho,0.,L*.5),th=clamp((p-L*.5)/rho,0.,KN_PI);
    vec3 u=n*cos(th)+d*(sg*sin(th));
    float miring=(1./clamp(dot(normalize(k0-h0),t1),.7,1.)-1.)*(1.-kn_s(.40,.62,s));
    vec3 o=u*rho,hull=(c0+c1)*.5+d*(sg*along)+o+f*(dot(o,f)*miring);
    vec3 ring=(c0+c1)*.5+(x*(w.x*kn_se(sn,w.w))+f*(w.y*kn_se(cs,w.w)+w.z))*h;
    float lipat=max(0.,cs)*clamp(1.-dot(t1,turun),0.,1.)*h;ring+=Y*(lipat*r.w*1.15)-f*(lipat*.042);
    vec3 v=mix(ring,hull,kn_s(0.,.14,s));
    v+=u*(max(0.,dot(ring-hull,u))*kn_s(0.,.14,s)*(1.-kn_s(.16,.62,s))*(1.-kn_s(.10,.45,1.-dot(t1,turun))));
    float C=mix(m.z,m.w,s)*h,dalam=min(c.x*h,2.*P/(KN_PI*c.y)*sqrt(max(0.,C/P-1.)))*kn_s(m.x,m.y,s);
    v+=u*(dalam*kn_lipat(c,q)+c.w*h*kn_wiru(q)*kn_s(.02,.14,s)+(max(0.,dot(ayun,u))+angin)*s*s);
    float duduk=kn_s(.55,.95,1.-dot(t1,turun))*(1.-kn_s(.45,.6,s))*kn_s(.02,.12,s),tinggi=dot(v-(c0+c1)*.5,Y),muat=r.w*h;
    keluar=vec2(dalam/h,P);
    return v+Y*((clamp(tinggi,-muat,muat)-tinggi)*duduk);
}
