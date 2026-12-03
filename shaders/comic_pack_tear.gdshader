shader_type canvas_item;
render_mode unshaded;

uniform float tear_progress : hint_range(0.0, 1.0) = 0.0;
uniform float seam_y : hint_range(0.05, 0.35) = 0.19;
uniform float split_fly : hint_range(0.0, 1.0) = 0.0;
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform vec2 pointer_tilt = vec2(0.0, 0.0);
uniform vec4 seam_glow_color : source_color = vec4(0.10, 0.90, 0.95, 1.0);
uniform vec4 holo_color : source_color = vec4(1.0, 0.85, 0.24, 1.0);

void fragment() {
	vec2 uv = UV;
	float t = detail >= 2 ? time_sec : 0.0;
	float body_mask_alpha = texture(TEXTURE, clamp(vec2(uv.x, seam_y + 0.04), vec2(0.005), vec2(0.995))).a;

	vec4 col = vec4(0.0);
	bool in_top = uv.y < seam_y;

	if (in_top) {
		float local_tear = clamp((tear_progress * 1.18 - uv.x) * 4.0, 0.0, 1.0);
		float lift = local_tear * 0.068 + split_fly * 0.28;
		float shift_x = local_tear * 0.022 + split_fly * 0.22;
		float curl = (uv.x - tear_progress) * local_tear * 0.024;
		vec2 suv = vec2(uv.x - shift_x, uv.y + lift + curl);
		if (suv.x >= 0.0 && suv.x <= 1.0 && suv.y >= 0.0 && suv.y < seam_y) {
			col = texture(TEXTURE, suv);
			col.a *= clamp(1.0 - split_fly * 1.25, 0.0, 1.0);
		}
	} else {
		float body_drop = split_fly * 0.045;
		vec2 suv = vec2(uv.x, uv.y - body_drop);
		if (suv.y >= seam_y && suv.y <= 1.0) {
			col = texture(TEXTURE, suv);
		}
	}

	// Metallic holographic foil sheen across visible pouch pixels
	if (detail >= 1 && col.a > 0.12) {
		float diag = uv.x * 1.15 - uv.y * 0.68 + pointer_tilt.x * 0.28 - pointer_tilt.y * 0.14;
		float sweep = detail == 2 ? sin(t * 1.65) * 0.22 : 0.0;
		float band = smoothstep(0.18, 0.02, abs(fract(diag * 0.85 + sweep + 0.5) - 0.5));
		float rim_foil = smoothstep(0.32, 0.05, abs(uv.x - 0.5 + pointer_tilt.x * 0.18)) * 0.10;
		vec3 foil_mix = mix(holo_color.rgb, vec3(1.0, 0.98, 0.90), 0.55);
		col.rgb += foil_mix * (band * 0.22 + rim_foil) * (1.0 - split_fly * 0.8);
	}

	// Razor-bright comic energy seam pouring out along the active tear cut
	if (detail >= 1 && tear_progress > 0.01 && body_mask_alpha > 0.20) {
		float cut_open = smoothstep(tear_progress + 0.05, tear_progress - 0.08, uv.x);
		float dy = abs(uv.y - seam_y);
		float slit = exp(-dy * (48.0 - split_fly * 22.0)) * cut_open;
		float front_spark = exp(-length(vec2((uv.x - tear_progress) * 3.0, dy * 14.0)) * 5.2);
		float burst = (slit * 0.85 + front_spark * 1.15) * clamp(1.0 - split_fly * 0.9, 0.0, 1.0);
		vec3 glow_col = mix(seam_glow_color.rgb, vec3(1.0, 0.98, 0.90), clamp(burst * 0.72, 0.0, 1.0));
		col.rgb = max(col.rgb, glow_col * min(1.0, burst * 1.2));
		col.a = max(col.a, clamp(burst * 0.92, 0.0, 1.0));
	}

	COLOR = col * COLOR;
}
