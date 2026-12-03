shader_type canvas_item;
render_mode unshaded, blend_add;

uniform vec2 rect_size = vec2(420.0, 400.0);
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform int aura_mode = 0; // 0=Legendary Gold Rays, 1=Arcane Spell Ring, 2=Foil/Teal Prism, 3=Wildcard Lightning, 4=Pack Flames, 5=PSA Rune Halo
uniform vec4 primary_color : source_color = vec4(1.0, 0.745, 0.180, 1.0);
uniform vec4 secondary_color : source_color = vec4(0.078, 0.902, 0.824, 1.0);
uniform float hover_boost : hint_range(0.0, 1.0) = 0.0;
uniform float spotlight_strength : hint_range(0.0, 1.0) = 0.85;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float sd_diamond(vec2 p, vec2 r) {
	vec2 ap = abs(p) / max(r, vec2(0.0001));
	return (ap.x + ap.y - 1.0) * min(r.x, r.y);
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(8.0));
	float aspect = safe_size.x / safe_size.y;
	vec2 uv = UV;
	vec2 p = vec2((uv.x - 0.5) * aspect, uv.y - 0.45);
	float t = detail >= 2 ? time_sec : 0.0;
	float boost = 1.0 + hover_boost * 0.45;

	vec3 accum = vec3(0.0);

	// Radial & quad-edge vignette so blend_add never shows any hard box boundary
	float edge_fade = smoothstep(0.0, 0.14, uv.x) * smoothstep(1.0, 0.86, uv.x) * smoothstep(0.0, 0.14, uv.y) * smoothstep(1.0, 0.86, uv.y);

	// Soft top-down volumetric cel spotlight beam
	if (spotlight_strength > 0.01) {
		float cone_x = (uv.x - 0.5) + (uv.y - 0.08) * 0.14;
		float half_w = 0.12 + uv.y * 0.24;
		float cone = (1.0 - smoothstep(half_w - 0.06, half_w + 0.06, abs(cone_x))) * smoothstep(0.95, 0.10, uv.y);
		accum += mix(primary_color.rgb, vec3(1.0, 0.95, 0.82), 0.25) * cone * 0.26 * spotlight_strength * boost;
	}

	if (detail >= 1) {
		float r = length(p);
		float ang = atan(p.y, p.x);

		if (aura_mode == 0) {
			// Legendary Molten Gold Sunburst Rays + Glowing Halo + Rising Diamond Embers
			float rays = smoothstep(0.30, 0.52, sin(ang * 12.0 + t * 0.9)) * (1.0 - smoothstep(0.14, 0.52, r));
			float core_glow = (1.0 - smoothstep(0.10, 0.44, r)) * 0.58;
			accum += primary_color.rgb * (rays * 0.80 + core_glow) * boost;
			if (detail == 2) {
				for (int i = 0; i < 5; i++) {
					float fi = float(i);
					float fy = fract(t * 0.45 + fi * 0.23);
					vec2 ep = vec2((hash21(vec2(fi, 2.0)) - 0.5) * 0.58, 0.32 - fy * 0.66);
					float ed = sd_diamond(p - ep, vec2(0.016, 0.025));
					float em = (1.0 - smoothstep(-0.004, 0.004, ed)) * (1.0 - fy);
					accum += vec3(1.0, 0.92, 0.58) * em * 0.95;
				}
			}
		} else if (aura_mode == 1 || aura_mode == 5) {
			// Rotating Arcane Rune Circle (1 = Spell Violet, 5 = PSA Teal)
			float r1 = smoothstep(0.016, 0.004, abs(r - 0.36));
			float r2 = smoothstep(0.010, 0.003, abs(r - 0.28));
			float seg = fract((ang + t * (aura_mode == 1 ? 0.55 : -0.45)) * 16.0 / 6.2831853);
			float glyphs = step(0.22, seg) * step(seg, 0.78) * smoothstep(0.026, 0.007, abs(r - 0.32));
			float glow_disk = (1.0 - smoothstep(0.14, 0.42, r)) * 0.24;
			float mask = clamp(r1 + r2 * 0.8 + glyphs * 0.9 + glow_disk, 0.0, 1.0);
			vec3 ring_col = mix(primary_color.rgb, secondary_color.rgb, glyphs * 0.35);
			accum += ring_col * mask * 0.85 * boost;
		} else if (aura_mode == 2) {
			// Foil / Clean Grading: Soft-edged Teal Rim Aura + Diagonal Cel-Prism Streaks
			float box_d = max(abs(uv.x - 0.5) - 0.28, abs(uv.y - 0.45) - 0.35);
			float halo = (1.0 - smoothstep(-0.02, 0.14, max(box_d, 0.0))) * 0.55;
			float sweep = sin((uv.x * 1.15 + uv.y * 0.75) * 8.0 - t * 2.8);
			float beam = smoothstep(0.45, 0.65, sweep) * (1.0 - smoothstep(0.0, 0.16, max(box_d, 0.0)));
			accum += mix(primary_color.rgb, secondary_color.rgb, beam * 0.45) * (halo + beam * 0.55) * boost;
		} else if (aura_mode == 3) {
			// Wildcard: Crackling Graphic Rift Lightning Shards + Radial Aura
			float jig = sin(ang * 10.0 + floor(t * 9.0) * 2.7) * 0.048 + sin(ang * 19.0 - floor(t * 11.0)) * 0.024;
			float bolt_a = smoothstep(0.022, 0.004, abs(r - (0.31 + jig)));
			float bolt_b = smoothstep(0.015, 0.003, abs(abs(p.x) - abs(p.y) + sin(r * 22.0 + t * 8.0) * 0.035)) * step(r, 0.42) * step(0.10, r);
			float radial = (1.0 - smoothstep(0.12, 0.45, r)) * 0.38;
			vec3 bolt_col = mix(secondary_color.rgb, primary_color.rgb, step(0.0, sin(ang * 3.0 + t * 4.0)));
			accum += (bolt_col * max(bolt_a, bolt_b) * 1.15 + primary_color.rgb * radial) * boost;
		} else {
			// Booster Pack: Sculpted Upward Cel-Flame Tongues + Gold/Crimson Glow
			vec2 fp = vec2(p.x, p.y - 0.06);
			float fr = length(fp);
			float fangs = atan(fp.y, fp.x);
			float spike = sin(fangs * 8.0 - t * 4.5) * 0.065 + sin(fangs * 15.0 + t * 6.0) * 0.032;
			float lift = clamp(-fp.y * 0.38, -0.05, 0.14);
			float flame_r = 0.31 + spike + lift;
			float outer_f = 1.0 - smoothstep(flame_r - 0.018, flame_r + 0.018, fr);
			float inner_f = 1.0 - smoothstep(flame_r - 0.10, flame_r - 0.04, fr);
			float halo = (1.0 - smoothstep(0.15, 0.48, fr)) * 0.35;
			vec3 f_col = mix(primary_color.rgb, secondary_color.rgb, inner_f * 0.85);
			accum += (f_col * outer_f * 0.82 + primary_color.rgb * halo) * boost;
		}
	}

	COLOR = vec4(accum * edge_fade, 1.0) * COLOR;
}
