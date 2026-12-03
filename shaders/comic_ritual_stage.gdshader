shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(1920.0, 1080.0);
uniform float time_sec = 0.0;
uniform vec2 pointer = vec2(0.0, 0.0);
uniform int detail = 2;
uniform int mode = 0; // 0 = Main Menu dramatic astrolabe + clouds + monoliths, 1 = Shop/Vault cosmic spotlight stage
uniform vec4 void_color : source_color = vec4(0.043, 0.031, 0.086, 1.0);
uniform vec4 mid_color : source_color = vec4(0.102, 0.067, 0.212, 1.0);
uniform vec4 amber_color : source_color = vec4(1.0, 0.608, 0.149, 1.0);
uniform vec4 teal_color : source_color = vec4(0.078, 0.902, 0.824, 1.0);
uniform vec4 gold_color : source_color = vec4(0.831, 0.643, 0.298, 1.0);
uniform vec2 ring_center = vec2(0.70, 0.50);
uniform float ring_scale = 1.0;

float hash21(vec2 p) {
	p = fract(p * vec2(127.1, 311.7));
	p += dot(p, p + 41.23);
	return fract(p.x * p.y);
}

mat2 rot2(float a) {
	float c = cos(a);
	float s = sin(a);
	return mat2(vec2(c, -s), vec2(s, c));
}

float sd_diamond(vec2 p, vec2 r) {
	vec2 ap = abs(p) / max(r, vec2(0.0001));
	return (ap.x + ap.y - 1.0) * min(r.x, r.y);
}

float star4(vec2 p, float radius) {
	vec2 ap = abs(p);
	float cross_d = min(
		max(ap.x - radius, ap.y - radius * 0.16),
		max(ap.y - radius, ap.x - radius * 0.16)
	);
	float d_dia = (ap.x + ap.y) - radius * 0.48;
	return min(cross_d, d_dia);
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(4.0));
	float aspect = safe_size.x / safe_size.y;
	vec2 uv = UV;
	vec2 p = vec2((uv.x - 0.5) * aspect, uv.y - 0.5);

	float t = detail >= 2 ? time_sec : 0.0;
	vec2 ptr = detail >= 2 ? clamp(pointer, vec2(-1.0), vec2(1.0)) : vec2(0.0);

	// Stepped cosmic velvet indigo-violet sky (no soft airbrush blur)
	vec2 sky_c = vec2((ring_center.x - 0.5) * aspect, ring_center.y - 0.5) + ptr * vec2(-0.012, -0.008);
	float sky_r = length(p - sky_c * 0.85);
	float band1 = 1.0 - smoothstep(0.18, 0.42, sky_r);
	float band2 = 1.0 - smoothstep(0.45, 0.88, sky_r);
	vec3 col = mix(void_color.rgb, mid_color.rgb * 0.78, band2);
	col = mix(col, mid_color.rgb * 1.18, band1);

	// Diagonal hard-edged volumetric cel light shafts
	vec2 shaft_p = p + ptr * vec2(0.015, 0.008);
	float diag_a = shaft_p.x * 0.88 + shaft_p.y * 0.47;
	float diag_b = shaft_p.x * 0.78 - shaft_p.y * 0.62;

	float beam_amber_1 = (1.0 - smoothstep(0.095, 0.108, abs(diag_a + 0.54))) * smoothstep(0.58, -0.45, shaft_p.y);
	float beam_amber_2 = (1.0 - smoothstep(0.055, 0.068, abs(diag_a - 0.14))) * smoothstep(0.55, -0.40, shaft_p.y);
	float beam_teal_1 = (1.0 - smoothstep(0.11, 0.125, abs(diag_a + 0.22))) * smoothstep(0.58, -0.45, shaft_p.y);
	float beam_teal_2 = (1.0 - smoothstep(0.065, 0.078, abs(diag_b - 0.30))) * smoothstep(0.55, -0.45, shaft_p.y);

	float shaft_mult = mode == 0 ? 1.0 : 0.48;
	col += amber_color.rgb * (beam_amber_1 * 0.26 + beam_amber_2 * 0.15) * shaft_mult;
	col += teal_color.rgb * (beam_teal_1 * 0.18 + beam_teal_2 * 0.12) * shaft_mult;

	// Monumental Rotating Orbital Astrolabe / Star-Gate
	vec2 rc = vec2((ring_center.x - 0.5) * aspect, ring_center.y - 0.5) + ptr * vec2(0.022, 0.012);
	vec2 rp = (p - rc) / max(ring_scale, 0.25);
	float r = length(rp);
	float ang = atan(rp.y, rp.x);

	float ring_vis = mode == 0 ? 1.0 : 0.34;
	vec3 ink_col = vec3(0.027, 0.020, 0.047);

	// Subtle outer orbital hairlines
	float orbit_far = smoothstep(0.004, 0.001, abs(r - 0.56));
	col = mix(col, gold_color.rgb * 0.45, orbit_far * 0.35 * ring_vis);

	// Outer carved obsidian ring + brass rims
	float outer_body = (1.0 - smoothstep(0.032, 0.036, abs(r - 0.39))) * ring_vis;
	float outer_ink = (1.0 - smoothstep(0.038, 0.042, abs(r - 0.39))) * ring_vis;
	float outer_rim_a = smoothstep(0.0045, 0.0012, abs(r - 0.422)) * ring_vis;
	float outer_rim_b = smoothstep(0.0040, 0.0012, abs(r - 0.358)) * ring_vis;

	col = mix(col, ink_col, outer_ink * 0.92);
	col = mix(col, vec3(0.09, 0.08, 0.15), outer_body * 0.92);
	col = mix(col, gold_color.rgb, max(outer_rim_a, outer_rim_b) * 0.85);

	// Rotating carved teal rune ring (polar segmented glyphs)
	float rot_rune = ang + t * 0.14;
	float rune_band = 1.0 - smoothstep(0.026, 0.030, abs(r - 0.315));
	float seg_idx = floor(rot_rune * 24.0 / 6.2831853);
	float seg_f = fract(rot_rune * 24.0 / 6.2831853);
	float seg_mask = smoothstep(0.14, 0.18, seg_f) * smoothstep(0.86, 0.82, seg_f);
	float glyph_shape = step(0.32, hash21(vec2(seg_idx, 3.0)));
	float rune_inner = 1.0 - smoothstep(0.011, 0.015, abs(r - 0.315));
	float rune_tick = step(0.55, hash21(vec2(seg_idx, 9.0))) * smoothstep(0.36, 0.42, seg_f) * smoothstep(0.64, 0.58, seg_f) * rune_band;
	float rune_glow = max(rune_inner * seg_mask * glyph_shape, rune_tick) * ring_vis;

	float mid_ring_ink = (1.0 - smoothstep(0.028, 0.032, abs(r - 0.315))) * ring_vis;
	col = mix(col, ink_col, mid_ring_ink * 0.85);
	col = mix(col, vec3(0.04, 0.12, 0.16), rune_band * ring_vis * 0.80);
	col = mix(col, teal_color.rgb * 1.15, rune_glow);

	// Inner rotating gilded brass ring + bright teal arc
	float inner_ring = (1.0 - smoothstep(0.013, 0.017, abs(r - 0.228))) * ring_vis;
	float inner_arc_ang = mod(ang - t * 0.36, 6.2831853);
	float inner_arc = smoothstep(0.10, 0.16, inner_arc_ang) * smoothstep(3.8, 3.7, inner_arc_ang);
	float inner_teal = smoothstep(0.010, 0.005, abs(r - 0.258)) * inner_arc * ring_vis;
	col = mix(col, ink_col, (1.0 - smoothstep(0.018, 0.022, abs(r - 0.228))) * ring_vis * 0.90);
	col = mix(col, gold_color.rgb * 1.12, inner_ring * 0.95);
	col += teal_color.rgb * inner_teal * 0.95;

	// 4 Cardinal diamond rivets on outer ring
	float card_rot = ang - t * 0.07;
	float card_slot = abs(fract(card_rot * 4.0 / 6.2831853) - 0.5) * 6.2831853 / 4.0;
	vec2 c_local = vec2(r - 0.39, card_slot * 0.39);
	float c_dia = sd_diamond(c_local, vec2(0.018, 0.018));
	col = mix(col, ink_col, (1.0 - smoothstep(-0.001, 0.004, c_dia - 0.004)) * ring_vis);
	col = mix(col, teal_color.rgb, (1.0 - smoothstep(-0.001, 0.003, c_dia)) * ring_vis);

	// Sweeping tilted molten-amber orbital slash ribbon around the star-gate
	if (mode == 0) {
		vec2 slash_p = rot2(-0.34) * rp;
		slash_p.y *= 2.45;
		float sr = length(slash_p);
		float sang = mod(atan(slash_p.y, slash_p.x) - t * 0.42, 6.2831853);
		float arc_mask = smoothstep(0.3, 0.7, sang) * smoothstep(4.6, 4.1, sang);
		float thickness = 0.018 * (0.4 + 0.6 * sin(clamp((sang - 0.3) / 4.3, 0.0, 1.0) * 3.14159));
		float ribbon_d = abs(sr - 0.49) - thickness;
		float front_mask = step(-0.15, slash_p.y);
		float ribbon_ink = (1.0 - smoothstep(-0.002, 0.004, ribbon_d - 0.005)) * arc_mask * front_mask;
		float ribbon_fill = (1.0 - smoothstep(-0.002, 0.003, ribbon_d)) * arc_mask * front_mask;
		float ribbon_hot = (1.0 - smoothstep(-0.002, 0.002, abs(sr - 0.49) - thickness * 0.36)) * arc_mask * front_mask;
		col = mix(col, ink_col, ribbon_ink * 0.90);
		col = mix(col, amber_color.rgb * 1.15, ribbon_fill);
		col = mix(col, vec3(1.0, 0.96, 0.80), ribbon_hot * 0.9);
	}

	// Stylized ink-black clouds billowing in lower-left and lower-right corners (leaving center open)
	if (mode == 0) {
		vec2 cp = uv + ptr * vec2(0.032, 0.018);
		float left_slope = 0.44 + pow(clamp(cp.x * 1.45, 0.0, 1.3), 1.35) * 0.58;
		float right_slope = 0.42 + pow(clamp((1.0 - cp.x) * 1.45, 0.0, 1.3), 1.35) * 0.58;
		float billow_l = -abs(sin(cp.x * 18.0 + 0.4)) * 0.045 - abs(sin(cp.x * 37.0 + 1.1)) * 0.020;
		float billow_r = -abs(sin(cp.x * 19.0 + 2.1)) * 0.045 - abs(sin(cp.x * 35.0 + 0.5)) * 0.020;
		float left_cloud = left_slope + billow_l;
		float right_cloud = right_slope + billow_r;
		float cloud_edge = min(left_cloud, right_cloud);
		float in_cloud = smoothstep(cloud_edge - 0.005, cloud_edge + 0.005, cp.y);
		float rim_band = smoothstep(cloud_edge - 0.010, cloud_edge, cp.y) * (1.0 - smoothstep(cloud_edge + 0.010, cloud_edge + 0.020, cp.y));
		float rim_crimson = smoothstep(cloud_edge + 0.006, cloud_edge + 0.018, cp.y) * (1.0 - smoothstep(cloud_edge + 0.036, cloud_edge + 0.056, cp.y));
		col = mix(col, vec3(0.025, 0.019, 0.048), in_cloud * 0.98);
		col = mix(col, vec3(0.68, 0.16, 0.11), rim_crimson * 0.78);
		col = mix(col, amber_color.rgb * 1.12, rim_band * 0.96);

		// Floating obsidian monolith shards in left/right foreground corners
		vec2 shard_l = (p - vec2(-0.62, 0.14) - ptr * 0.04) * rot2(0.22);
		float d_sl = sd_diamond(shard_l, vec2(0.035, 0.095));
		float sl_mask = 1.0 - smoothstep(-0.002, 0.003, d_sl);
		float sl_lit = sl_mask * step(0.004, shard_l.x);
		col = mix(col, ink_col, 1.0 - smoothstep(-0.002, 0.004, d_sl - 0.006));
		col = mix(col, vec3(0.10, 0.08, 0.17), sl_mask);
		col = mix(col, amber_color.rgb * 0.9, sl_lit * 0.55);

		vec2 shard_r = (p - vec2(0.64, 0.16) - ptr * 0.045) * rot2(-0.28);
		float d_sr = sd_diamond(shard_r, vec2(0.045, 0.12));
		float sr_mask = 1.0 - smoothstep(-0.002, 0.003, d_sr);
		float sr_lit = sr_mask * step(shard_r.x, -0.005);
		col = mix(col, ink_col, 1.0 - smoothstep(-0.002, 0.004, d_sr - 0.006));
		col = mix(col, vec3(0.09, 0.08, 0.16), sr_mask);
		col = mix(col, teal_color.rgb * 0.85, sr_lit * 0.45);
	}

	// Crisp deterministic 4-point comic star glints & rising diamond embers
	if (detail >= 1) {
		vec2 star_grid = p * 9.5;
		vec2 sid = floor(star_grid);
		vec2 sf = fract(star_grid) - 0.5;
		float rnd = hash21(sid + vec2(17.0, 29.0));
		if (rnd > 0.87) {
			vec2 jitter = (vec2(hash21(sid + 1.0), hash21(sid + 2.0)) - 0.5) * 0.48;
			float twinkle = 0.65 + 0.35 * sin(t * 2.4 + rnd * 40.0);
			float sr = (0.04 + (rnd - 0.87) * 0.72) * twinkle;
			float sd = star4(sf - jitter, sr);
			float s_mask = 1.0 - smoothstep(-0.015, 0.015, sd);
			vec3 s_col = rnd > 0.95 ? amber_color.rgb : (rnd > 0.91 ? teal_color.rgb : vec3(0.96, 0.93, 0.86));
			col = mix(col, s_col, s_mask * 0.90);
		}
	}

	if (detail == 2) {
		for (int i = 0; i < 6; i++) {
			float fi = float(i);
			float spd = 0.055 + mod(fi * 0.019, 0.04);
			float y_off = fract(t * spd + fi * 0.19);
			float x_pos = (hash21(vec2(fi, 5.0)) - 0.5) * aspect * 0.92 + sin(t * 1.4 + fi) * 0.025;
			vec2 ep = vec2(x_pos, 0.48 - y_off * 0.96);
			float ed = sd_diamond(p - ep, vec2(0.0055, 0.0095));
			float fade = smoothstep(0.0, 0.15, y_off) * smoothstep(1.0, 0.82, y_off);
			float em = (1.0 - smoothstep(-0.001, 0.002, ed)) * fade;
			vec3 ecol = mod(fi, 2.0) < 0.5 ? amber_color.rgb : teal_color.rgb;
			col = mix(col, ecol, em * 0.92);
		}
	}

	// Crisp outer vignette keeping focus on center/right
	float vig = smoothstep(0.65, 1.32, length(vec2(p.x / max(aspect * 0.55, 0.1), p.y * 1.15)));
	col = mix(col, void_color.rgb, vig * 0.48);

	COLOR = vec4(col, 1.0) * COLOR;
}
