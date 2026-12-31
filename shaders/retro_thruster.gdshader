shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float pixel_snap : hint_range(16.0, 128.0) = 32.0; // Matches 32 texels/unit
uniform float scroll_speed : hint_range(1.0, 20.0) = 9.0;
uniform float entry_heat : hint_range(0.0, 1.0) = 0.0;
uniform vec3 core_color : source_color = vec3(1.0, 1.0, 0.95);
uniform vec3 mid_color  : source_color = vec3(0.35, 0.90, 1.0); // Classic anime/Zero Mission cyan-blue
uniform vec3 outer_color: source_color = vec3(1.0, 0.45, 0.10); // Hot orange exhaust tip

float bayer4x4(vec2 pos) {
    int x = int(mod(pos.x, 4.0));
    int y = int(mod(pos.y, 4.0));
    float m[16] = float[16](
        0.0/16.0, 8.0/16.0, 2.0/16.0, 10.0/16.0,
        12.0/16.0, 4.0/16.0, 14.0/16.0, 6.0/16.0,
        3.0/16.0, 11.0/16.0, 1.0/16.0, 9.0/16.0,
        15.0/16.0, 7.0/16.0, 13.0/16.0, 5.0/16.0
    );
    return m[x + y * 4];
}

// Lightweight procedural hash so no external noise texture is required
float pixel_hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

void fragment() {
    // 1. Snap UVs to 32x32 texel grid (UV.y = 0 at nozzle, 1 at exhaust tip)
    vec2 snapped_uv = floor(UV * pixel_snap) / pixel_snap;
    
    // 2. Scroll blocky plasma streaks downward along the cone
    vec2 flow_uv = vec2(snapped_uv.x * 16.0, floor((snapped_uv.y - TIME * scroll_speed * 0.15) * 24.0));
    float streak = pixel_hash(flow_uv);
    
    // 3. Intensity fades from nozzle (UV.y = 0) to tip (UV.y = 1), boosted by re-entry heat
    float length_falloff = 1.0 - snapped_uv.y;
    float energy = length_falloff * (0.75 + streak * 0.45 + entry_heat * 0.55);
    
    // 4. Bayer dither dissolve at the exhaust tail
    if (energy < 0.22 + bayer4x4(FRAGCOORD.xy) * 0.35) {
        discard;
    }
    
    // 5. Hard 3-band arcade color step
    vec3 final_col = outer_color;
    if (energy > 0.72) {
        final_col = mix(core_color, vec3(1.0, 0.95, 0.80), entry_heat * 0.5);
    } else if (energy > 0.46) {
        final_col = mix(mid_color, outer_color, entry_heat * 0.45);
    }
    
    ALBEDO = final_col;
}