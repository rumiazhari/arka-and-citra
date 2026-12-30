// Screen reflections and the sky share Godot's specular lobe. Keep the
// normal stable at distance and let fresh impacts break up the close return.
uniform bool vfx = false;
uniform bool vfx_motion = false;

vec2 vfx_rain_ring(vec2 point, float seconds) {
    vec2 cell = floor(point);
    vec2 random = ku_hash2(cell);
    float age = fract(seconds * (.61 + random.x * .43) + random.y);
    vec2 v = fract(point) - (.36 + .28 * random);
    float d = length(v);
    float r = d - age * .32;
    float envelope = (1. - smoothstep(.0, .086, abs(r))) * (1. - age);
    return v / max(.01, d) * sin(r * 98.) * envelope * smoothstep(0., .09, age);
}

vec3 vfx_water(vec3 origin, vec3 normal, float pool, float rain, float seconds, float footprint) {
    float closeup = 1. - smoothstep(.009, .052, footprint);
    vec2 p = origin.xz;
    vec2 drift = vec2(sin(dot(p,vec2(5.3,16.)) + seconds*1.3),
                      sin(dot(p,vec2(-21.,12.)) + seconds*1.75));
    vec2 slope = drift * .004;
    if (rain > .0 && closeup > .01 && vfx_motion) {
        slope += .085 * rain * closeup * (vfx_rain_ring(p*1.62,seconds)
            + .62 * vfx_rain_ring(p.yx*2.43 + 18.7,seconds*1.23).yx);
    }
    return normalize(mix(normal,vec3(slope.x,1.,slope.y),pool*.994));
}
