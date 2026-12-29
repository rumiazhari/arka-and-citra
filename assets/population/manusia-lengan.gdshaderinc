// GPU twin of Figure.Sampir (src/Population/Figure.Kepala.cs). Keep both in step.
// Cloth over the shoulders leaves the volume of an upper arm along its own
// normal, so a moving arm lifts the hijab instead of cutting it.
uniform vec4 lengan[8]; // shoulder and elbow, then elbow and wrist, of each arm; sleeve radius
vec3 sampir(vec3 p,vec3 u){
    for(int i=0;i<4;i++){
        vec3 a=lengan[i*2].xyz,b=lengan[i*2+1].xyz;float r=lengan[i*2].w;if(r<=0.)continue;
        // Upper arms push along the normal; forearms (i>1) gather the cloth on top.
        bool bawah=i>1;vec3 m=bawah?normalize(u*.35+vec3(0.,1.,0.)):u;
        float l=length(b-a);vec3 n=(b-a)/l,v=p-a,up=m-n*dot(m,n),pp=v-n*dot(v,n);
        float A=dot(up,up);if(A<.04)continue;
        float atasnya=max(0.,.07*l-dot(v,n)),R=r;r=sqrt(max(0.,r*r-atasnya*atasnya));if(r<.15*R)continue; // the end is a dome
        float t0=-dot(pp,up)/A;vec3 e=pp+up*t0;float d=length(e),x=sqrt(max(0.,r*r-d*d)/A),t=t0+x;
        float s=dot(v+m*t,n)/l,w=(1.-smoothstep(r,1.35*r,d))*smoothstep(.15*R,.45*R,r)*(1.-smoothstep(1.15,1.45,s));
        w*=bawah?smoothstep(.10,.35,A)*(1.-smoothstep(2.4*r,3.4*r,t0-x)):smoothstep(-.70,-.35,u.y);
        p+=m*(clamp(t,0.,(bawah?5.:2.6)*r)*w);
    }
    return p;
}
