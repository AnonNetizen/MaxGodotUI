shader_type spatial;
render_mode cull_back;

uniform sampler2D card_tex : source_color, filter_linear_mipmap_anisotropic;
uniform vec4 rarity_tint : source_color = vec4(0.85, 0.92, 1.0, 1.0);
uniform float foil_strength : hint_range(0.0, 1.5) = 0.15;
uniform float is_foil : hint_range(0.0, 1.0) = 0.0;
uniform float is_misprint : hint_range(0.0, 1.0) = 0.0;
uniform float is_graded : hint_range(0.0, 1.0) = 0.0;
uniform float hover_glow : hint_range(0.0, 1.0) = 0.0;
uniform float reveal_flash : hint_range(0.0, 1.0) = 0.0;
uniform float time_sec = 0.0;

float hash21(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

vec4 sample_rgss(vec2 uv, vec2 dx, vec2 dy) {
	vec2 o1 = vec2(0.125, -0.375);
	vec2 o2 = vec2(-0.125, 0.375);
	vec2 o3 = vec2(0.375, 0.125);
	vec2 o4 = vec2(-0.375, -0.125);
	vec4 c = texture(card_tex, clamp(uv + dx * o1.x + dy * o1.y, vec2(0.0), vec2(1.0)));
	c += texture(card_tex, clamp(uv + dx * o2.x + dy * o2.y, vec2(0.0), vec2(1.0)));
	c += texture(card_tex, clamp(uv + dx * o3.x + dy * o3.y, vec2(0.0), vec2(1.0)));
	c += texture(card_tex, clamp(uv + dx * o4.x + dy * o4.y, vec2(0.0), vec2(1.0)));
	return c * 0.25;
}

void fragment() {
	vec2 uv = UV;
	float band = floor(uv.y * 18.0);
	float band_rnd = fract(sin(band * 91.7 + floor(time_sec * 3.0) * 0.11) * 43758.5453);
	float tear = is_misprint * step(0.80, band_rnd);
	float tear_dir = band_rnd > 0.90 ? 1.0 : -1.0;
	float split = is_misprint * 0.0085 + tear * tear_dir * 0.016;

	vec2 uv_dx = dFdx(uv);
	vec2 uv_dy = dFdy(uv);
	vec4 tex = sample_rgss(uv, uv_dx, uv_dy);
	if (is_misprint > 0.5) {
		tex.r = sample_rgss(clamp(uv + vec2(split, -0.002), vec2(0.0), vec2(1.0)), uv_dx, uv_dy).r;
		tex.b = sample_rgss(clamp(uv - vec2(split, -0.002), vec2(0.0), vec2(1.0)), uv_dx, uv_dy).b;
	}

	vec3 n = normalize(NORMAL);
	vec3 v = normalize(VIEW);
	float fresnel = pow(1.0 - clamp(dot(n, v), 0.0, 1.0), 2.2);

	float band_coord = uv.x * 1.18 - uv.y * 0.74 + v.x * 0.68 - v.y * 0.45 + time_sec * (0.18 + is_foil * 0.16);
	float wave = sin(band_coord * 6.2831853) * 0.5 + 0.5;
	float foil_band = pow(wave, is_foil > 0.5 ? 2.8 : 5.0);

	vec3 irid = 0.52 + 0.48 * cos(6.2831853 * (band_coord * 1.35 + vec3(0.0, 0.33, 0.67)));
	float eff_foil = max(foil_strength, is_foil * 1.20);
	float irid_mix = max(is_foil * 0.95, smoothstep(0.65, 1.15, eff_foil));
	vec3 sheen_color = mix(rarity_tint.rgb, irid, irid_mix);

	vec2 g_uv = uv * vec2(10.0, 14.0);
	float cell_r = hash21(floor(g_uv));
	vec2 cell_f = fract(g_uv) - 0.5;
	float sparkle = is_foil * step(0.84, cell_r)
		* (0.65 + 0.35 * sin(time_sec * 4.5 + cell_r * 21.0))
		* smoothstep(0.28, 0.0, length(cell_f));

	float border_x = smoothstep(0.92, 1.0, abs(uv.x - 0.5) * 2.0);
	float border_y = smoothstep(0.94, 1.0, abs(uv.y - 0.5) * 2.0);
	float rim = max(border_x, border_y);
	float slab_rim = is_graded * rim;
	float text_atten = mix(1.0, 0.42, smoothstep(0.49, 0.57, uv.y));
	float foil_mask = max(text_atten, rim * 0.95);

	vec3 misprint_glow = mix(vec3(0.0, 0.94, 1.0), vec3(1.0, 0.14, 0.54), step(0.0, tear_dir)) * (tear * 0.34);

	float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
	float parchment_mask = smoothstep(0.62, 0.90, luma);
	vec3 base_col = tex.rgb * mix(0.92, 0.82, parchment_mask);
	ALBEDO = mix(base_col, mix(base_col, irid, 0.22 * is_foil), foil_mask);
	ROUGHNESS = mix(mix(0.74, 0.92, parchment_mask), 0.36, clamp(max(eff_foil, is_graded * 0.55), 0.0, 1.0));
	SPECULAR = mix(0.06, 0.015, parchment_mask) + is_graded * 0.05 + is_foil * 0.07;
	METALLIC = clamp(eff_foil * 0.14, 0.0, 0.20);
	EMISSION = base_col * mix(0.11, 0.05, parchment_mask)
		+ sheen_color * ((foil_band * eff_foil * (0.14 + is_foil * 0.11) + fresnel * (eff_foil * 0.16 + hover_glow * 0.10)) * foil_mask)
		+ irid * (is_foil * rim * 0.22)
		+ vec3(1.0, 0.98, 0.92) * (sparkle * 0.45)
		+ vec3(0.86, 0.94, 1.0) * (slab_rim * 0.14)
		+ misprint_glow
		+ vec3(1.0, 0.96, 0.84) * reveal_flash * 0.28;
}
