shader_type spatial;
// The ring wall beyond the streamed streets. Every vertex slides along its own
// view ray to just past them, which keeps its place on screen exactly.
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled, world_vertex_coords;
uniform vec4 kabut : source_color = vec4(0.62, 0.57, 0.48, 1.0);
const float DEKAT = 101.0;
varying float jarak;
varying float tinggi;
void vertex(){
	vec3 ray = VERTEX - CAMERA_POSITION_WORLD;
	jarak = length(ray);
	tinggi = VERTEX.y;
	if(jarak > DEKAT) VERTEX = CAMERA_POSITION_WORLD + ray / jarak * (DEKAT + (jarak - DEKAT) * 0.018);
}
void fragment(){
	// The modelled wall stands inside this range.
	if(jarak < DEKAT - 4.0) discard;
	float veil = 0.74 + 0.14 * smoothstep(100.0, 800.0, jarak);
	// Ground haze is thicker than the air at the crest.
	veil = mix(1.0, veil, smoothstep(-9.0, 8.0, tinggi));
	ALBEDO = mix(vec3(0.20, 0.21, 0.21), kabut.rgb, veil);
}
