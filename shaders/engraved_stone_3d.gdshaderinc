// World-aligned mineral layers with stepped cuts and metallic inlays.
// A zero scale keeps the original uninterrupted energy field.
uniform float stone_scale : hint_range(0.0, 12.0) = 0.0;
uniform float inlay_strength : hint_range(0.0, 1.0) = 1.0;

void engraved_stone(vec3 normal, out vec3 ink, out vec3 energy) {
	vec3 at = sample_position / max(stone_scale, 0.0001);
	bool flat_top = abs(normal.y) > 0.72;
	vec2 p = flat_top ? at.xz : vec2(abs(normal.z) > abs(normal.x) ? at.x : at.z, at.y);
	vec2 along = flat_top ? mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p : p;
	float bed = noise_at(along * vec2(0.83, 2.7));
	float veins = noise_at(along * vec2(3.1, 11.0) + bed * 1.6);
	float grains = hash(floor(p * 87.0));
	float cut = smoothstep(0.49, 0.52, veins * 0.22 + bed * 0.78);
	float tone = 0.54 * bed + 0.20 * veins + 0.26 * cut;
	ink = mix(base_color.rgb, wash_color.rgb, tone);
	float aa = clamp(max(fwidth(p.x), fwidth(p.y)), 0.004, 0.055);
	ink += (grains - 0.5) * max(0.0, 0.058 - aa);
	// Fine fissures follow geological strata rather than mesh boundaries.
	float crack = abs(fract(bed * 1.67 + 0.085 * veins) - 0.5);
	ink *= 1.0 - (1.0 - smoothstep(0.0, 0.028 + aa, crack)) * smoothstep(0.4, 0.72, veins) * 0.47;

	// Each channel rises in two 45-degree ramps. Side spurs terminate
	// in inset diamonds. The plate and moving light share one centreline.
	vec2 size = flat_top ? vec2(3.6, 2.7) : vec2(2.45, 1.33);
	vec2 q = (fract(p / size + vec2(0.42, 0.14)) - 0.5) * size;
	float rise = clamp(0.62 - abs(q.x), 0.0, 0.245) - 0.11;
	float d = abs(q.y - rise);
	float dot_d = abs(q.x) + abs(q.y - 0.135);
	float spur = abs(q.y - rise - 0.093);
	float inset = min(min(d, abs(dot_d - 0.137)), max(spur, 0.58 - abs(q.x)));
	float wear = smoothstep(0.02, 0.71, 0.24 + veins - 0.23 * grains);
	float border = 1.0 - smoothstep(0.049, 0.049 + aa, inset);
	float metal = 1.0 - smoothstep(0.024, 0.024 + aa, inset);
	float core = 1.0 - smoothstep(0.006, 0.006 + aa * 0.85, inset);
	float strength = wear * inlay_strength;
	ink *= 1.0 - border * strength * 0.67;
	ink = mix(ink, mix(wash_color.rgb, core_color.rgb, 0.42), metal * strength * 0.71);
	float travel = detail == 2 ? clock * speed / max(stone_scale, 0.0001) : 0.0;
	float pulse = 0.5 + 0.5 * cos((p.x - travel + 0.58 * p.y) * 2.4);
	float halo = 1.0 - smoothstep(0.012, 0.18, inset);
	energy = strength * (flow_color.rgb * (0.28 * halo + 0.52 * core)
		+ core_color.rgb * pulse * pulse * (0.36 * metal + 0.75 * core));
}
