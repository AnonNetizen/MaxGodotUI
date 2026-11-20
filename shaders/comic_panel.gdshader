shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(300.0, 200.0);
uniform vec4 fill_color : source_color = vec4(0.10, 0.13, 0.21, 0.96);
uniform vec4 accent_color : source_color = vec4(0.23, 0.91, 0.82, 1.0);
uniform vec4 ink_color : source_color = vec4(0.02, 0.03, 0.06, 1.0);
uniform float border_width = 3.5;
uniform float cut_size = 14.0;
uniform float halftone_strength = 0.20;
uniform float halftone_scale = 9.0;
uniform float sheen_progress = -1.0;
uniform int detail = 2;

void fragment() {
    vec2 safe_size = max(rect_size, vec2(4.0));
    vec2 p = UV * safe_size;
    vec2 half_size = safe_size * 0.5;
    vec2 ap = abs(p - half_size);

    float box_d = max(ap.x - half_size.x, ap.y - half_size.y);
    float diag_d = ((ap.x + ap.y) - (half_size.x + half_size.y - cut_size)) * 0.70710678;
    float d = mix(box_d, max(box_d, diag_d), step(0.5, cut_size));

    float aa = max(fwidth(d), 0.5);
    float shape_mask = 1.0 - smoothstep(-aa, aa, d);
    if (shape_mask <= 0.001) {
        COLOR = vec4(0.0);
    } else {
        // Subtle vertical gradient inside panel fill.
        float v_grad = clamp(UV.y, 0.0, 1.0);
        vec3 base_rgb = mix(fill_color.rgb * 1.10, fill_color.rgb * 0.84, v_grad);

        // Top luminous comic bevel highlight inside ink frame.
        float inner_d = d + border_width;
        float bevel = (1.0 - smoothstep(0.0, 2.5, abs(inner_d + 1.2))) * smoothstep(0.28, 0.0, UV.y);
        base_rgb = mix(base_rgb, mix(accent_color.rgb, vec3(1.0), 0.28), bevel * 0.65);

        // Diagonal Ben-Day halftone dots clustered along upper-right & lower-left corners.
        if (detail >= 1 && halftone_strength > 0.001) {
            float cell_size = max(halftone_scale, 4.0);
            vec2 rot_p = vec2(p.x * 0.7071 - p.y * 0.7071, p.x * 0.7071 + p.y * 0.7071);
            vec2 cell = fract(rot_p / cell_size) - 0.5;
            float corner_tr = smoothstep(0.45, 0.95, UV.x * 0.65 + (1.0 - UV.y) * 0.55);
            float corner_bl = smoothstep(0.45, 0.95, (1.0 - UV.x) * 0.55 + UV.y * 0.65);
            float zone = clamp(max(corner_tr, corner_bl * 0.75), 0.0, 1.0);
            float dot_r = 0.34 * zone;
            float dot_mask = 1.0 - smoothstep(dot_r - 0.08, dot_r + 0.08, length(cell));
            base_rgb = mix(base_rgb, accent_color.rgb * 0.72 + ink_color.rgb * 0.28, dot_mask * halftone_strength * zone);
        }

        // Hover / reveal comic sheen sweep across panel.
        if (detail == 2 && sheen_progress >= -0.05 && sheen_progress <= 1.05) {
            float sweep = UV.x * 0.78 + UV.y * 0.22;
            float band = exp(-pow((sweep - sheen_progress) * 9.5, 2.0));
            base_rgb += mix(accent_color.rgb, vec3(1.0), 0.55) * band * 0.24;
        }

        float border_mask = smoothstep(-border_width - aa, -border_width + aa, d);
        vec3 final_rgb = mix(base_rgb, ink_color.rgb, border_mask * ink_color.a);
        float final_a = mix(fill_color.a, ink_color.a, border_mask) * shape_mask * COLOR.a;
        COLOR = vec4(final_rgb * COLOR.rgb, final_a);
    }
}
