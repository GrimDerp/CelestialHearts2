shader_type spatial;

// Per-instance biome color, set via SetInstanceShaderParameter.
instance uniform vec4 biome_color : source_color = vec4(0.3, 0.5, 0.6, 1.0);

uniform float detail_scale = 8.0;
uniform float detail_strength = 0.35;

varying vec3 wp;

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// Triplanar projection: pick dominant normal axis, project UV along it.
vec2 triplanar_uv(vec3 n, vec3 p) {
	vec3 a = abs(n);
	if (a.x > a.y && a.x > a.z) {
		return p.yz * detail_scale;
	} else if (a.y > a.x && a.y > a.z) {
		return p.xz * detail_scale;
	}
	return p.xy * detail_scale;
}

void fragment() {
	vec2 uv = triplanar_uv(NORMAL, wp);

	// Procedural noise detail (no texture assets yet).
	float n = fract(sin(dot(floor(uv), vec2(12.9898, 78.233))) * 43758.5453);
	float detail = mix(1.0 - detail_strength, 1.0 + detail_strength, n);

	ALBEDO = biome_color.rgb * detail;
	EMISSION = biome_color.rgb * detail * 0.25;
}
