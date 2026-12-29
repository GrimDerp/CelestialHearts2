shader_type spatial;
render_mode diffuse_toon, specular_disabled;

// Shared lightweight reactive shader for MultiMesh crystal anomalies & ground micro-scatter.
// Zero lights/shadows required; reacts live to player_world_pos, rydia_cycle_frame, and rydia_reactivity.
global uniform vec3 player_world_pos;
global uniform int rydia_cycle_frame;
global uniform float rydia_reactivity;

uniform bool use_vertex_color = true;
uniform vec4 base_color : source_color = vec4(0.31, 0.82, 0.91, 1.0);
uniform vec4 awaken_color : source_color = vec4(0.96, 0.73, 0.44, 1.0);
uniform float wake_radius = 10.0;
uniform float breathe_amplitude = 0.35;
uniform float emissive_base = 0.25;
uniform float emissive_boost = 1.6;

varying float v_prox;
varying vec3 v_wld_pos;
varying vec4 v_col;

float bayer2(vec2 p) {
	return mod(p.y + 2.0 * p.x, 4.0);
}

float bayer4(vec2 p) {
	vec2 q = floor(p);
	return (bayer2(floor(q / 2.0)) * 4.0 + bayer2(mod(q, 2.0))) / 16.0;
}

void vertex() {
	vec3 inst_wld = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float react = max(rydia_reactivity, 0.0);
	float prox = 0.0;

	if (wake_radius > 0.001 && react > 0.001) {
		float pd = distance(inst_wld, player_world_pos);
		prox = 1.0 - smoothstep(wake_radius * 0.2, wake_radius, pd);
		float phase = float(rydia_cycle_frame) * 0.78539816 + (inst_wld.x * 0.45 + inst_wld.z * 0.35);
		float lift = (0.4 + 0.6 * sin(phase)) * prox * breathe_amplitude * react;
		VERTEX.y += lift;
		inst_wld = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	}

	v_prox = prox;
	v_wld_pos = inst_wld;
	v_col = use_vertex_color ? COLOR : base_color;
}

void fragment() {
	float react = max(rydia_reactivity, 0.0);
	float trigger = clamp(v_prox * react, 0.0, 1.0);

	// Cycle acceleration: pulse faster as the player gets closer.
	int accel = int(floor(v_prox * react * 3.0));
	int frame = (rydia_cycle_frame + accel) % 8;
	float pulse = 0.5 + 0.5 * sin(float(frame) * 0.78539816);

	// 4x4 ordered Bayer dither swap toward awaken_color on approach.
	vec2 px = floor(v_wld_pos.xz * 6.0 + vec2(v_wld_pos.y * 4.0));
	float dither = step(bayer4(px), trigger * (0.65 + 0.35 * pulse));

	vec3 col = mix(v_col.rgb, mix(v_col.rgb * 1.25, awaken_color.rgb, 0.65), dither);
	ALBEDO = col;
	EMISSION = col * mix(emissive_base, emissive_boost * (0.7 + 0.3 * pulse), trigger);
}
