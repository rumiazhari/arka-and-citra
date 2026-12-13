shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, world_vertex_coords, cull_disabled;
uniform vec4 pigment : source_color = vec4(0.6,0.57,0.47,1.0);
uniform vec4 weathered : source_color = vec4(0.27,0.30,0.25,1.0);
uniform float wear : hint_range(0.0,1.0) = 0.35;
uniform float brush_scale = 3.0;
uniform float roughness_value : hint_range(0.0,1.0) = 0.93;
varying vec3 world_pos;
float hash3(vec3 p){
 p=fract(p*0.1031); p+=dot(p,p.yzx+33.33); return fract((p.x+p.y)*p.z);
}
float noise3(vec3 p){
 vec3 i=floor(p), f=fract(p); f=f*f*f*(f*(f*6.0-15.0)+10.0);
 return mix(mix(mix(hash3(i),hash3(i+vec3(1,0,0)),f.x),mix(hash3(i+vec3(0,1,0)),hash3(i+vec3(1,1,0)),f.x),f.y),mix(mix(hash3(i+vec3(0,0,1)),hash3(i+vec3(1,0,1)),f.x),mix(hash3(i+vec3(0,1,1)),hash3(i+vec3(1,1,1)),f.x),f.y),f.z);
}
void vertex(){world_pos=VERTEX;}
void fragment(){
 vec3 p=world_pos*brush_scale;
 vec3 warp=vec3(noise3(p*.68),noise3(p*.73+13.0),noise3(p*.59-8.0))-.5;
 vec3 q=p+warp*.9;
 float broad=noise3(q*.31)*.58+noise3(q*.91)*.29+noise3(q*2.4)*.13;
 float strokes=noise3(vec3(q.x*3.9+q.z*1.1,q.y*7.4,q.z*1.5));
 float flecks=noise3(q*9.0);
 float grain=noise3(q*22.0);
 float patch=smoothstep(.27,.76,broad*.70+strokes*.30);
 vec3 col=mix(pigment.rgb,weathered.rgb,patch*wear);
 col*=.78+strokes*.28+flecks*.10+grain*.07;
 ALBEDO=col*mix(vec3(1.0),COLOR.rgb,0.75); if(!FRONT_FACING){NORMAL=-NORMAL;}
 ROUGHNESS=roughness_value;
 SPECULAR=.13;
}
