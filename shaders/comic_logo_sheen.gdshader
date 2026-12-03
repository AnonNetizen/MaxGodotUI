shader_type canvas_item;
render_mode unshaded;

uniform float time_sec = 0.0;
uniform int detail = 2;
uniform vec4 sheen_color : source_color = vec4(1.0, 0.965, 0.80, 1.0);
uniform vec4 glow_color : source_color = vec4(1.0, 0.72, 0.25, 1.0);

void fragment() {
	vec4 tex = texture(TEXTURE, UV) * COLOR;
	if (tex.a <= 0.01) {
		COLOR = vec4(0.0);
	} else {
		vec3 col = tex.rgb;
		if (detail >= 2) {
			float cyc = mod(time_sec, 4.4);
			float diag = UV.x * 1.15 - UV.y * 0.42;
			// Crisp oblique metallic glint sweeping strictly inside painted alpha silhouette
			float sweep_pos = -0.35 + (cyc / 0.85) * 1.85;
			float sweep_active = step(cyc, 0.85);
			float band = smoothstep(0.11, 0.02, abs(diag - sweep_pos)) * sweep_active;
			float bright_mask = smoothstep(0.28, 0.62, max(tex.r, tex.g));
			float breath = 0.5 + 0.5 * sin(time_sec * 1.6);
			col += sheen_color.rgb * band * bright_mask * 0.44;
			col += glow_color.rgb * bright_mask * (0.04 * breath);
		}
		COLOR = vec4(col, tex.a);
	}
}
