shader_type canvas_item;

// FFX frosted-glass + puffy/beveled wire border + BF3/Cyberpunk glitch panel shader.
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform vec2 panel_size = vec2(280.0, 140.0);
uniform float chamfer_size : hint_range(2.0, 32.0) = 10.0;
uniform float border_thickness : hint_range(1.5, 6.0) = 2.2;
uniform int border_state : hint_range(0, 2) = 0; // 0=cyan, 1=amber, 2=crimson
uniform float glass_alpha : hint_range(0.4, 0.95) = 0.80;
uniform float scanline_strength : hint_range(0.0, 0.25) = 0.05;
uniform float glitch_amount : hint_range(0.0, 1.0) = 0.0;

const vec3 BORDER_CYAN = vec3(0.22, 0.95, 1.0);
const vec3 BORDER_AMBER = vec3(1.0, 0.75, 0.23);
const vec3 BORDER_CRIMSON = vec3(1.0, 0.23, 0.36);
const vec3 GLASS_TINT = vec3(0.04, 0.10, 0.19); // #0A1A30

float hash11(float p) {
	p = fract(p * 0.1031);
	p *= p + 33.33;
	p *= p + p;
	return fract(p);
}

float sd_chamfer_box(vec2 p, vec2 b, float c) {
	p = abs(p);
	float k = clamp(c, 0.0, min(b.x, b.y));
	vec2 q = p - b;
	float box_d = max(q.x, q.y);
	float diag_d = (p.x + p.y - (b.x + b.y - k)) * 0.70710678;
	return max(box_d, diag_d);
}

void fragment() {
	vec2 safe_size = max(panel_size, vec2(8.0));
	vec2 half_size = safe_size * 0.5;
	vec2 p = (UV - 0.5) * safe_size;

	float d = sd_chamfer_box(p, half_size - vec2(1.5), chamfer_size);

	vec3 accent = BORDER_CYAN;
	if (border_state == 1) {
		accent = BORDER_AMBER;
	} else if (border_state == 2) {
		accent = BORDER_CRIMSON;
	}

	// Frosted screen backing with optional BF3/Cyberpunk glitch tear & RGB split.
	vec2 s_uv = SCREEN_UV;
	vec3 frost = textureLod(screen_tex, s_uv, 2.2).rgb;
	if (glitch_amount > 0.001) {
		float bucket = floor(TIME * 14.0);
		float row_id = floor(UV.y * 22.0 + bucket * 1.9);
		float tear = (hash11(row_id + bucket * 7.3) - 0.5) * 0.025 * glitch_amount;
		vec2 t_uv = clamp(s_uv + vec2(tear, 0.0), 0.0, 1.0);
		float split = 0.006 * glitch_amount;
		frost.r = textureLod(screen_tex, clamp(t_uv + vec2(split, 0.0), 0.0, 1.0), 1.6).r;
		frost.g = textureLod(screen_tex, t_uv, 1.6).g;
		frost.b = textureLod(screen_tex, clamp(t_uv - vec2(split, 0.0), 0.0, 1.0), 1.6).b;
	}

	// Translucent FFX azure body + top-edge glossy sheen + subtle scanlines (~5%).
	float fill_mask = 1.0 - smoothstep(-0.75, 0.75, d);
	vec3 body = mix(frost, GLASS_TINT, glass_alpha);
	body += vec3(0.22, 0.45, 0.72) * (1.0 - smoothstep(0.0, 0.28, UV.y)) * 0.14;
	float scan = sin(FRAGCOORD.y * 3.14159) * 0.5 + 0.5;
	body *= mix(1.0, 0.90 + scan * 0.10, scanline_strength);

	// Puffy / beveled wire border: dark outer edge + luminous core + soft inner halo.
	float outer_edge = (1.0 - smoothstep(0.0, 1.6, abs(d - 0.8))) * 0.65;
	float core_mask = 1.0 - smoothstep(border_thickness * 0.25, border_thickness * 0.85, abs(d + border_thickness * 0.5));
	float inner_halo = exp(-max(0.0, -d) * 0.16) * 0.30 * fill_mask;

	vec3 col = body + accent * inner_halo;
	col = mix(col, vec3(0.01, 0.02, 0.05), outer_edge);
	col = mix(col, accent * 1.18, core_mask);

	float alpha = max(fill_mask * 0.90, max(core_mask * 0.98, outer_edge * 0.85));
	COLOR = vec4(col, alpha * COLOR.a);
}
