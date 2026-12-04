shader_type canvas_item;

uniform vec2 tilt = vec2(0.0);
uniform float aspect = 0.7142857;
uniform float perspective = 2.65;
uniform float pad = 0.18;
uniform float hover_amount = 0.0;
uniform float sheen_strength = 0.24;
uniform float shadow_strength = 0.42;
uniform float corner_radius = 0.016;

varying vec4 modulation;

void vertex() {
	modulation = COLOR;
}

float sd_card(vec2 uv, float asp, float r) {
	vec2 p = (uv - 0.5) * vec2(asp, 1.0);
	vec2 b = vec2(asp * 0.5, 0.5) - vec2(r);
	vec2 d = abs(p) - b;
	return length(max(d, vec2(0.0))) + min(max(d.x, d.y), 0.0) - r;
}

void fragment() {
	float scale_uv = 1.0 + 2.0 * pad;
	vec2 q = (UV - 0.5) * 2.0 * scale_uv;

	float ay = clamp(tilt.x, -0.52, 0.52);
	float ax = clamp(tilt.y, -0.52, 0.52);

	float cy = cos(ay);
	float sy = sin(ay);
	float cx = cos(ax);
	float sx = sin(ax);

	// Card local tangent axes in camera space (+X right, +Y down, +Z toward viewer).
	// Positive yaw (tilt.x > 0) pitches the right half away (-Z); positive pitch (tilt.y > 0) pitches the bottom half away (-Z).
	vec3 right_axis = vec3(cy, -sy * sx, -sy * cx);
	vec3 down_axis = vec3(0.0, cx, -sx);
	vec3 normal = vec3(sy, cy * sx, cy * cx);

	float cam_z = max(1.4, perspective);
	vec3 ro = vec3(0.0, 0.0, cam_z);
	vec3 rd = vec3(q.x * aspect, q.y, -cam_z);

	float denom = dot(rd, normal);
	float t = abs(denom) > 0.0001 ? (-dot(ro, normal) / denom) : 1.0;
	vec3 hit = ro + t * rd;

	vec2 card_uv = vec2(dot(hit, right_axis) / max(0.001, aspect), dot(hit, down_axis)) * 0.5 + 0.5;
	float dist = sd_card(card_uv, aspect, corner_radius);
	float aa = max(length(fwidth(card_uv)), 0.002);
	float inside = 1.0 - smoothstep(-aa, aa, dist);

	vec4 src = texture(TEXTURE, clamp(card_uv, vec2(0.0), vec2(1.0)));

	// Depth shading: pressed corners (-Z) dim subtly, lifted corners (+Z) catch key light.
	float depth_shade = clamp(hit.z * 0.16, -0.07, 0.07) * hover_amount;
	src.rgb *= (1.0 + depth_shade);

	// Glossy diagonal sheen driven directly by pointer tilt angle.
	float tilt_mag = clamp(length(vec2(ay, ax)) * 2.4, 0.0, 1.0);
	float sheen_coord = dot(card_uv - 0.5, normalize(vec2(-ay, -ax) + vec2(0.35, 0.45))) + 0.18 * (ay - ax);
	float sheen_band = exp(-pow(sheen_coord * 5.8, 2.0)) * sheen_strength * tilt_mag * hover_amount;
	float edge_glint = clamp(hit.z * 0.35, 0.0, 0.14) * sheen_strength * hover_amount;
	src.rgb += vec3(1.0, 0.98, 0.92) * (sheen_band + edge_glint);

	float card_alpha = src.a * inside;

	// Shape-accurate soft drop shadow opposite the pressed edge.
	float sh_a = 0.0;
	if (hover_amount > 0.005 && shadow_strength > 0.005) {
		vec2 shadow_shift = vec2(0.014 - ay * 0.16, 0.028 - ax * 0.16) * hover_amount;
		vec2 sh_uv = (UV - 0.5) * scale_uv + 0.5 - shadow_shift;
		float sh_dist = sd_card(sh_uv, aspect, corner_radius);
		float softness = 0.038 + 0.025 * hover_amount;
		sh_a = (1.0 - smoothstep(-0.01, softness, sh_dist)) * shadow_strength * hover_amount;
	}

	float out_alpha = card_alpha + sh_a * (1.0 - card_alpha);
	vec3 shadow_rgb = vec3(0.015, 0.025, 0.065);
	vec3 out_rgb = out_alpha > 0.0001
		? (src.rgb * card_alpha + shadow_rgb * sh_a * (1.0 - card_alpha)) / out_alpha
		: vec3(0.0);

	COLOR = vec4(out_rgb * modulation.rgb, out_alpha * modulation.a);
}
