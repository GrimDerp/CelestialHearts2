shader_type canvas_item;

// Unified 3-stage StarShipAI evolution shader (Godot 4.7.2)
// Stage 0.0 -> 1.0 : Primitive core (cube/capsule) -> 16-bit pixel sprite
// Stage 1.0 -> 2.0 : 16-bit pixel sprite -> High-res anime portrait
// Reuse palette_lut, flux_accent, and evolution_t inside PainterAdeptRydia
// so surrounding SpitefulCartography terrain/crystals boot up in sync.

uniform float evolution_t : hint_range(0.0, 2.0) = 0.0;

uniform sampler2D tex_primitive : source_color, filter_nearest;
uniform sampler2D tex_pixel16   : source_color, filter_nearest;
uniform sampler2D tex_hd        : source_color, filter_linear_mipmap;

// 4x4 RGBA8 palette texture produced by PixelPaletteForge.ForZone / ForContext
uniform sampler2D palette_lut   : source_color, filter_nearest;
uniform sampler2D dissolve_noise : repeat_enable;

uniform vec4 flux_accent : source_color = vec4(0.31, 0.82, 0.91, 1.0); // Electric Cyan default
uniform float pixel_grid_min = 32.0;   // Chunkiest pixel snap (Stage 1 base)
uniform float pixel_grid_max = 512.0;  // Smooth HD resolution
uniform float edge_width = 0.08;       // Glowing dissolve seam width
uniform float scanline_strength : hint_range(0.0, 0.5) = 0.12;
uniform float dither_seed = 0.0;

vec3 quantize_to_palette(vec3 col) {
    vec3 best = texture(palette_lut, vec2(0.125, 0.125)).rgb;
    float best_dist = 999.0;
    for (int y = 0; y < 4; y++) {
        for (int x = 0; x < 4; x++) {
            vec2 lut_uv = (vec2(float(x), float(y)) + 0.5) / 4.0;
            vec3 p = texture(palette_lut, lut_uv).rgb;
            float d = dot(col - p, col - p);
            if (d < best_dist) {
                best_dist = d;
                best = p;
            }
        }
    }
    return best;
}

void fragment() {
    vec2 base_uv = UV;
    float noise = texture(dissolve_noise, base_uv + vec2(dither_seed * 0.13, dither_seed * 0.29)).r;

    vec4 out_col;
    float edge_glow = 0.0;

    if (evolution_t <= 1.0) {
        // Phase A: Primitive -> 16-bit pixel sprite
        float t = clamp(evolution_t, 0.0, 1.0);
        vec2 px_uv = floor(base_uv * pixel_grid_min) / pixel_grid_min;

        vec4 c_prim = texture(tex_primitive, base_uv);
        vec4 c_px   = texture(tex_pixel16, px_uv);
        c_px.rgb    = quantize_to_palette(c_px.rgb);

        float mask = smoothstep(t - edge_width, t + edge_width, noise);
        out_col    = mix(c_px, c_prim, mask);
        edge_glow  = (1.0 - abs(noise - t) / edge_width) * step(abs(noise - t), edge_width);
    } else {
        // Phase B: 16-bit pixel sprite -> High-res anime portrait
        float t = clamp(evolution_t - 1.0, 0.0, 1.0);
        float grid = mix(pixel_grid_min, pixel_grid_max, t * t);
        vec2 px_uv = floor(base_uv * grid) / grid;

        vec4 c_px = texture(tex_pixel16, px_uv);
        c_px.rgb  = mix(quantize_to_palette(c_px.rgb), c_px.rgb, t);

        vec4 c_hd = texture(tex_hd, base_uv);
        float mask = smoothstep(t - edge_width, t + edge_width, noise);
        out_col    = mix(c_hd, c_px, mask);
        edge_glow  = (1.0 - abs(noise - t) / edge_width) * step(abs(noise - t), edge_width);
    }

    // Subtle DOS/CRT scanline accent fades as HD unlocks
    float scan = 1.0 - scanline_strength * (1.0 - clamp(evolution_t * 0.5, 0.0, 1.0))
                 * (0.5 + 0.5 * sin(base_uv.y * 240.0 * 3.14159));
    out_col.rgb *= scan;

    // Flux-tinted dissolve rim glow
    out_col.rgb += flux_accent.rgb * edge_glow * 1.4;
    COLOR = out_col;
}
