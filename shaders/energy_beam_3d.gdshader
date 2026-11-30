shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled;

uniform vec4 beam_color : source_color = vec4(0.0, 0.94, 1.0, 1.0);
uniform float life_alpha : hint_range(0.0, 1.0) = 1.0;
uniform float time_sec = 0.0;
uniform float is_ring : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	if (is_ring > 0.5) {
		float r = length(UV - 0.5) * 2.0;
		float expand = 1.0 - life_alpha;
		float target_r = mix(0.18, 0.92, expand);
		float ring = smoothstep(0.11, 0.01, abs(r - target_r));
		float inner = smoothstep(0.05, 0.0, abs(r - target_r));
		vec3 col = beam_color.rgb * ring * 1.2 + vec3(1.0) * inner * 0.9;
		ALBEDO = col;
		ALPHA = clamp((ring + inner) * life_alpha, 0.0, 1.0);
	} else {
		float along = 1.0 - UV.y;
		float jitter = sin(along * 26.0 - time_sec * 36.0) * 0.065 + sin(along * 52.0 + time_sec * 24.0) * 0.025;
		float center_dist = abs((UV.x - 0.5) + jitter);

		float end_fade = smoothstep(0.0, 0.10, along) * smoothstep(1.0, 0.90, along);
		float core = exp(-center_dist * 18.0);
		float aura = exp(-center_dist * 6.5) * 0.72;
		float travel = exp(-abs(along - (1.0 - life_alpha)) * 7.5) * 0.90;

		vec3 col = beam_color.rgb * (aura + travel) + vec3(1.0, 0.98, 0.94) * core * (1.2 + travel);
		float alpha = clamp((core + aura * 0.85) * end_fade * life_alpha, 0.0, 1.0);
		ALBEDO = col;
		ALPHA = alpha;
	}
}
