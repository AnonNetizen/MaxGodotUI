shader_type canvas_item;
render_mode unshaded;

uniform float clock = 0.0;
uniform int detail = 2;
uniform vec4 primary_color : source_color = vec4(0.0, 1.0, 0.95, 1.0);
uniform vec4 secondary_color : source_color = vec4(1.0, 0.90, 0.16, 1.0);
uniform vec4 ink_color : source_color = vec4(0.08, 0.10, 0.29, 1.0);
uniform int ring_style = 0;
uniform float spin_speed = 1.1;
uniform float tilt_y = 0.32;
uniform float glow_strength = 1.0;
uniform float seed = 1.0;

float band_alpha(float d, float target_r, float half_w, float aa) {
    return 1.0 - smoothstep(half_w - aa, half_w + aa, abs(d - target_r));
}

float hex_dist(vec2 p) {
    p = abs(p);
    return max(dot(p, normalize(vec2(1.0, 1.7320508))), p.x);
}

vec2 rot2(vec2 p, float a) {
    float c = cos(a);
    float s = sin(a);
    return vec2(p.x * c - p.y * s, p.x * s + p.y * c);
}

void fragment() {
    if (detail <= 0) {
        COLOR = vec4(0.0);
    } else {
        float t = detail == 2 ? clock : 0.0;
        vec2 centered = (UV - vec2(0.5)) * 2.0;
        float ty = max(tilt_y, 0.18);
        vec3 col = vec3(0.0);
        float alpha = 0.0;

        if (ring_style == 0) {
            // 3D-tilted multi-band orbital holographic ring with counter-rotating segments and nodes.
            vec2 ep = vec2(centered.x, centered.y / ty);
            float r = length(ep);
            float angle = atan(ep.y, ep.x);
            float aa = max(fwidth(r), 0.012);

            float outer_seg = step(0.18, sin(angle * 4.0 + t * spin_speed + seed));
            float outer_band = band_alpha(r, 0.86, 0.026, aa) * outer_seg;

            float core_band = band_alpha(r, 0.72, 0.040, aa);
            float core_rim = band_alpha(r, 0.72, 0.056, aa) * (1.0 - core_band * 0.85);
            float core_glow = exp(-abs(r - 0.72) * 8.5) * 0.42 * glow_strength;

            float inner_seg = step(0.05, sin(angle * 6.0 - t * spin_speed * 1.45 - seed * 1.7));
            float inner_band = band_alpha(r, 0.56, 0.024, aa) * inner_seg;

            // Orbiting beacon pips along the main ring.
            float pips = 0.0;
            float pip_ink = 0.0;
            for (int i = 0; i < 3; i++) {
                float a = t * spin_speed * 1.25 + float(i) * 2.0943951 + seed;
                vec2 pip_pos = vec2(cos(a) * 0.72, sin(a) * 0.72 * ty);
                float pd = length(centered - pip_pos);
                float p_aa = max(fwidth(pd), 0.012);
                pips = max(pips, 1.0 - smoothstep(0.042 - p_aa, 0.042 + p_aa, pd));
                pip_ink = max(pip_ink, 1.0 - smoothstep(0.062 - p_aa, 0.062 + p_aa, pd));
            }

            float shape_a = clamp(max(max(core_band, outer_band), max(inner_band, pip_ink)), 0.0, 1.0);
            alpha = clamp(max(shape_a, core_glow), 0.0, 1.0);

            vec3 ring_col = primary_color.rgb * (core_glow + core_band * 1.15);
            ring_col = mix(ring_col, vec3(1.0), core_band * 0.55);
            ring_col = mix(ring_col, ink_color.rgb, clamp(core_rim * 0.55, 0.0, 0.55));
            ring_col = mix(ring_col, vec3(1.0), outer_band * 0.92);
            ring_col = mix(ring_col, secondary_color.rgb, clamp(inner_band * 0.95, 0.0, 1.0));
            ring_col = mix(ring_col, ink_color.rgb, clamp(pip_ink * (1.0 - pips), 0.0, 1.0));
            ring_col = mix(ring_col, secondary_color.rgb, pips);
            col = ring_col;
        } else if (ring_style == 1) {
            // Twin wide panoramic scan arcs for cockpit/bridge windows.
            float r = length(centered);
            float angle = atan(centered.y, centered.x);
            float aa = max(fwidth(r), 0.010);
            float side_mask = smoothstep(0.32, 0.58, abs(centered.x)) * (1.0 - smoothstep(0.84, 0.98, abs(centered.y)));

            float seg1 = step(-0.25, sin(angle * 10.0 + t * spin_speed + seed));
            float arc1 = band_alpha(r, 0.84, 0.018, aa) * seg1 * side_mask;

            float seg2 = step(0.15, sin(angle * 16.0 - t * spin_speed * 0.85));
            float arc2 = band_alpha(r, 0.74, 0.013, aa) * seg2 * side_mask;

            float glow = exp(-abs(r - 0.84) * 18.0) * 0.25 * glow_strength * side_mask;
            alpha = clamp(max(max(arc1, arc2) * 0.82, glow), 0.0, 0.90);
            col = mix(primary_color.rgb, secondary_color.rgb, clamp(arc2, 0.0, 1.0));
            col = mix(col, vec3(1.0), arc1 * 0.45);
        } else {
            // Double counter-rotating hexagonal lock rings.
            vec2 h1 = rot2(centered, t * spin_speed * 0.45 + seed);
            vec2 h2 = rot2(centered, -t * spin_speed * 0.65 - seed * 0.5);
            float d1 = hex_dist(h1);
            float d2 = hex_dist(h2);
            float aa1 = max(fwidth(d1), 0.010);
            float aa2 = max(fwidth(d2), 0.010);

            float angle1 = atan(h1.y, h1.x);
            float notch1 = step(-0.55, sin(angle1 * 6.0));
            float angle2 = atan(h2.y, h2.x);
            float notch2 = step(-0.45, cos(angle2 * 6.0));

            float ring1 = band_alpha(d1, 0.72, 0.028, aa1) * notch1;
            float ring2 = band_alpha(d2, 0.52, 0.024, aa2) * notch2;
            float aura = (exp(-abs(d1 - 0.72) * 10.0) + exp(-abs(d2 - 0.52) * 12.0)) * 0.28 * glow_strength;

            alpha = clamp(max(max(ring1, ring2), aura), 0.0, 1.0);
            col = mix(primary_color.rgb, secondary_color.rgb, clamp(ring2 / max(ring1 + ring2, 0.001), 0.0, 1.0));
            col = mix(col, vec3(1.0), max(ring1, ring2) * 0.38);
        }

        COLOR = vec4(col * COLOR.rgb, alpha * COLOR.a);
    }
}
