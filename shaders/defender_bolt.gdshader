shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;

uniform vec3 color_a : source_color = vec3(0.22, 0.95, 1.0);
uniform vec3 color_b : source_color = vec3(1.0, 0.78, 0.22);
uniform vec3 color_c : source_color = vec3(1.0, 0.24, 0.56);
uniform float cycle_speed : hint_range(1.0, 32.0) = 14.0;
uniform float pixel_bands : hint_range(4.0, 32.0) = 12.0;
uniform float glow_intensity : hint_range(0.5, 6.0) = 2.6;

void fragment() {
    float band_pos = floor(UV.y * pixel_bands);
    float phase = floor(TIME * cycle_speed) + band_pos;
    int idx = int(mod(phase, 3.0));

    vec3 col = color_a;
    if (idx == 1) {
        col = color_b;
    } else if (idx == 2) {
        col = color_c;
    }

    // Bright white-hot core along the beam centerline to fake emitted light.
    float center = 1.0 - abs(UV.x * 2.0 - 1.0);
    float core = smoothstep(0.55, 1.0, center);
    vec3 final_col = mix(col, vec3(1.0, 1.0, 0.96), core * 0.65);

    ALBEDO = final_col * glow_intensity;
    ALPHA = mix(0.65, 1.0, core);
}
