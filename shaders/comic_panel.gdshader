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

// 0.8.0 optional chromatic pop extensions (zero/transparent = exact 0.7.0 behavior).
uniform float skew_x = 0.0;
uniform vec2 shadow_offset = vec2(0.0, 0.0);
uniform vec4 shadow_color_a : source_color = vec4(0.0, 0.0, 0.0, 0.0);
uniform vec4 shadow_color_b : source_color = vec4(0.0, 0.0, 0.0, 0.0);
uniform vec4 halftone_color : source_color = vec4(0.0, 0.0, 0.0, 0.0);
uniform int halftone_mode = 0;

// 0.10.0 Bold Comic Illustration extensions (0 / transparent = exact 0.8.0 behavior).
uniform int cel_style = 0;
uniform float inner_trim_width = 0.0;
uniform vec4 inner_trim_color : source_color = vec4(0.0, 0.0, 0.0, 0.0);

float sd_panel(vec2 p, vec2 center, vec2 half_sz, float skew, float cut) {
    vec2 q = p - center;
    q.x += q.y * skew;
    vec2 ap = abs(q);
    float box_d = max(ap.x - half_sz.x, ap.y - half_sz.y);
    float diag_d = ((ap.x + ap.y) - (half_sz.x + half_sz.y - cut)) * 0.70710678;
    return mix(box_d, max(box_d, diag_d), step(0.5, cut));
}

void fragment() {
    vec2 safe_size = max(rect_size, vec2(4.0));
    vec2 p = UV * safe_size;

    bool has_b = shadow_color_b.a > 0.005;
    bool has_a = shadow_color_a.a > 0.005;
    vec2 res_tl = (has_a || has_b) ? max(-shadow_offset, vec2(0.0)) : vec2(0.0);
    vec2 res_br = (has_a || has_b) ? max(shadow_offset, vec2(0.0)) : vec2(0.0);

    vec2 inner_size = max(safe_size - res_tl - res_br, vec2(4.0));
    vec2 half_size = inner_size * 0.5;
    float skew_pad = abs(skew_x) * half_size.y;
    vec2 body_half = vec2(max(half_size.x - skew_pad, 2.0), half_size.y);
    vec2 center = res_tl + half_size;

    float d_main = sd_panel(p, center, body_half, skew_x, cut_size);
    float aa = max(fwidth(d_main), 0.75);
    float main_mask = 1.0 - smoothstep(-aa, aa, d_main);

    vec3 premul = vec3(0.0);
    float total_a = 0.0;
    if (has_b) {
        float d_b = sd_panel(p - shadow_offset, center, body_half, skew_x, cut_size);
        float mb = (1.0 - smoothstep(-aa, aa, d_b)) * shadow_color_b.a;
        premul = shadow_color_b.rgb * mb;
        total_a = mb;
    }
    if (has_a) {
        vec2 off_a = has_b ? shadow_offset * 0.52 : shadow_offset;
        float d_a = sd_panel(p - off_a, center, body_half, skew_x, cut_size);
        float ma = (1.0 - smoothstep(-aa, aa, d_a)) * shadow_color_a.a;
        premul = shadow_color_a.rgb * ma + premul * (1.0 - ma);
        total_a = ma + total_a * (1.0 - ma);
    }

    if (main_mask > 0.001) {
        vec2 local_uv = clamp((p - (center - half_size)) / inner_size, vec2(0.0), vec2(1.0));
        vec3 base_rgb;
        if (cel_style == 1) {
            float top_step = step(local_uv.y, 0.13);
            float bot_step = step(0.87, local_uv.y);
            base_rgb = fill_color.rgb;
            base_rgb = mix(base_rgb, fill_color.rgb * 1.24 + vec3(0.025), top_step);
            base_rgb = mix(base_rgb, fill_color.rgb * 0.72, bot_step);
            if (detail >= 1) {
                float corner_hatch = smoothstep(1.38, 1.85, local_uv.x + local_uv.y);
                float hatch_line = step(0.80, fract((p.x + p.y) * 0.12));
                base_rgb = mix(base_rgb, ink_color.rgb, corner_hatch * hatch_line * 0.42);
            }
        } else {
            base_rgb = mix(fill_color.rgb * 1.08, fill_color.rgb * 0.86, local_uv.y);

            // Top luminous comic bevel highlight inside ink frame.
            float inner_d = d_main + border_width;
            float bevel = (1.0 - smoothstep(0.0, 2.5, abs(inner_d + 1.2))) * smoothstep(0.32, 0.0, local_uv.y);
            base_rgb = mix(base_rgb, mix(accent_color.rgb, vec3(1.0), 0.35), bevel * 0.70);
        }

        if (detail >= 1 && halftone_strength > 0.001) {
            float cell_size = max(halftone_scale, 4.0);
            vec2 rot_p = vec2(p.x * 0.7071 - p.y * 0.7071, p.x * 0.7071 + p.y * 0.7071);
            vec2 cell = fract(rot_p / cell_size) - 0.5;
            float zone;
            if (halftone_mode == 1) {
                float d1 = smoothstep(0.18, 0.96, local_uv.x * 0.62 + (1.0 - local_uv.y) * 0.58);
                float d2 = smoothstep(0.24, 0.96, (1.0 - local_uv.x) * 0.54 + local_uv.y * 0.62);
                zone = clamp(max(d1, d2 * 0.85), 0.14, 1.0);
            } else if (halftone_mode == 2) {
                zone = clamp(smoothstep(0.05, 0.95, local_uv.y * 0.85 + local_uv.x * 0.25), 0.0, 1.0);
            } else {
                float corner_tr = smoothstep(0.45, 0.95, local_uv.x * 0.65 + (1.0 - local_uv.y) * 0.55);
                float corner_bl = smoothstep(0.45, 0.95, (1.0 - local_uv.x) * 0.55 + local_uv.y * 0.65);
                zone = clamp(max(corner_tr, corner_bl * 0.75), 0.0, 1.0);
            }
            float dot_r = 0.37 * zone;
            float dot_mask = 1.0 - smoothstep(dot_r - 0.08, dot_r + 0.08, length(cell));
            vec3 ht_col = halftone_color.a > 0.005
                ? halftone_color.rgb
                : (accent_color.rgb * 0.72 + ink_color.rgb * 0.28);
            base_rgb = mix(base_rgb, ht_col, dot_mask * halftone_strength * zone);
        }

        if (detail == 2 && sheen_progress >= -0.05 && sheen_progress <= 1.05) {
            float sweep = local_uv.x * 0.78 + local_uv.y * 0.22;
            float band = exp(-pow((sweep - sheen_progress) * 9.5, 2.0));
            base_rgb += mix(accent_color.rgb, vec3(1.0), 0.62) * band * 0.28;
        }

        if (inner_trim_width > 0.05 && inner_trim_color.a > 0.005) {
            float trim_outer = -border_width - 1.2;
            float trim_inner = trim_outer - inner_trim_width;
            float trim_mask = smoothstep(trim_inner - aa, trim_inner + aa, d_main) * (1.0 - smoothstep(trim_outer - aa, trim_outer + aa, d_main));
            base_rgb = mix(base_rgb, inner_trim_color.rgb, trim_mask * inner_trim_color.a);
        }

        float border_mask = smoothstep(-border_width - aa, -border_width + aa, d_main);
        vec3 body_rgb = mix(base_rgb, ink_color.rgb, border_mask * ink_color.a);
        float body_a = mix(fill_color.a, ink_color.a, border_mask) * main_mask;

        premul = body_rgb * body_a + premul * (1.0 - body_a);
        total_a = body_a + total_a * (1.0 - body_a);
    }

    vec3 final_rgb = total_a > 0.001 ? premul / total_a : vec3(0.0);
    COLOR = vec4(final_rgb * COLOR.rgb, total_a * COLOR.a);
}
