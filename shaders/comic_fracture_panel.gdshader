shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(420.0, 96.0);
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform vec4 base_color : source_color = vec4(0.149, 0.047, 0.094, 1.0);
uniform vec4 crack_color : source_color = vec4(1.0, 0.231, 0.306, 1.0);
uniform vec4 crack_core : source_color = vec4(1.0, 0.820, 0.502, 1.0);
uniform vec4 border_color : source_color = vec4(0.831, 0.294, 0.345, 1.0);
uniform vec4 ink_color : source_color = vec4(0.027, 0.020, 0.047, 1.0);

vec2 hash22(vec2 p) {
	p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)));
	return fract(sin(p) * 43758.5453);
}

float voronoi_edge(vec2 x) {
	vec2 n = floor(x);
	vec2 f = fract(x);
	float md = 8.0;
	vec2 mr = vec2(0.0);
	vec2 mg = vec2(0.0);
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 g = vec2(float(i), float(j));
			vec2 o = hash22(n + g);
			vec2 r = g + (0.18 + 0.64 * o) - f;
			float d = dot(r, r);
			if (d < md) {
				md = d;
				mr = r;
				mg = g;
			}
		}
	}
	float edge_d = 8.0;
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 g = mg + vec2(float(i), float(j));
			vec2 o = hash22(n + g);
			vec2 r = g + (0.18 + 0.64 * o) - f;
			if (dot(mr - r, mr - r) > 0.0001) {
				edge_d = min(edge_d, dot(0.5 * (mr + r), normalize(r - mr)));
			}
		}
	}
	return edge_d;
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(12.0));
	vec2 p = UV * safe_size;
	vec2 half_sz = safe_size * 0.5 - vec2(3.0);
	vec2 ap = abs(p - safe_size * 0.5);
	float cut = 7.0;
	float d = max(max(ap.x - half_sz.x, ap.y - half_sz.y), ((ap.x + ap.y) - (half_sz.x + half_sz.y - cut)) * 0.70710678);
	float aa = max(fwidth(d), 0.75);
	float mask = 1.0 - smoothstep(-aa, aa, d);

	vec3 col = base_color.rgb;
	if (mask > 0.001) {
		float t = detail >= 2 ? time_sec : 0.0;
		// Concentrate fractured lava fissures on the right half so left title/description text stays ultra-readable
		float zone = smoothstep(0.28, 0.92, UV.x) * 0.85 + smoothstep(0.55, 0.98, UV.y) * 0.40;
		if (detail >= 1 && zone > 0.05) {
			float ve = voronoi_edge(p * 0.038);
			float pulse = 0.82 + 0.18 * sin(t * 3.6 + p.x * 0.03);
			float fissure = (1.0 - smoothstep(0.03, 0.09, ve)) * clamp(zone, 0.0, 1.0);
			float hot_fissure = (1.0 - smoothstep(0.008, 0.035, ve)) * clamp(zone, 0.0, 1.0);
			col = mix(col, crack_color.rgb * pulse, fissure * 0.85);
			col = mix(col, crack_core.rgb, hot_fissure * 0.78);
		}
		float trim = smoothstep(-5.2 - aa, -5.2 + aa, d) * (1.0 - smoothstep(-3.4 - aa, -3.4 + aa, d));
		col = mix(col, border_color.rgb, trim);
		float ink = smoothstep(-3.4 - aa, -3.4 + aa, d);
		col = mix(col, ink_color.rgb, ink);
	}
	COLOR = vec4(col, mask) * COLOR;
}
