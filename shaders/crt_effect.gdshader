shader_type canvas_item;

// Full-screen CRT overlay: scanlines + chromatic aberration + flicker.
// Applied via a ColorRect on a CanvasLayer with this shader material.
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;

// Exposed for gameplay events (damage/EMP).
uniform float aberration_strength : hint_range(0.0, 0.05) = 0.004;
uniform float sync_tear : hint_range(0.0, 1.0) = 0.0;
uniform float scanline_intensity : hint_range(0.0, 1.0) = 0.22;
uniform float flicker_amount : hint_range(0.0, 1.0) = 0.04;
uniform float vignette_strength : hint_range(0.0, 1.0) = 0.35;

// Phosphor palette (Phosphor Meets Frostbite).
const vec3 PHOSPHOR_CYAN = vec3(0.30, 0.91, 1.0);
const vec3 FLARE_ORANGE = vec3(1.0, 0.42, 0.0);

void fragment() {
	vec2 uv = SCREEN_UV;
	vec2 dir = uv - 0.5;

	// Subpixel aperture grille: tight scanline banding at virtual res.
	float scan = sin(FRAGCOORD.y * 3.14159) * 0.5 + 0.5;
	scan = mix(1.0, scan, scanline_intensity);

	// Blue-orange chromatic split: cool shadows, warm highlights.
	vec3 c;
	c.r = texture(screen_tex, uv + dir * aberration_strength).r;
	c.g = texture(screen_tex, uv).g;
	c.b = texture(screen_tex, uv - dir * aberration_strength).b;

	// Subtle phosphor tint on brights (halation).
	float bright = smoothstep(0.55, 1.0, length(c));
	c = mix(c, c + PHOSPHOR_CYAN * 0.04, bright);

	// Sync tear: horizontal band offset for EMP/damage events.
	if (sync_tear > 0.0) {
		float band = sin(uv.y * 40.0 + TIME * 12.0) * 0.5 + 0.5;
		vec2 torn_uv = uv;
		torn_uv.x += (band - 0.5) * sync_tear * 0.03;
		c = mix(c, texture(screen_tex, torn_uv).rgb, band * sync_tear);
	}

	// Flicker: slow phosphor breathing (hash-based, no spatial builtins).
	float flicker = 1.0 + (sin(TIME * 7.3) * 0.6 + sin(TIME * 13.1) * 0.4 - 1.0) * flicker_amount;

	// Vignette: darkened corners.
	float v = 1.0 - smoothstep(0.35, 0.85, length(dir) * (1.0 + vignette_strength));

	COLOR = vec4(c * scan * flicker * mix(1.0, v, vignette_strength), 1.0);
}
