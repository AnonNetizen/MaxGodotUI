shader_type canvas_item;

uniform float animate : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	float t = animate > 0.5 ? TIME : 0.0;
	float band = floor(UV.y * 16.0);
	float rnd = fract(sin(band * 127.1 + 3.7) * 43758.5453);
	float is_tear = step(0.76, rnd);
	float dir = rnd > 0.88 ? 1.0 : -1.0;
	float pulse = 0.85 + 0.15 * sin(t * 7.5 + band * 1.9);
	vec2 slice_shift = vec2(is_tear * dir * 0.034 * pulse, 0.0);

	vec2 plate_off = vec2(0.016, -0.005) * (0.9 + 0.15 * cos(t * 4.0));
	vec2 uv_r = clamp(UV + plate_off + slice_shift, vec2(0.0), vec2(1.0));
	vec2 uv_g = clamp(UV + slice_shift * 0.35, vec2(0.0), vec2(1.0));
	vec2 uv_b = clamp(UV - plate_off - slice_shift * 0.65, vec2(0.0), vec2(1.0));

	float r = texture(TEXTURE, uv_r).r;
	float g = texture(TEXTURE, uv_g).g;
	float b = texture(TEXTURE, uv_b).b;
	float a = texture(TEXTURE, UV).a;

	vec3 col = vec3(r, g, b);
	// Neon cyan/magenta chromatic separation accent on torn slice edges
	float seam = is_tear * smoothstep(0.35, 0.50, abs(fract(UV.y * 16.0) - 0.5));
	vec3 ink_flash = dir > 0.0 ? vec3(0.0, 0.94, 1.0) : vec3(1.0, 0.12, 0.44);
	col = mix(col, ink_flash, clamp(seam * 0.65 + is_tear * 0.10, 0.0, 0.75));

	COLOR = vec4(col, a);
}
