shader_type spatial;

// Palette texture: 4x4 RGBA (row 0 = grass caps, row 1 = rock/cliff trims,
// row 2 = accents, row 3 = dark dither variants). Built by PixelPaletteForge.
uniform sampler2D palette_tex : hint_default_white, filter_nearest, repeat_disable;

// Per-instance column offset (0..3): same palette table, different starting
// column per chunk. Variety for free — the GPU does not know we are cheap.
instance uniform float palette_shift = 0.0;

const float TEXELS_PER_METER = 32.0;

varying vec3 wp;
varying vec3 wn;

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wn = NORMAL;
}

// 4x4 Bayer ordered-dither matrix via bit tricks.
float bayer2(vec2 p) {
	return mod(p.y + 2.0 * p.x, 4.0);
}

float bayer4(vec2 p) {
	p = floor(p);
	return (bayer2(floor(p / 2.0)) * 4.0 + bayer2(mod(p, 2.0))) / 16.0;
}

void fragment() {
	vec3 a = abs(wn);
	// Normal points up -> grass cap row; normal points sideways -> cliff trim row.
	float vertical = step(a.y, max(a.x, a.z));

	float row = vertical;
	float col = floor(mod(palette_shift, 4.0) + 0.5);

	// Dither between adjacent palette columns at texel scale (CPS1/SNES gradients).
	// The 4x4 Bayer matrix is the difference between "arcade" and "spreadsheet".
	vec2 dith = (wp.xz + vec2(wp.y)) * TEXELS_PER_METER / 4.0;
	float dithered_col = mod(col + step(0.5, bayer4(dith)), 4.0);

	vec2 uv = vec2((dithered_col + 0.5) / 4.0, (row + 0.5) / 4.0);
	vec3 albedo = textureLod(palette_tex, uv, 0.0).rgb;

	ALBEDO = albedo;
	EMISSION = albedo * 0.18;

	// Chunky pixel relief: snap the normal to an 8-direction set so light rakes
	// across the dithered surface in flat SNES-style bands, not smooth gradients.
	vec3 qn = normalize(wn);
	qn.x = floor(qn.x * 2.0 + 0.5) / 2.0;
	qn.z = floor(qn.z * 2.0 + 0.5) / 2.0;
	qn.y = max(qn.y, 0.5);
	NORMAL = normalize(qn);
}
