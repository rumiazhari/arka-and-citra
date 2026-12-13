// Shared between portrait and head to keep the dressing on the same cheek.
vec3 condition_color(vec3 color, vec2 uv, bool tired, bool injured) {
    if (tired) {
        vec2 p = vec2(abs(uv.x-.5)-.145,uv.y-.495);
        float shadow = 1.-smoothstep(.02,.09,length(p*vec2(.7,1.7)));
        color = mix(color,vec3(dot(color,vec3(.3,.59,.11))),.24)*(1.-.48*shadow);
    }
    if (injured) {
        vec2 p = mat2(vec2(.92,.39),vec2(-.39,.92))*(uv-vec2(.68,.577));
        float strip = 1.-smoothstep(.019,.026,max(abs(p.x)-.048,abs(p.y)));
        color = mix(color, mix(vec3(.55,.34,.21),vec3(.88,.74,.55),step(abs(p.x),.032)),strip);
    }
    return color;
}
