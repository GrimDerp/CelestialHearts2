shader_type spatial;
render_mode cull_back, unshaded;

// Palette texture: 4x4 RGBA (row 2 = accents). Built by PixelPaletteForge.
uniform sampler2D palette_tex : hint_default_white, filter_nearest, repeat_disable;

// Driven by StarfieldSkybox._Process so twinkles freeze with the game.
uniform float time = 0.0;

varying vec3 wp;

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// Cheap 3D hash: deterministic per skybox direction, no texture fetch for position.
float hash(vec3 p) {
	p = fract(p * 0.318309886263);
	p += dot(p, p.yzx + 19.19);
	return fract((p.x + p.y) * p.z);
}

void fragment() {
	// Directions on the unit sphere: stable under rotation because the model
	// matrix carries them along. Cell size ~0.02 rad gives a few hundred stars.
	vec3 dir = normalize(wp);
	vec3 cellId = floor(dir / 0.02);

	float h = hash(cellId);
	if (h < 0.94) {
		ALBEDO = vec3(1.0); // White base for non-star cells (black when alpha-blended)
		ALPHA = 1.0;
	}
	else {

	vec3 starDir = (cellId + vec3(hash(cellId + 1.7), hash(cellId + 2.3), hash(cellId + 3.1))) * 0.02;
	float dist = length(dir - normalize(starDir) * length(starDir));
	float core = smoothstep(0.012, 0.0, dist);

	// Accent row (row 2 of the palette), column chosen by a second hash.
	float col = floor(hash(cellId + 7.77) * 4.0);
	vec3 starColor = textureLod(palette_tex, vec2((col + 0.5) / 4.0, (2.0 + 0.5) / 4.0), 0.0).rgb;

	// Twinkle: each star gets its own phase and speed from the hash.
	float tw = 0.7 + 0.3 * sin(time * (1.5 + h * 2.5) + h * 6.2831);

	ALBEDO = vec3(0.0);
	EMISSION = starColor * core * tw;
	}
}
