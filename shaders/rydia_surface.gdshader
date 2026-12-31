shader_type spatial;
render_mode diffuse_toon;

// Globals registered in project.godot under [shader_globals]
global uniform vec3 player_world_pos;
global uniform int rydia_cycle_frame;
global uniform int rydia_beacon_count;
global uniform float rydia_reactivity;

// Extended 8x8 RGBA8 LUT (rows 0-3 terrain, 4-5 arch, 6 hull, 7 cycling ramp)
uniform sampler2D palette_tex : source_color, hint_default_white, filter_nearest, repeat_disable;
uniform sampler2D index_tex : hint_default_black, filter_nearest, repeat_disable;
uniform sampler2D noise_tex : hint_default_black, filter_nearest, repeat_enable;
uniform sampler2D tile_index_tex : hint_default_black, filter_nearest, repeat_disable;

uniform bool use_object_space = true;
uniform float grid_res = 16.0;
// 0 = integer hash, 1 = height/slope bands, 2 = structural SDFs (brick/chevron/diamond),
// 3 = index_tex flipbook, 4 = baked noise_tex, 5 = herringbone tile_index_tex
uniform int layout_mode = 0;
uniform int sdf_style = 0; // 0 = brick, 1 = chevron, 2 = diamond
uniform int flipbook_frames = 1;
uniform float flipbook_fps = 4.0;
uniform float flipbook_blend : hint_range(0.0, 1.0) = 0.0;
uniform bool animate_row7 = true;
uniform float light_bands : hint_range(2.0, 4.0) = 3.0;
uniform float emissive_boost = 0.45;
uniform float row7_emissive_boost : hint_range(0.5, 3.0) = 1.45;
uniform int row7_action_state = 0; // 0=Idle, 1=Moving, 2=Running, 3=Jumping, 4=Sliding, 5=Shooting, 6=DefenderCharge
uniform vec3 row7_action_tint : source_color = vec3(1.0, 1.0, 1.0);
uniform float cell_bevel_width : hint_range(0.01, 0.25) = 0.08; // 8% voxel inner bevel
uniform float cell_bevel_dark : hint_range(0.5, 1.0) = 0.84;
uniform float specular_threshold : hint_range(0.5, 0.99) = 0.88;
uniform float specular_strength : hint_range(0.0, 2.0) = 0.55;

// Automatic blend triggers
uniform float height_min = -1000.0;
uniform float height_max = 1000.0;
uniform float player_wake_radius = 10.0;
uniform float breathe_amplitude = 0.28; // Max vertex breathe/lift at full proximity & reactivity=1.0
uniform bool invert_wake_blend = false; // When true: calm zone palette everywhere, pulsing ship-colored obsidian wake near player
uniform vec3 wake_obsidian_color : source_color = vec3(0.043, 0.055, 0.090); // #0B0E17
uniform vec3 wake_accent_color : source_color = vec3(0.23, 0.48, 0.55); // Default muted cyan; overridden per active ship/StarShipAI
uniform vec4 beacon_pos_radius[8]; // xyz = world pos, w = radius (<= 0 disables)

// Per-instance uniform: vary color ramps per object without duplicating ShaderMaterial.
instance uniform float palette_shift = 0.0;

varying vec3 v_obj_pos;
varying vec3 v_obj_nrm;
varying vec3 v_wld_pos;
varying vec3 v_wld_nrm;
varying float v_prox;

float bayer2(vec2 p) {
	return mod(p.y + 2.0 * p.x, 4.0);
}

float bayer4(vec2 p) {
	vec2 q = floor(p);
	return (bayer2(floor(q / 2.0)) * 4.0 + bayer2(mod(q, 2.0))) / 16.0;
}

// Deterministic cross-GPU integer bit-mix hash (zero sin()/fract() drift).
uint hash_u32(uint x) {
	x ^= x >> 16u;
	x *= 0x7FEB352Du;
	x ^= x >> 15u;
	x *= 0x846CA68Bu;
	x ^= x >> 16u;
	return x;
}

uint hash_2i(ivec2 cell) {
	uint h = hash_u32(uint(cell.x) ^ 0x9E3779B9u);
	return hash_u32(h ^ (uint(cell.y) * 0x85EBCA6Bu));
}

vec3 fetch_lut(int col, int row) {
	int c = col % 8;
	if (c < 0) c += 8;
	int r = clamp(row, 0, 7);
	vec2 uv = (vec2(float(c), float(r)) + vec2(0.5)) / 8.0;
	return textureLod(palette_tex, uv, 0.0).rgb;
}

vec2 sample_index_tex_cell(vec2 q_uv, int frame_idx, int frames) {
	ivec2 tex_sz = max(textureSize(index_tex, 0), ivec2(1));
	int frame_w = max(tex_sz.x / max(frames, 1), 1);
	int px = clamp(int(floor(fract(q_uv.x) * float(frame_w))), 0, frame_w - 1) + frame_idx * frame_w;
	int py = clamp(int(floor(fract(q_uv.y) * float(tex_sz.y))), 0, tex_sz.y - 1);
	vec2 uv = (vec2(float(px), float(py)) + vec2(0.5)) / vec2(tex_sz);
	return textureLod(index_tex, uv, 0.0).rg;
}

void vertex() {
	vec3 base_wld = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float react = max(rydia_reactivity, 0.0);
	float prox = 0.0;

	if (player_wake_radius > 0.001 && react > 0.001) {
		float pd = distance(base_wld, player_world_pos);
		prox = 1.0 - smoothstep(player_wake_radius * 0.25, player_wake_radius, pd);
		// Vertex breathe / lift amplified by player proximity and Settings reactivity slider (halfway pace).
		float phase = float(rydia_cycle_frame) * 0.98 + (base_wld.x + base_wld.z) * 0.35;
		float lift = (0.45 + 0.55 * sin(phase)) * prox * breathe_amplitude * react;
		VERTEX += vec3(0.0, lift, 0.0);
		base_wld = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	}

	v_obj_pos = VERTEX;
	v_obj_nrm = normalize(NORMAL);
	v_wld_pos = base_wld;
	v_wld_nrm = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	v_prox = prox;
}

void fragment() {
	vec3 pos = use_object_space ? v_obj_pos : v_wld_pos;
	vec3 nrm = use_object_space ? v_obj_nrm : v_wld_nrm;

	vec3 an = abs(nrm);
	vec2 uv = an.y >= max(an.x, an.z)
		? pos.xz
		: (an.x > an.z ? pos.zy : pos.xy);

	float res = max(grid_res, 1.0);
	vec2 q_uv = floor(uv * res) / res;
	ivec2 cell = ivec2(floor(uv * res));

	int shift = int(floor(palette_shift + 0.5));
	int row = 0;
	int col = 0;

	if (layout_mode == 0) {
		// Deterministic integer bit-mix hash
		uint h = hash_2i(cell);
		row = int(h & 3u);
		col = int((h >> 2u) & 7u);
	} else if (layout_mode == 1) {
		// Rich height & slope bands with organic pixel strata, Bayer dither, and sparse Row-2 accents.
		float slope = 1.0 - clamp(abs(v_wld_nrm.y), 0.0, 1.0);
		uint ch = hash_2i(cell);
		uint macro_h = hash_2i(cell >> 2);
		float macro = float(macro_h & 255u) / 255.0;
		float micro = float(ch & 255u) / 255.0;
		float bayer = bayer4(vec2(cell));

		if (slope > 0.36) {
			// Steep cliff / wall: horizontal strata bands (Row 1 + Row 3 crevices)
			float band = fract(v_wld_pos.y * 0.28 + macro * 0.35);
			row = band < 0.22 ? 3 : 1;
			col = int(floor((band * 0.75 + micro * 0.25) * 3.99));
		} else {
			// Ground / flatlands: contour height wave + Bayer dither + grass tufts & sparse accents
			float h_wave = sin(v_wld_pos.y * 0.35 + macro * 3.2) * 0.5 + 0.5;
			float shade = clamp(mix(h_wave, micro, 0.42), 0.0, 0.99);
			float dither = step(bayer, shade);
			int base_c = int(floor(shade * 3.0));
			col = clamp(base_c + int(dither), 0, 3);
			row = shade < 0.18 ? 3 : 0;

			// Sparse pixel accents (flowers, pebbles, runes) from Row 2.
			if (((ch >> 8u) & 31u) == 0u) {
				row = 2;
				col = int((ch >> 13u) & 3u);
			}
		}
	} else if (layout_mode == 2) {
		// Structural SDFs: brick / chevron / diamond
		vec2 local = fract(uv * res * 0.25);
		if (sdf_style == 0) {
			int by = int(floor(uv.y * res * 0.25));
			float bx = fract(uv.x * res * 0.125 + float(by & 1) * 0.5);
			bool mortar = (bx < 0.08 || local.y < 0.12);
			row = mortar ? 3 : 4;
			col = mortar ? 1 : int(hash_2i(ivec2(int(floor(uv.x * res * 0.125)), by)) & 7u);
		} else if (sdf_style == 1) {
			float diag = abs(fract(local.x) - 0.5) * 2.0 + local.y;
			bool stripe = fract(diag * 2.0) < 0.45;
			row = stripe ? 5 : 4;
			col = stripe ? 6 : 2;
		} else {
			float d = abs(local.x - 0.5) + abs(local.y - 0.5);
			row = d < 0.30 ? 7 : (d < 0.48 ? 5 : 4);
			col = d < 0.30 ? 0 : 3;
		}
	} else if (layout_mode == 3) {
		// Flipbook index texture
		int frames = max(flipbook_frames, 1);
		int frame_idx = rydia_cycle_frame % frames;
		vec2 idx = sample_index_tex_cell(q_uv, frame_idx, frames);
		col = int(floor(idx.r * 7.0 + 0.5));
		row = int(floor(idx.g * 7.0 + 0.5));
	} else if (layout_mode == 4) {
		// Baked noise texture
		float n = textureLod(noise_tex, q_uv * 0.25, 0.0).r;
		row = n > 0.78 ? 2 : (n < 0.22 ? 3 : 0);
		col = int(floor(n * 7.0 + 0.5));
	} else {
		// Herringbone tile_index_tex
		ivec2 hb_sz = max(textureSize(tile_index_tex, 0), ivec2(1));
		int m = (cell.x - cell.y) & 3;
		ivec2 hb_origin = (m == 1) ? ivec2(cell.x - 1, cell.y)
			: ((m == 2) ? ivec2(cell.x, cell.y - 1) : cell);
		int tx = ((hb_origin.x % hb_sz.x) + hb_sz.x) % hb_sz.x;
		int ty = ((hb_origin.y % hb_sz.y) + hb_sz.y) % hb_sz.y;
		vec2 hb_uv = (vec2(float(tx), float(ty)) + vec2(0.5)) / vec2(hb_sz);
		vec2 hb_idx = textureLod(tile_index_tex, hb_uv, 0.0).rg;
		col = int(floor(hb_idx.r * 7.0 + 0.5));
		row = clamp(int(floor(hb_idx.g * 7.0 + 0.5)), 0, 7);
	}

	col = col + shift;
	int base_row = row;
	int base_col = col;

	// Live flipbook, proximity, and ordered Bayer dither-swap triggers (scaled by rydia_reactivity)
	float react = max(rydia_reactivity, 0.0);
	float trigger = flipbook_blend;
	bool in_height = v_wld_pos.y >= height_min && v_wld_pos.y <= height_max;
	if (in_height && player_wake_radius > 0.001) {
		float pd = distance(v_wld_pos, player_world_pos);
		float wake = (1.0 - smoothstep(player_wake_radius * 0.3, player_wake_radius, pd)) * react;
		trigger = max(trigger, clamp(wake, 0.0, 1.0));
	}

	int active_beacons = clamp(rydia_beacon_count, 0, 8);
	for (int i = 0; i < 8; i++) {
		if (i >= active_beacons) break;
		vec4 br = beacon_pos_radius[i];
		if (br.w > 0.001) {
			float bd = distance(v_wld_pos, br.xyz);
			trigger = max(trigger, clamp((1.0 - smoothstep(br.w * 0.35, br.w, bd)) * max(react, 0.25), 0.0, 1.0));
		}
	}

	// Cycle acceleration: advance palette cycle faster as player approaches.
	int accel_offset = int(floor(v_prox * react * 3.0));
	int active_cycle = (rydia_cycle_frame + accel_offset) % 8;

	vec3 base_albedo = fetch_lut(base_col, base_row);

	// Row-7 palette cycling driven by global wrapped integer rydia_cycle_frame + proximity boost + player action state
	if (animate_row7 && base_row == 7) {
		int action_offset = row7_action_state * 2;
		base_albedo = fetch_lut(base_col + active_cycle + action_offset, 7);
		if (row7_action_state > 0) {
			float action_blend = row7_action_state >= 5 ? 0.52 : 0.28;
			base_albedo = mix(base_albedo, row7_action_tint, action_blend);
		}
	}

	vec3 out_col = base_albedo;
	if (trigger > 0.001) {
		int frames = max(flipbook_frames, 1);
		int f_idx = active_cycle % frames;
		vec2 f_sample = sample_index_tex_cell(q_uv, f_idx, frames);
		int f_col = int(floor(f_sample.r * 7.0 + 0.5)) + shift;
		int f_row = clamp(int(floor(f_sample.g * 7.0 + 0.5)), 0, 7);
		if (animate_row7) {
			f_row = 7;
			f_col = (f_col + active_cycle) % 8;
		}
		// 4x4 ordered Bayer dither swap inside the player's wake only.
		float dither_mask = step(bayer4(vec2(cell)), trigger);
		vec3 target_col = fetch_lut(f_col, f_row);
		if (invert_wake_blend) {
			// Calm zone palette far away; pulsing ship-keyed obsidian/accent wake near player.
			float pulse = 0.5 + 0.5 * sin(float(rydia_cycle_frame) * 0.78539816 + float(cell.x + cell.y) * 0.4);
			vec3 wake_col = mix(wake_obsidian_color, wake_accent_color, pulse * 0.55);
			out_col = mix(base_albedo, wake_col, dither_mask);
		} else {
			out_col = mix(base_albedo, target_col, dither_mask);
		}
	}

	// 8% voxel inner bevel: crisp dark edge inside every quantized pixel cell.
	vec2 cell_uv = fract(uv * res);
	float edge_dist = min(min(cell_uv.x, 1.0 - cell_uv.x), min(cell_uv.y, 1.0 - cell_uv.y));
	float cell_edge = smoothstep(0.0, cell_bevel_width, edge_dist);
	float voxel_shade = mix(cell_bevel_dark, 1.0, cell_edge);

	ALBEDO = out_col * voxel_shade;
	if (animate_row7 && (base_row == 7 || trigger > 0.05)) {
		float glow_strength = base_row == 7
			? row7_emissive_boost
			: (invert_wake_blend ? emissive_boost * trigger * 0.95 : emissive_boost * trigger);
		EMISSION = out_col * glow_strength;
	} else {
		// Gentle ambient floor so distant terrain stays readable against low-ambient diorama fog.
		EMISSION = out_col * (invert_wake_blend ? 0.18 : 0.0);
	}
}

void light() {
	vec3 n = normalize(NORMAL);
	vec3 l = normalize(LIGHT);
	vec3 v = normalize(VIEW);
	float ndl = max(dot(n, l), 0.0);
	float bands = clamp(floor(light_bands + 0.5), 2.0, 4.0);
	float stepped = floor(ndl * bands + 0.5) / bands;
	DIFFUSE_LIGHT += ALBEDO * LIGHT_COLOR * ATTENUATION * stepped;

	// Hard quantized specular glint for tactile pixel masonry pop.
	vec3 h = normalize(l + v);
	float spec_step = step(specular_threshold, pow(max(dot(n, h), 0.0), 32.0));
	SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * spec_step * specular_strength;
}
