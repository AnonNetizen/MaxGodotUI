shader_type spatial;
render_mode diffuse_toon, specular_disabled, cull_back;

// UV stores the first two barycentric coordinates. UV2.x holds the
// opposite-edge mask (1, 2, 4) and UV2.y the continuous path coordinate.
uniform vec4 base_color : source_color = vec4(0.4, 0.41, 0.44, 1.0);
uniform vec4 core_color : source_color = vec4(0.8, 0.92, 1.0, 1.0);
uniform vec4 glow_color : source_color = vec4(0.21, 0.59, 1.0, 1.0);
uniform float clock = 0.0;
uniform float speed = 0.25;
uniform float intensity : hint_range(0.0, 3.0) = 1.0;
uniform float half_width_px : hint_range(0.2, 4.0) = 0.85;
uniform int detail = 2;
uniform bool streamed = false;
varying vec3 corner;
varying vec3 edge_gain;
varying float path;

void vertex() {
	if (streamed) {
		// UiFacetMesh3D streams independent triangles in groups of three.
		int i = VERTEX_ID % 3;
		corner = vec3(float(i == 0), float(i == 1), float(i == 2));
		NORMAL = CUSTOM0.xyz;
		path = CUSTOM0.w;
		edge_gain = CUSTOM1.xyz;
	} else {
		corner = vec3(UV, 1.0 - UV.x - UV.y);
		path = UV2.y;
		edge_gain = mod(floor((UV2.x + 0.5) / vec3(1.0, 2.0, 4.0)), 2.0);
	}
}

float line_gain(vec3 dist, float width) {
	vec3 contribution = edge_gain * (1.0 - smoothstep(vec3(0.0), vec3(width), dist));
	return max(contribution.x, max(contribution.y, contribution.z));
}

void fragment() {
	ALBEDO = base_color.rgb * COLOR.rgb;
	ROUGHNESS = 0.92;
	vec3 dx = dFdx(corner);
	vec3 dy = dFdy(corner);
	vec3 dist = abs(corner) * inversesqrt(max(dx * dx + dy * dy, vec3(1e-12))) / max(half_width_px, 0.1);
	float core = line_gain(dist, 1.35);
	float halo = line_gain(dist, 5.0);
	float phase = fract(path - clock * speed + 0.5) - 0.5;
	float head = 1.0 - smoothstep(0.0, 0.064, abs(phase));
	float tail = 1.0 - smoothstep(0.0, 0.21, abs(phase + 0.076));
	float light = detail == 2 ? intensity : 0.0;
	EMISSION = light * (core_color.rgb * core * (head + 0.29 * tail)
		+ glow_color.rgb * halo * (0.38 * head + 0.18 * tail));
}
