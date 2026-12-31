shader_type canvas_item;

// Tactical Aero-Cyber SDF chamfered glass panel shader.
// Midnight-azure translucent body, subtle scanlines, glowing chamfered border.
uniform vec2 panel_size = vec2(260.0, 120.0);
uniform float chamfer_size : hint_range(2.0, 40.0) = 12.0;
uniform float border_thickness : hint_range(1.0, 6.0) = 1.75;
uniform int border_state : hint_range(0, 2) = 0; // 0=Normal cyan, 1=Preview amber, 2=Alert crimson
uniform float glass_alpha : hint_range(0.1, 0.95) = 0.72;
uniform float scanline_strength : hint_range(0.0, 0.35) = 0.08;

const vec3 BORDER_CYAN = vec3(0.31, 0.82, 0.91);
const vec3 BORDER_AMBER = vec3(0.96, 0.73, 0.44);
const vec3 BORDER_CRIMSON = vec3(1.0, 0.23, 0.36);

const vec3 GLASS_TOP = vec3(0.04, 0.11, 0.22);
const vec3 GLASS_BOT = vec3(0.02, 0.06, 0.13);

// Symmetric chamfered rectangle signed distance field.
float sd_chamfer_box(vec2 p, vec2 b, float c) {
	p = abs(p);
	float k = clamp(c, 0.0, min(b.x, b.y));
	vec2 q = p - b;
	float box_d = max(q.x, q.y);
	float diag_d = (p.x + p.y - (b.x + b.y - k)) * 0.70710678;
	return max(box_d, diag_d);
}

void fragment() {
	vec2 half_size = max(panel_size * 0.5, vec2(4.0));
	vec2 p = (UV - 0.5) * panel_size;

	float d = sd_chamfer_box(p, half_size - vec2(1.0), chamfer_size);

	vec3 accent = BORDER_CYAN;
	if (border_state == 1) {
		accent = BORDER_AMBER;
	} else if (border_state == 2) {
		accent = BORDER_CRIMSON;
	}

	float fill_mask = 1.0 - smoothstep(-0.75, 0.75, d);
	float edge_dist = abs(d + border_thickness * 0.5);
	float border_mask = 1.0 - smoothstep(border_thickness * 0.35, border_thickness * 0.85, edge_dist);
	float inner_glow = exp(-max(0.0, -d) * 0.18) * 0.28 * fill_mask;

	// Midnight-azure vertical gradient with subtle FFX-style top specular sheen.
	vec3 body = mix(GLASS_TOP, GLASS_BOT, UV.y);
	body += vec3(0.18, 0.42, 0.65) * (1.0 - smoothstep(0.0, 0.32, UV.y)) * 0.18;

	// Subtle horizontal scanlines.
	float scan = sin(FRAGCOORD.y * 3.14159) * 0.5 + 0.5;
	body *= mix(1.0, 0.82 + scan * 0.18, scanline_strength);

	vec3 col = body + accent * inner_glow;
	col = mix(col, accent * 1.15, border_mask);

	float alpha = max(fill_mask * glass_alpha, border_mask * 0.96);
	COLOR = vec4(col, alpha * COLOR.a);
}
