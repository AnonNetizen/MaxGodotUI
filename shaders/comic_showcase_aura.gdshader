shader_type canvas_item;
render_mode unshaded, blend_add;

uniform vec2 rect_size = vec2(420.0, 400.0);
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform int aura_mode = 0; // Color/mood differentiation only — zero cheesy radial spokes, dashed rings, or blobs
uniform vec4 primary_color : source_color = vec4(1.0, 0.745, 0.180, 1.0);
uniform vec4 secondary_color : source_color = vec4(0.078, 0.902, 0.824, 1.0);
uniform float hover_boost : hint_range(0.0, 1.0) = 0.0;
uniform float spotlight_strength : hint_range(0.0, 1.0) = 0.85;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(8.0));
	float aspect = safe_size.x / safe_size.y;
	vec2 uv = UV;
	vec2 p = vec2((uv.x - 0.5) * aspect, uv.y - 0.45);
	float t = detail >= 2 ? time_sec : 0.0;
	float boost = 1.0 + hover_boost * 0.45;

	float edge_fade = smoothstep(0.0, 0.14, uv.x) * smoothstep(1.0, 0.86, uv.x) * smoothstep(0.0, 0.14, uv.y) * smoothstep(1.0, 0.86, uv.y);
	vec3 accum = vec3(0.0);

	// Soft top-down collector spotlight cone
	if (spotlight_strength > 0.01) {
		float cone_x = (uv.x - 0.5) + (uv.y - 0.06) * 0.10;
		float half_w = 0.13 + uv.y * 0.23;
		float cone = (1.0 - smoothstep(half_w - 0.07, half_w + 0.07, abs(cone_x))) * smoothstep(0.96, 0.08, uv.y);
		accum += mix(primary_color.rgb, vec3(1.0, 0.95, 0.84), 0.24) * cone * 0.24 * spotlight_strength * boost;
	}

	if (detail >= 1) {
		float r = length(p);
		float breath = detail == 2 ? (0.88 + 0.12 * sin(t * 2.1 + float(aura_mode))) : 1.0;

		// Smooth clean radial showcase halo + subtle top-to-bottom secondary undertone
		float core_halo = (1.0 - smoothstep(0.06, 0.42, r)) * 0.34 * breath;
		float outer_halo = (1.0 - smoothstep(0.18, 0.56, r)) * 0.16;
		vec3 halo_col = mix(primary_color.rgb, secondary_color.rgb, clamp(0.18 + uv.y * 0.28, 0.0, 0.65));
		accum += halo_col * (core_halo + outer_halo) * boost;

		// Gentle diagonal cel sheen on hover or featured offers
		if (detail == 2) {
			float diag = (uv.x * 1.15 + uv.y * 0.65) - fract(t * 0.36 + float(aura_mode) * 0.19) * 2.4 + 0.4;
			float sheen_band = smoothstep(0.16, 0.02, abs(diag)) * (1.0 - smoothstep(0.16, 0.46, r));
			accum += mix(primary_color.rgb, vec3(1.0, 0.97, 0.86), 0.45) * sheen_band * (0.14 + hover_boost * 0.32);

			// 4 tiny soft drifting light dust motes
			for (int i = 0; i < 4; i++) {
				float fi = float(i);
				float fy = fract(t * 0.26 + fi * 0.29 + float(aura_mode) * 0.13);
				vec2 mp = vec2((hash21(vec2(fi, float(aura_mode) + 3.0)) - 0.5) * 0.52, 0.28 - fy * 0.58);
				float md = length(p - mp);
				float mf = (1.0 - smoothstep(0.005, 0.018, md)) * smoothstep(0.0, 0.2, fy) * smoothstep(1.0, 0.65, fy);
				accum += mix(primary_color.rgb, secondary_color.rgb, mod(fi, 2.0) * 0.5) * mf * 0.55;
			}
		}
	}

	COLOR = vec4(accum * edge_fade, 1.0) * COLOR;
}
