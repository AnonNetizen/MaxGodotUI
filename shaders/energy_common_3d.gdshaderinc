// The two static variants share a world-space field, even across hard normals.
uniform vec4 base_color : source_color = vec4(0.08, 0.12, 0.32, 1.0);
uniform vec4 wash_color : source_color = vec4(0.19, 0.38, 0.60, 1.0);
uniform vec4 flow_color : source_color = vec4(0.05, 0.62, 0.96, 1.0);
uniform vec4 core_color : source_color = vec4(0.46, 0.95, 1.0, 1.0);
uniform vec2 direction = vec2(0.82, -0.57);
uniform float scale_world : hint_range(0.01, 12.0) = 1.0;
uniform float speed = 0.8;
uniform float intensity : hint_range(0.0, 2.0) = 0.55;
uniform float clock = 0.0;
uniform int detail = 2;
uniform float point_spacing : hint_range(0.0, 10.0) = 0.0;
uniform vec4 point_color : source_color = vec4(0.75, 0.92, 1.0, 0.35);
varying vec3 sample_position;
#ifdef ENERGY_FACETS
uniform float pulse_strength : hint_range(0.0, 1.0) = 0.32;
uniform vec4 rim_color : source_color = vec4(0.5, 0.8, 1.0, 0.0);
uniform float rim_power : hint_range(0.5, 12.0) = 3.0;
#endif

void vertex() {
#ifdef ENERGY_FACETS
	sample_position = VERTEX;
#else
	sample_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
#endif
}

float hash(vec2 p) {
	vec3 h = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
	h += dot(h, h.yzx + 33.33);
	return fract((h.x + h.y) * h.z);
}

float noise_at(vec2 p) {
	vec2 c = floor(p), w = fract(p);
	w = w * w * (3.0 - 2.0 * w);
	return mix(mix(hash(c), hash(c + vec2(1.0, 0.0)), w.x),
		mix(hash(c + vec2(0.0, 1.0)), hash(c + 1.0), w.x), w.y);
}

#ifndef ENERGY_FACETS
#include "engraved_stone_3d.gdshaderinc"
#endif

void energy_field(out vec3 ink, out vec3 energy) {
	vec2 axis = direction / max(length(direction), 0.0001);
	vec2 p = vec2(dot(sample_position.xz, axis),
		dot(sample_position.xz, vec2(-axis.y, axis.x)) - sample_position.y * 1.45) / scale_world;
	// Leave the large facets at rest. Only the light underneath them travels.
	float facet = noise_at(p * vec2(0.6, 1.1));
	float strokes = noise_at(p * vec2(1.7, 8.5) + 7.2);
	float wash = 0.69 * facet + 0.17 * strokes + 0.14 * smoothstep(0.51, 0.55, facet + strokes * 0.11);
	ink = mix(base_color.rgb, wash_color.rgb, wash);
	float grain = noise_at(p * vec2(13.0, 60.0));
	ink *= 1.0 + (grain - 0.5) * 0.08 * (1.0 - smoothstep(0.5, 1.5, fwidth(p.y) * 60.0));
	float travel = detail == 2 ? clock * speed / scale_world : 0.0;
	vec2 q = vec2(p.x - travel, p.y);
	float turn = noise_at(q * vec2(0.66, 0.85) + 19.2);
	float band = q.y * 1.55 + turn * 0.89 + 0.21 * sin(q.x * 2.0 + q.y * 0.85);
	float ridge = abs(fract(band) - 0.5);
	float aa = max(fwidth(band), 0.002);
	float taper = noise_at(vec2(q.x * 0.89, q.y * 2.4 + 3.0));
	float gate = smoothstep(0.23, 0.69, taper);
	float veil = 1.0 - smoothstep(0.0, 0.32, ridge);
	float ribbon = 1.0 - smoothstep(0.065 * gate, 0.065 * gate + aa, ridge);
	float thread = 1.0 - smoothstep(0.0, 0.018 + aa, abs(ridge - 0.126));
	// The narrower secondary ribbon shares the velocity, with a different bend.
	float curl = q.y * 1.05 + taper * 0.62 + turn * 0.56 + 0.17 * sin(q.x * 1.3);
	float line = abs(fract(curl) - 0.5);
	float fine = 1.0 - smoothstep(0.009, 0.009 + fwidth(curl), line);
	float trail = 1.0 - smoothstep(0.0, 0.22, line);
	float spark = smoothstep(0.29, 0.74, turn);
	energy = flow_color.rgb * (0.13 * turn + gate * (0.48 * veil + 0.45 * ribbon + 0.23 * thread))
		+ core_color.rgb * spark * (0.36 * trail + 0.51 * fine + 0.28 * gate * ribbon);
}

void fragment() {
	vec3 ink, energy;
#ifndef ENERGY_FACETS
	if (stone_scale > 0.0) {
		vec3 world_normal = mat3(INV_VIEW_MATRIX) * NORMAL;
		engraved_stone(world_normal, ink, energy);
	} else
#endif
	{
		energy_field(ink, energy);
	}
	if (point_spacing > 0.0) {
		// Differentiate the continuous coordinate, before wrapping it at grid lines.
		vec2 cell = sample_position.xz / point_spacing;
		vec2 pixels = (fract(cell) - 0.5) / max(fwidth(cell), vec2(0.0001));
		float coverage = 1.0 - smoothstep(0.85, 2.0, length(pixels));
		ink = mix(ink, point_color.rgb, point_color.a * coverage);
	}
	ALBEDO = ink * COLOR.rgb;
	EMISSION = energy * intensity * COLOR.rgb;
#ifdef ENERGY_FACETS
	// Duplicate a face's phase (cycles) and period (seconds) at its corners.
	float period = UV2.y > 0.0 ? UV2.y : 4.0;
	float pulse = detail == 2 ? pulse_strength * sin(TAU * (UV2.x + clock / period)) : 0.0;
	float rim = pow(1.0 - clamp(dot(normalize(NORMAL), VIEW), 0.0, 1.0), rim_power);
	ALBEDO *= 1.0 + pulse;
	EMISSION = EMISSION * (1.0 + pulse) + rim_color.rgb * rim_color.a * rim;
#endif
	ROUGHNESS = 0.9;
#ifdef ENERGY_OCCLUSION
	if (!IN_SHADOW_PASS && (occlusion_count > 0 || occlusion_plane_settings.y > 0.0)
			&& occlusion_skip(SCREEN_UV * VIEWPORT_SIZE, -VERTEX.z, sample_position, mat3(INV_VIEW_MATRIX) * VIEW)) discard;
#endif
}
