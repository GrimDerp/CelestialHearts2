shader_type canvas_item;

// Full-screen CRT overlay: scanlines + chromatic aberration + flicker.
// Applied via a ColorRect on a CanvasLayer with this shader material.
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;

// Exposed for gameplay events (damage/EMP/GM/quests).
uniform float aberration_strength : hint_range(0.0, 0.05) = 0.004;
uniform float sync_tear : hint_range(0.0, 1.0) = 0.0;
uniform float scanline_intensity : hint_range(0.0, 1.0) = 0.22;
uniform float flicker_amount : hint_range(0.0, 1.0) = 0.04;
uniform float vignette_strength : hint_range(0.0, 1.0) = 0.35;
uniform float barrel_curvature : hint_range(0.0, 0.3) = 0.04;
uniform float glitch_frequency : hint_range(0.0, 10.0) = 0.0;
uniform float glitch_intensity : hint_range(0.0, 1.0) = 0.0;

// Phosphor palette (Phosphor Meets Frostbite).
const vec3 PHOSPHOR_CYAN = vec3(0.30, 0.91, 1.0);
const vec3 FLARE_ORANGE = vec3(1.0, 0.42, 0.0);

float hash11(float p) {
	p = fract(p * 0.1031);
	p *= p + 33.33;
	p *= p + p;
	return fract(p);
}

void fragment() {
	vec2 raw_uv = SCREEN_UV;
	vec2 dir = raw_uv - 0.5;

	// Subtle CRT barrel curvature when enabled.
	vec2 uv = raw_uv;
	if (barrel_curvature > 0.0001) {
		float r2 = dot(dir, dir);
		uv = 0.5 + dir * (1.0 + barrel_curvature * r2 * 2.0);
	}

	if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) {
		COLOR = vec4(0.0, 0.0, 0.0, 1.0);
	} else {
		// Deterministic glitch burst pulse driven by frequency + intensity.
		float active_tear = sync_tear;
		float active_aberr = aberration_strength;
		if (glitch_frequency > 0.01 && glitch_intensity > 0.001) {
			float bucket = floor(TIME * glitch_frequency);
			float gate = step(0.55, hash11(bucket * 1.37 + 0.19));
			float burst = gate * glitch_intensity;
			float row_id = floor(uv.y * 28.0 + bucket * 3.1);
			float row_jitter = (hash11(row_id + bucket * 7.7) - 0.5) * 2.0;
			uv.x = clamp(uv.x + row_jitter * burst * 0.04, 0.0, 1.0);
			active_tear = clamp(active_tear + burst * 0.65, 0.0, 1.0);
			active_aberr += burst * 0.018;
		}

		// Subpixel aperture grille: tight scanline banding at virtual res.
		float scan = sin(FRAGCOORD.y * 3.14159) * 0.5 + 0.5;
		scan = mix(1.0, scan, scanline_intensity);

		// Red/cyan neon chromatic split.
		vec3 c;
		c.r = texture(screen_tex, clamp(uv + dir * active_aberr, 0.0, 1.0)).r;
		c.g = texture(screen_tex, clamp(uv - dir * active_aberr * 0.35, 0.0, 1.0)).g;
		c.b = texture(screen_tex, clamp(uv - dir * active_aberr, 0.0, 1.0)).b;

		// Subtle phosphor tint on brights (halation).
		float bright = smoothstep(0.55, 1.0, length(c));
		c = mix(c, c + PHOSPHOR_CYAN * 0.04, bright);

		// Sync tear: horizontal band offset for EMP/damage/glitch events.
		if (active_tear > 0.0) {
			float band = sin(uv.y * 40.0 + TIME * 12.0) * 0.5 + 0.5;
			vec2 torn_uv = uv;
			torn_uv.x = clamp(torn_uv.x + (band - 0.5) * active_tear * 0.03, 0.0, 1.0);
			c = mix(c, texture(screen_tex, torn_uv).rgb, band * active_tear);
		}

		// Flicker: slow phosphor breathing (hash-based, no spatial builtins).
		float flicker = 1.0 + (sin(TIME * 7.3) * 0.6 + sin(TIME * 13.1) * 0.4 - 1.0) * flicker_amount;

		// Vignette: darkened corners.
		float v = 1.0 - smoothstep(0.35, 0.85, length(dir) * (1.0 + vignette_strength));

		COLOR = vec4(c * scan * flicker * mix(1.0, v, vignette_strength), 1.0);
	}
}
