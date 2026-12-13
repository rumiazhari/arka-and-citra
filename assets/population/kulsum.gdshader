shader_type spatial;
render_mode cull_disabled, diffuse_burley;
vec2 seed(vec2 cell) {
    vec3 h = fract(cell.xyx * vec3(.1031, .11369, .13787));
    h += dot(h, h.yzx + 19.19);
    return fract((h.xx + h.yz) * h.zy);
}


// One tapered, split-bristle dab per staggered cell. Signed pigment
// lets adjacent marks lift the ground or deposit a darker scumble.
float dab(vec2 p) {
    p.x += seed(vec2(floor(p.y), 7.)).y;
    vec2 s = seed(floor(p));
    vec2 q = fract(p) * 2. - 1.;
    float v = q.y + (s.x-.5) * (.68*q.x + .32);
    float tooth = seed(vec2(floor(v*6.), s.y)).x;
    float cut = abs(v) + .28*q.x*q.x + .14*q.x + .19*tooth;
    float mask = (1.-smoothstep(.45,.78,cut)) * (1.-smoothstep(.68,1.,abs(q.x)));
    return mask * (s.y*2.-1.) * (.6+.6*tooth);
}

// Tapered, paired light and shadow marks on the facial planes, in thousandths of height.
float crease(float offset, float along, float width) {
    float v = offset / width;
    return (exp(-v*v) - .54*exp(-pow(abs(v+1.7),2.0))) * (1.-smoothstep(.38,1.,abs(along)));
}

float age(vec2 p) {
    float x = abs(p.x);
    float y = p.y;
    float e = x - 19.;
    float tilt = .022*p.x;
    float ink = .32*crease(y-5.3+.044*e*e-tilt,e/10.,.63);
    ink += .31*crease(y+4.2-.029*e*e-tilt,e/11.,.76);
    ink += .18*crease(y+6.9-.021*e*e-tilt,(e-1.)/10.,.52);
    ink += .21*crease(y+1.8+.32*(x-29.),(x-30.)/6.,.52);
    ink += .2*crease(y-19.-.006*x*x-.38*sin(.36*p.x),p.x/24.,.63);
    ink += .16*crease(y-22.-.005*x*x-.43*sin(.43*p.x),p.x/19.,.47);
    ink += .23*crease(x-2.-.17*(y-10.),(y-12.)/7.,.66);
    ink += .25*crease(x-16.+.39*(y+34.)+.009*(y+34.)*(y+34.),(y+35.)/14.,.96);
    return ink;
}

void fragment() {
    vec3 dye=pow(COLOR.rgb,vec3(2.15));
    vec2 p=UV;
    float scale=1.65;
    vec2 lay=vec2(p.x-.28*p.y,p.y+.24*p.x+.003*sin(64.*p.x+19.*p.y))*scale;
    float pixel=length(fwidth(p));
    float paint=dab(lay*vec2(48.,164.))*.23*(1.-smoothstep(.001,.006,pixel*scale));
    paint+=dab(vec2(lay.x+.84*lay.y,lay.y-.84*lay.x)*vec2(121.,370.))*.29*
        (1.-smoothstep(.0005,.003,pixel*scale));
    if (COLOR.a>.01 && pixel<.002) {
        vec2 face=(UV-vec2(0.,.935))*1000.;
        float ink=age(face)*COLOR.a*(1.-smoothstep(.0006,.002,pixel));
        dye*=1.-ink;
    }
    paint*=1.-.38*COLOR.a;
    ALBEDO=dye*(1.+paint*vec3(.86,1.,1.16));
    ROUGHNESS=.88;
    SPECULAR=.17;
}
