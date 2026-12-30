shader_type spatial;

// Palette texture: 4x4 RGBA
// row 0 = grass caps / primary ground
// row 1 = rock/cliff trims
// row 2 = accents (flowers, runes, pebbles, crystals)
// row 3 = dark dither variants (shadows, crevices, mortar)
uniform sampler2D palette_tex : hint_default_white, filter_nearest, repeat_disable;
// Companion 4x4 RGBA8 Material Properties LUT: R=Roughness, G=Emissiveness, B=Reflectivity, A=BumpHeight
uniform sampler2D material_lut : hint_default_white, filter_nearest, repeat_disable;

// Per-instance column offset (0..3)
instance uniform float palette_shift = 0.0;

// Driven by PainterAdeptRydia from seed + AetherWeave/Tracery tags
uniform int pattern_style = 0;      // 0 = Tufts, 1 = Cracked Earth, 2 = Ruin Bricks, 3 = Wind Ripples
uniform int cliff_style = 0;        // 0 = Horizontal Strata, 1 = Diagonal Facets, 2 = Basalt Columns
uniform float macro_scale = 0.08;   // Size of large patches (moss vs grass, strata frequency)
uniform float accent_density = 0.90;// Higher = sparser row-2 accents (0.75..0.96)
uniform float emissive_boost = 0.18;// Base glow; bump up for Aether/Ignis zones
uniform bool accent_glows = false;  // Makes row-2 accents pop like runes/lava
uniform vec2 seed_offset = vec2(0.0);

// Optional StarShipAI dual-evolution sync uniforms (defaults leave terrain unchanged)
uniform float evolution_t : hint_range(0.0, 2.0) = 0.0;
uniform vec4 flux_accent : source_color = vec4(0.31, 0.82, 0.91, 1.0);
uniform float rim_emission_strength : hint_range(0.0, 3.0) = 1.25;

const float TEXELS_PER_METER = 32.0;

varying vec3 wp;
varying vec3 wn;

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// World-space normal so rotated chunks and cave pockets orient cliffs properly
	wn = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
		mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x),
		f.y
	);
}

// 4x4 Bayer ordered-dither matrix (0.0 .. 0.9375)
float bayer2(vec2 p) {
	return mod(p.y + 2.0 * p.x, 4.0);
}

float bayer4(vec2 p) {
	p = floor(p);
	return (bayer2(floor(p / 2.0)) * 4.0 + bayer2(mod(p, 2.0))) / 16.0;
}

void fragment() {
	// Snap world coordinates to exact 32x32 texel grid
	vec3 texel_pos = floor(wp * TEXELS_PER_METER);
	vec3 a = abs(wn);
	float is_cliff = step(a.y, max(a.x, a.z));

	float base_col = floor(mod(palette_shift, 4.0) + 0.5);
	float row = 0.0;
	float detail_mask = 0.5; // Drives Bayer dither between base_col and dark/light variants
	bool use_dark_row = false;

	if (is_cliff > 0.5) {
		// --- CLIFF / STEEP WALL (Row 1 + Row 3 crevices) ---
		row = 1.0;
		// Triplanar projection onto dominant wall axis so vertical pixels never stretch
		vec2 wall_px = (a.x > a.z ? texel_pos.zy : texel_pos.xy) + seed_offset;

		if (cliff_style == 0) {
			// Horizontal sedimentary strata bands
			float band = sin(wall_px.y * 0.28 + vnoise(wall_px * 0.05) * 4.5) * 0.5 + 0.5;
			detail_mask = band;
			if (band < 0.22) use_dark_row = true;
		} else if (cliff_style == 1) {
			// Jagged diagonal rock facets
			detail_mask = vnoise(vec2(wall_px.x * 0.07 + wall_px.y * 0.05, wall_px.y * 0.11));
			if (detail_mask < 0.25) use_dark_row = true;
		} else {
			// Columnar basalt vertical ribs
			float rib = abs(fract(wall_px.x * 0.0625 + vnoise(wall_px * 0.04) * 0.35) - 0.5) * 2.0;
			detail_mask = rib;
			if (rib < 0.2) use_dark_row = true;
		}
	} else {
		// --- GROUND / TOP SURFACE (Row 0 + Row 2 accents + Row 3 dark dither) ---
		row = 0.0;
		vec2 px = texel_pos.xz + seed_offset;
		float macro = vnoise(px * macro_scale);

		if (pattern_style == 0) {
			// Organic pixel grass tufts & clumped patches
			float tuft = vnoise(px * 0.35);
			detail_mask = mix(macro, tuft, 0.5);
			if (detail_mask < 0.26) use_dark_row = true;
		} else if (pattern_style == 1) {
			// Cracked dry earth / Voronoi-style seams
			float ridge = abs(vnoise(px * 0.16) - 0.5) * 2.0;
			detail_mask = smoothstep(0.06, 0.32, ridge) * 0.75 + macro * 0.25;
			if (ridge < 0.09) use_dark_row = true; // Deep dark cracks in row 3
		} else if (pattern_style == 2) {
			// Ancient ruin flagstones (16x8 texel blocks with 1-texel mortar)
			vec2 tile_id = floor(px / vec2(16.0, 8.0));
			// Offset every other row like real brickwork
			float row_offset = mod(tile_id.y, 2.0) * 8.0;
			vec2 brick_px = vec2(px.x + row_offset, px.y);
			tile_id = floor(brick_px / vec2(16.0, 8.0));
			vec2 local = mod(brick_px, vec2(16.0, 8.0));

			float is_mortar = 1.0 - (step(1.0, local.x) * step(1.0, local.y));
			detail_mask = hash21(tile_id) * 0.7 + 0.2;
			if (is_mortar > 0.5) use_dark_row = true; // Mortar lines use row 3
		} else {
			// Wind-swept sand / water ripples
			float ripple = sin(px.x * 0.22 + vnoise(px * 0.06) * 5.0) * 0.5 + 0.5;
			detail_mask = mix(macro, ripple, 0.65);
			if (detail_mask < 0.24) use_dark_row = true;
		}

		// Scattered 1x1 or 2x2 pixel accents (Row 2: flowers, pebbles, runes)
		float scatter = hash21(floor(px * 0.5));
		if (scatter > accent_density) {
			row = 2.0;
			use_dark_row = false;
			detail_mask = fract(scatter * 19.0);
		}
	}

	// Route deep shadows/crevices/mortar into Row 3 (dark dither variants)
	if (use_dark_row) {
		row = 3.0;
	}

	// Ordered Bayer dither using continuous detail_mask (not fixed 0.5!)
	vec2 bayer_px = texel_pos.xz + vec2(texel_pos.y);
	float dither_step = step(detail_mask, bayer4(bayer_px));
	float dithered_col = mod(base_col + dither_step, 4.0);

	vec2 uv = vec2((dithered_col + 0.5) / 4.0, (row + 0.5) / 4.0);
	vec3 albedo = textureLod(palette_tex, uv, 0.0).rgb;
	vec4 mat_props = textureLod(material_lut, uv, 0.0);

	ALBEDO = albedo;
	ROUGHNESS = clamp(mat_props.r, 0.05, 1.0);
	SPECULAR = clamp(mat_props.b, 0.0, 1.0);

	// Per-palette-index emissiveness combined with zone emissive_boost scalar.
	float glow = max(emissive_boost, mat_props.g);
	if (accent_glows && row == 2.0) {
		glow = max(glow * 3.5, 0.85);
	}
	EMISSION = albedo * glow;

	// Evolution rim-emission pulse synced with StarShipEvolutionDriver (e.g., VoidFlux vs LunarFlux)
	if (evolution_t > 0.001) {
		float fresnel = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.5);
		float evo_factor = clamp(evolution_t * 0.5, 0.0, 1.0);
		float pulse = 0.75 + 0.25 * sin(TIME * (2.0 + evolution_t * 1.5));
		EMISSION += flux_accent.rgb * fresnel * evo_factor * rim_emission_strength * pulse;
	}

	// Debug: fallback emissive floor if no directional light (terrain won't render in dark)
	ALBEDO += albedo * 0.25;

	// Chunky SNES-style 8-direction quantized normal relief
	vec3 qn = wn;
	qn.x = floor(qn.x * 2.0 + 0.5) / 2.0;
	qn.z = floor(qn.z * 2.0 + 0.5) / 2.0;
	qn.y = max(qn.y, 0.5);
	NORMAL = normalize(qn);
}
