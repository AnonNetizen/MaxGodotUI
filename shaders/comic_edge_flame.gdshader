shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(624.0, 150.0);
uniform vec2 host_size = vec2(0.0, 0.0);
uniform float pad_px = 22.0;
uniform int shape_mode = 0; // 0 = cut/rect, 1 = blade, 2 = blade_left, 3 = blade_right
uniform float cut_size = 10.0;
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform float intensity : hint_range(0.0, 1.5) = 1.0;
uniform vec4 flame_outer : source_color = vec4(1.0, 0.502, 0.149, 1.0);
uniform vec4 flame_inner : source_color = vec4(1.0, 0.898, 0.490, 1.0);
uniform vec4 ink_color : source_color = vec4(0.027, 0.020, 0.047, 1.0);

float hash21(vec2 p) {
	p = fract(p * vec2(127.1, 311.7));
	p += dot(p, p + 41.23);
	return fract(p.x * p.y);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float sd_poly8(vec2 p, vec2 v[8]) {
	float d = dot(p - v[0], p - v[0]);
	float s = 1.0;
	for (int i = 0, j = 7; i < 8; j = i, i++) {
		vec2 e = v[j] - v[i];
		vec2 w = p - v[i];
		vec2 b = w - e * clamp(dot(w, e) / max(dot(e, e), 0.0001), 0.0, 1.0);
		d = min(d, dot(b, b));
		bvec3 c = bvec3(p.y >= v[i].y, p.y < v[j].y, e.x * w.y > e.y * w.x);
		if (all(c) || all(not(c))) {
			s *= -1.0;
		}
	}
	return s * sqrt(d);
}

void build_host_poly(vec2 sz, out vec2 v[8]) {
	float w = sz.x;
	float h = sz.y;
	float o = 2.0;
	if (shape_mode == 0) {
		float c = clamp(cut_size, 2.0, min(w, h) * 0.30);
		v[0] = vec2(o + c, o);
		v[1] = vec2(w - o - c, o);
		v[2] = vec2(w - o, o + c);
		v[3] = vec2(w - o, h - o - c);
		v[4] = vec2(w - o - c, h - o);
		v[5] = vec2(o + c, h - o);
		v[6] = vec2(o, h - o - c);
		v[7] = vec2(o, o + c);
	} else {
		float top_bevel = clamp(cut_size * 0.55, 3.0, h * 0.22);
		float taper = clamp(min(h * 0.42, w * 0.10), 10.0, 34.0);
		float ls = shape_mode == 3 ? 4.0 : taper;
		float rs = shape_mode == 2 ? 4.0 : taper;
		v[0] = vec2(o + top_bevel, o);
		v[1] = vec2(w - o - top_bevel, o);
		v[2] = vec2(w - o, o + top_bevel);
		v[3] = vec2(w - o - rs, h - o - top_bevel * 0.5);
		v[4] = vec2(w - o - rs - top_bevel * 0.6, h - o);
		v[5] = vec2(o + ls + top_bevel * 0.6, h - o);
		v[6] = vec2(o + ls, h - o - top_bevel * 0.5);
		v[7] = vec2(o, o + top_bevel);
	}
}

void fragment() {
	if (detail == 0 || intensity <= 0.01) {
		COLOR = vec4(0.0);
	} else {
		vec2 safe_rect = max(rect_size, vec2(16.0));
		vec2 safe_host = host_size.x > 4.0 ? host_size : max(safe_rect - vec2(pad_px * 2.0), vec2(8.0));
		vec2 p = UV * safe_rect - vec2(pad_px);

		vec2 v[8];
		build_host_poly(safe_host, v);
		float d = sd_poly8(p, v);

		float t = detail >= 2 ? time_sec : 0.0;
		float safe_pad = max(pad_px, 6.0);

		// Tight, restrained molten-gold contour hug around exact polygon perimeter (never detaches at corners)
		float outside = smoothstep(-2.0, 0.2, d);
		float perimeter_coord = (p.x + p.y * 0.45) / max(safe_host.x, 1.0);
		float sheen = 0.78 + 0.22 * sin(perimeter_coord * 8.0 - t * 3.1);
		float contour_core = (1.0 - smoothstep(1.6, 5.4, d)) * outside;

		// Soft upward-drifting warm thermal shimmer clinging to the polygon edge
		float n_a = value_noise(vec2(p.x * 0.045, p.y * 0.045 + t * 2.1));
		float n_b = value_noise(vec2(p.x * 0.090 + 3.7, p.y * 0.090 + t * 3.4));
		float heat_noise = n_a * 0.65 + n_b * 0.35;
		float top_bias = mix(0.76, 1.20, clamp(1.0 - p.y / max(safe_host.y, 1.0), 0.0, 1.0));
		float reach = safe_pad * (0.34 + heat_noise * 0.44) * top_bias * clamp(intensity, 0.5, 1.35);
		float wisp_glow = (1.0 - smoothstep(reach * 0.32, reach, d)) * outside * (0.48 + 0.52 * heat_noise);

		// Gentle soft glowing micro-sparks rising near the polygon contour
		float spark_glow = 0.0;
		if (detail == 2) {
			float rim_band = smoothstep(0.5, 3.0, d) * (1.0 - smoothstep(safe_pad * 0.45, safe_pad * 0.92, d));
			if (rim_band > 0.01) {
				for (int i = 0; i < 10; i++) {
					float fi = float(i);
					float cyc = fract(t * (0.34 + mod(fi * 0.07, 0.22)) + fi * 0.17);
					float sx = (hash21(vec2(fi, 11.0)) * 1.04 - 0.02) * safe_host.x;
					float sy_base = mod(fi, 2.0) < 0.5 ? 2.0 : safe_host.y * (0.22 + hash21(vec2(fi, 19.0)) * 0.62);
					vec2 sp = vec2(sx + sin(t * 2.4 + fi * 1.9) * 5.5, sy_base - cyc * safe_pad * 0.95);
					float sd = length(p - sp);
					float sfade = smoothstep(0.0, 0.20, cyc) * smoothstep(1.0, 0.55, cyc);
					float sr = 1.6 + 1.4 * hash21(vec2(fi, 29.0));
					spark_glow += (1.0 - smoothstep(sr * 0.35, sr * 1.9, sd)) * sfade * rim_band;
				}
			}
		}

		float box_fade = 1.0 - smoothstep(safe_pad * 0.72, safe_pad * 0.98, d);
		vec3 col = mix(flame_outer.rgb, flame_inner.rgb, clamp(contour_core * 0.80 + sheen * 0.22 + spark_glow * 0.85, 0.0, 1.0));
		float alpha = (contour_core * 0.96 * sheen + wisp_glow * 0.56 + spark_glow * 1.0) * box_fade * min(intensity, 1.25);
		COLOR = vec4(col, clamp(alpha, 0.0, 1.0)) * COLOR;
	}
}
