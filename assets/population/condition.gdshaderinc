// Shared between portrait and head to keep the dressing on the same cheek.
uniform bool worn;
uniform bool bandage;
uniform bool bruised;
uniform bool underfed;
uniform bool detached;

vec3 condition_color(vec3 color, vec2 uv) {
    if (worn) {
        vec2 p = vec2(abs(uv.x-.5)-.145,uv.y-.495);
        float shadow = 1.-smoothstep(.02,.09,length(p*vec2(.7,1.7)));
        color = mix(color,vec3(dot(color,vec3(.3,.59,.11))),.24)*(1.-.48*shadow);
    }
    if (bruised) {
        vec2 cheek = (uv-vec2(.33,.54))*vec2(1.,1.65);
        float bloom = 1.-smoothstep(.025,.133,length(cheek));
        color *= mix(vec3(1.),vec3(.63,.37,.62),bloom);
    }
    if (underfed) {
        vec2 cheek = vec2(abs(uv.x-.5)-.19,uv.y-.654);
        float hollow = 1.-smoothstep(.012,.106,length(cheek*vec2(1.4,.84)));
        color *= vec3(.95,.98,.91)*(1.-.34*hollow);
    }
    if (detached) {
        float value = dot(color,vec3(.3,.59,.11));
        color = mix(color,vec3(value)*vec3(.86,.96,1.),.54);
    }
    if (bandage) {
        vec2 p = mat2(vec2(.92,.39),vec2(-.39,.92))*(uv-vec2(.68,.577));
        float strip = 1.-smoothstep(.019,.026,max(abs(p.x)-.048,abs(p.y)));
        color = mix(color, mix(vec3(.55,.34,.21),vec3(.88,.74,.55),step(abs(p.x),.032)),strip);
    }
    return color;
}
