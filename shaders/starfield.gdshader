shader_type spatial;
render_mode cull_front, unshaded;

// Palette texture: 4x4 RGBA. Built by PixelPaletteForge.
// Row 0 = darks, Row 1 = mids, Row 2 = accents, Row 3 = highlights.
uniform sampler2D palette_tex : hint_default_white, filter_nearest, repeat_disable;

// Driven by StarfieldSkybox._Process so twinkles freeze with the game.
uniform float time = 0.0;
uniform float seed_offset = 0.0;

// Live settings-menu uniforms
uniform float star_density : hint_range(0.0, 2.0) = 1.0;
uniform float nebula_intensity : hint_range(0.0, 1.5) = 0.55;
uniform float planet_scale : hint_range(0.0, 2.0) = 1.0;
uniform float dither_strength : hint_range(0.0, 1.0) = 0.35;

varying vec3 v_local_dir;

void vertex() {
	// Local vertex direction rotates cleanly with StarfieldSkybox.Rotation without polar UV pinching
	v_local_dir = VERTEX;
}

vec3 sample_palette(int row, float col_hash) {
	float col = floor(clamp(col_hash, 0.0, 0.999) * 4.0);
	return textureLod(palette_tex, vec2((col + 0.5) / 4.0, (float(row) + 0.5) / 4.0), 0.0).rgb;
}

float hash31(vec3 p) {
	p = fract(p * 0.318309886263 + vec3(seed_offset * 0.013));
	p += dot(p, p.yzx + 19.19);
	return fract((p.x + p.y) * p.z);
}

vec3 hash33(vec3 p) {
	p = vec3(
		dot(p, vec3(127.1, 311.7, 74.7)),
		dot(p, vec3(269.5, 183.3, 246.1)),
		dot(p, vec3(113.5, 271.9, 124.6))
	);
	return fract(sin(p + seed_offset) * 43758.5453123);
}

// Smooth 3D value noise for nebula clouds and planet bands
float noise3d(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);

	float n000 = hash31(i + vec3(0.0, 0.0, 0.0));
	float n100 = hash31(i + vec3(1.0, 0.0, 0.0));
	float n010 = hash31(i + vec3(0.0, 1.0, 0.0));
	float n110 = hash31(i + vec3(1.0, 1.0, 0.0));
	float n001 = hash31(i + vec3(0.0, 0.0, 1.0));
	float n101 = hash31(i + vec3(1.0, 0.0, 1.0));
	float n011 = hash31(i + vec3(0.0, 1.0, 1.0));
	float n111 = hash31(i + vec3(1.0, 1.0, 1.0));

	float nx00 = mix(n000, n100, f.x);
	float nx10 = mix(n010, n110, f.x);
	float nx01 = mix(n001, n101, f.x);
	float nx11 = mix(n011, n111, f.x);

	return mix(mix(nx00, nx10, f.y), mix(nx01, nx11, f.y), f.z);
}

float fbm(vec3 p) {
	float v = 0.0;
	float amp = 0.5;
	for (int i = 0; i < 4; i++) {
		v += amp * noise3d(p);
		p = p * 2.07 + vec3(13.1, 7.7, 5.3);
		amp *= 0.5;
	}
	return v;
}

// 4x4 Bayer matrix threshold in [0, 1)
float bayer4x4(vec2 frag_coord) {
	int x = int(mod(frag_coord.x, 4.0));
	int y = int(mod(frag_coord.y, 4.0));
	int idx = y * 4 + x;
	float m[16] = float[16](
		 0.0,  8.0,  2.0, 10.0,
		12.0,  4.0, 14.0,  6.0,
		 3.0, 11.0,  1.0,  9.0,
		15.0,  7.0, 13.0,  5.0
	);
	return m[idx] / 16.0;
}

// Evaluates a single spherical star grid layer
vec3 star_layer(vec3 dir, float cell_size, float threshold, float radius, float brightness) {
	vec3 cell_id = floor(dir / cell_size);
	float h = hash31(cell_id);
	vec3 out_col = vec3(0.0);

	if (h >= threshold) {
		vec3 jitter = hash33(cell_id);
		vec3 star_center = normalize((cell_id + 0.15 + jitter * 0.7) * cell_size);
		float dist = length(dir - star_center);
		float core = smoothstep(radius, 0.0, dist);

		// Subtle 4-point cross glint on brighter stars
		vec3 diff = dir - star_center;
		float cross_glint = exp(-abs(diff.x + diff.y) * (2.2 / radius)) * exp(-length(diff) * (1.1 / radius)) * 0.45;

		vec3 star_col = sample_palette(2, hash31(cell_id + 7.77));
		vec3 hi_col = sample_palette(3, hash31(cell_id + 3.33));
		star_col = mix(star_col, hi_col, 0.45);

		float tw = 0.72 + 0.28 * sin(time * (1.4 + h * 2.8) + h * 6.2831);
		out_col = star_col * (core + cross_glint) * tw * brightness;
	}
	return out_col;
}

void fragment() {
	vec3 dir = normalize(v_local_dir);

	// 1. Deep space backdrop tinted by the zone's darkest palette row
	vec3 deep_space = sample_palette(0, 0.15) * 0.005;

	// 2. Tilted galactic nebula cloud band + cosmic dust
	vec3 galactic_normal = normalize(vec3(0.35, 0.82, -0.45));
	float band = 1.0 - smoothstep(0.0, 0.55, abs(dot(dir, galactic_normal)));
	float n_main = fbm(dir * 3.2 + vec3(time * 0.004, -time * 0.002, 0.0));
	float n_detail = fbm(dir * 7.5 - vec3(0.0, time * 0.006, time * 0.003));
	float dust_lane = smoothstep(0.42, 0.68, n_detail);

	float cloud_mask = clamp((n_main * 0.75 + n_detail * 0.45 - 0.37) * (0.35 + band * 1.15), 0.0, 1.0);
	vec3 neb_col_a = sample_palette(1, 0.35);
	vec3 neb_col_b = sample_palette(2, 0.65);
	vec3 nebula = mix(neb_col_a, neb_col_b, smoothstep(0.3, 0.8, n_detail));
	nebula *= cloud_mask * (1.0 - dust_lane * 0.55) * nebula_intensity * 0.55;

	// 3. Multi-tier twinkling stars (scaled by star_density)
	float fine_thresh = clamp(1.0 - 0.055 * star_density, 0.80, 0.999);
	float hero_thresh = clamp(1.0 - 0.018 * star_density, 0.92, 0.999);
	vec3 stars = star_layer(dir, 0.018, fine_thresh, 0.0065, 0.85)
	           + star_layer(dir + vec3(0.11), 0.042, hero_thresh, 0.014, 1.55);

	vec3 sky = deep_space + nebula + stars;

	// 4. Seeded ringed planet in the upper sky dome
	if (planet_scale > 0.01) {
		vec3 p_seed = hash33(vec3(17.0, 43.0, 89.0));
		vec3 planet_dir = normalize(vec3(p_seed.x * 1.4 - 0.7, 0.32 + p_seed.y * 0.42, -0.75));
		vec3 sun_dir = normalize(vec3(-0.65, 0.55, -0.52));

		// Build orthonormal basis around planet_dir
		vec3 p_right = normalize(cross(vec3(0.0, 1.0, 0.0), planet_dir));
		vec3 p_up = cross(planet_dir, p_right);

		float p_radius = 0.068 * planet_scale;
		vec3 delta = dir - planet_dir * dot(dir, planet_dir);
		float angular_dist = length(delta);
		bool hit_planet = (dot(dir, planet_dir) > 0.0) && (angular_dist < p_radius);

		// Tilted planetary ring plane
		vec3 ring_normal = normalize(p_up * 0.88 + p_right * 0.36 + planet_dir * 0.28);
		float denom = dot(dir, ring_normal);
		bool hit_ring = false;
		vec3 ring_col = vec3(0.0);
		float ring_depth = 0.0;

		if (abs(denom) > 0.001) {
			float t_ring = dot(planet_dir, ring_normal) / denom;
			if (t_ring > 0.0) {
				vec3 ring_pt = dir * t_ring - planet_dir;
				float r_dist = length(ring_pt);
				ring_depth = dot(ring_pt, planet_dir); // > 0 is behind planet, < 0 is in front
				float inner_r = p_radius * 1.32;
				float outer_r = p_radius * 2.25;
				if (r_dist > inner_r && r_dist < outer_r) {
					float ring_band = sin((r_dist - inner_r) / (outer_r - inner_r) * 28.0) * 0.5 + 0.5;
					float ring_fade = smoothstep(inner_r, inner_r + p_radius * 0.12, r_dist)
					                * smoothstep(outer_r, outer_r - p_radius * 0.18, r_dist);
					ring_col = mix(sample_palette(1, 0.7), sample_palette(3, 0.25), ring_band) * ring_fade * 0.85;
					hit_ring = ring_fade > 0.05;
				}
			}
		}

		// Render ring behind planet if not occluded by planet disc
		if (hit_ring && ring_depth >= 0.0 && !hit_planet) {
			sky = mix(sky, ring_col, 0.82);
		}

		// Render planet sphere with atmospheric bands + crescent shadow
		if (hit_planet) {
			float nx = dot(delta, p_right) / p_radius;
			float ny = dot(delta, p_up) / p_radius;
			float nz = sqrt(max(0.0, 1.0 - nx * nx - ny * ny));
			vec3 sphere_n = normalize(p_right * nx + p_up * ny + (-planet_dir) * nz);

			float band_noise = noise3d(vec3(ny * 8.0, nx * 2.0, seed_offset * 0.1));
			float bands = sin(ny * 18.0 + band_noise * 3.0) * 0.5 + 0.5;
			vec3 surf_col = mix(sample_palette(1, 0.2), sample_palette(2, 0.85), bands);

			float ndotl = smoothstep(-0.12, 0.65, dot(sphere_n, sun_dir));
			float rim = pow(1.0 - nz, 3.0) * ndotl * 0.45;
			vec3 planet_lit = surf_col * (0.06 + ndotl * 1.15) + sample_palette(3, 0.5) * rim;
			sky = planet_lit;
		}

		// Render ring in front of planet
		if (hit_ring && ring_depth < 0.0) {
			sky = mix(sky, ring_col, 0.88);
		}
	}

	// 5. Subtle 16-bit Bayer dithering
	float dither = (bayer4x4(FRAGCOORD.xy) - 0.5) * (0.045 * dither_strength);
	sky = max(vec3(0.0), sky + vec3(dither));

	ALBEDO = sky;
	// Drive EMISSION on stars and nebula so Godot's Glow/GI casts colored starlight onto the terrain
	EMISSION = (stars * 1.6) + (nebula * 0.5);
}
