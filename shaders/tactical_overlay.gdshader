shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_opaque;

uniform vec4 tint_color : source_color = vec4(0.0, 1.0, 1.0, 0.38);
uniform float clip_z_bias = 0.002;

void vertex() {
	vec4 clip_pos = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	clip_pos.z -= clip_z_bias * clip_pos.w;
	POSITION = clip_pos;
}

void fragment() {
	ALBEDO = tint_color.rgb;
	ALPHA = tint_color.a;
}
