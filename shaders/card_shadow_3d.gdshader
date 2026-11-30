shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back;

uniform float shadow_alpha : hint_range(0.0, 0.85) = 0.56;
uniform float softness : hint_range(0.02, 0.45) = 0.10;

float rounded_box_sdf(vec2 p, vec2 b, float r) {
	vec2 q = abs(p) - b + vec2(r);
	return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - r;
}

void fragment() {
	vec2 p = UV - 0.5;
	float d = rounded_box_sdf(p, vec2(0.352, 0.352), 0.036);
	float mask = 1.0 - smoothstep(-softness * 0.22, softness, d);
	ALBEDO = vec3(0.015, 0.020, 0.028);
	ALPHA = clamp(mask * shadow_alpha, 0.0, 0.85);
}
