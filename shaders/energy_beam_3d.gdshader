shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled;

uniform vec4 beam_color : source_color = vec4(0.0, 0.94, 1.0, 1.0);
uniform float life_alpha : hint_range(0.0, 1.0) = 1.0;
uniform float time_sec = 0.0;
uniform float is_ring : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	if (is_ring > 0.5) {
		// Faceted angular comic impact diamond-octagon shockwave + 4 corner spikes
		vec2 q = (UV - 0.5) * 2.0;
		float oct_d = max(max(abs(q.x), abs(q.y)), (abs(q.x) + abs(q.y)) * 0.70710678);
		float expand = 1.0 - life_alpha;
		float target_r = mix(0.20, 0.90, expand);
		float ring = smoothstep(0.09, 0.015, abs(oct_d - target_r));
		float inner = smoothstep(0.035, 0.005, abs(oct_d - target_r));
		float spikes = (smoothstep(0.045, 0.008, abs(q.x)) + smoothstep(0.045, 0.008, abs(q.y))) * step(target_r * 0.55, oct_d) * step(oct_d, target_r + 0.14);
		vec3 col = beam_color.rgb * (ring * 1.15 + spikes * 0.95) + vec3(1.0, 0.98, 0.92) * inner * 1.05;
		ALBEDO = col;
		ALPHA = clamp((ring + inner + spikes * 0.8) * life_alpha, 0.0, 1.0);
	} else {
		// Jagged graphic lightning bolt polyline with sharp white-hot core & ink-edged silhouette
		float along = 1.0 - UV.y;
		float seg = floor(along * 11.0 + time_sec * 16.0);
		float zig = fract(sin(seg * 91.37) * 43758.5453) - 0.5;
		float zig_next = fract(sin((seg + 1.0) * 91.37) * 43758.5453) - 0.5;
		float bolt_off = mix(zig, zig_next, fract(along * 11.0 + time_sec * 16.0)) * 0.24;
		float center_dist = abs((UV.x - 0.5) + bolt_off);

		float end_fade = smoothstep(0.0, 0.08, along) * smoothstep(1.0, 0.92, along);
		float core = 1.0 - smoothstep(0.032, 0.052, center_dist);
		float band = 1.0 - smoothstep(0.075, 0.115, center_dist);
		float travel = exp(-abs(along - (1.0 - life_alpha)) * 7.5) * 0.95;

		vec3 col = beam_color.rgb * (band * 1.1 + travel) + vec3(1.0, 0.99, 0.94) * core * (1.35 + travel);
		float alpha = clamp(max(core, band * 0.85) * end_fade * life_alpha, 0.0, 1.0);
		ALBEDO = col;
		ALPHA = alpha;
	}
}
