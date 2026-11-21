shader_type canvas_item;
render_mode unshaded;

uniform vec2 focus = vec2(0.5, 0.5);
uniform vec4 ink_color : source_color = vec4(1.0, 0.74, 0.23, 1.0);
uniform vec4 secondary_ink : source_color = vec4(0.0, 0.0, 0.0, 0.0);
uniform vec4 edge_ink : source_color = vec4(0.02, 0.03, 0.06, 1.0);
uniform float intensity = 0.0;
uniform float clock = 0.0;
uniform float seed = 13.0;
uniform int detail = 2;

float hash11(float p) {
    p = fract(p * 0.1031 + seed * 0.071);
    p *= p + 33.33;
    p *= p + p;
    return fract(p);
}

void fragment() {
    if (detail == 0 || intensity <= 0.001) {
        COLOR = vec4(0.0);
    } else {
        vec2 aspect = vec2(1.7778, 1.0);
        vec2 delta = (UV - focus) * aspect;
        float r = length(delta);
        float angle = atan(delta.y, delta.x);

        float t = detail == 2 ? floor(clock * 14.0) * 0.17 : 0.0;
        float sector_count = 64.0;
        float a_norm = (angle + 3.14159265) / 6.2831853 * sector_count;
        float cell = floor(a_norm);
        float frac_a = fract(a_norm) - 0.5;

        float rnd = hash11(cell + t);
        float width = mix(0.08, 0.42, hash11(cell * 3.1 + 7.0));
        float start_r = mix(0.28, 0.52, rnd);

        // Tapered sharp comic line wedge pointing inward toward focus.
        float dist_past = max(r - start_r, 0.0);
        float radial_mask = smoothstep(start_r, start_r + 0.18, r);
        float wedge_w = width * (0.25 + 0.95 * dist_past);
        float spike = 1.0 - smoothstep(wedge_w * 0.65, wedge_w, abs(frac_a));
        float visible_spoke = step(0.46, rnd);

        float streak = spike * radial_mask * visible_spoke;
        float core_flash = streak * smoothstep(0.62, 0.95, rnd);

        vec3 spoke_col = ink_color.rgb;
        if (secondary_ink.a > 0.005) {
            float alt = mod(cell, 2.0);
            spoke_col = mix(ink_color.rgb, secondary_ink.rgb, alt);
        }

        float edge_vignette = smoothstep(0.55, 1.05, r) * 0.42;
        float alpha = clamp((streak * 0.72 + edge_vignette) * intensity, 0.0, 0.92);
        vec3 col = mix(edge_ink.rgb, spoke_col, clamp(streak * 0.88, 0.0, 1.0));
        col = mix(col, vec3(1.0, 0.97, 0.90), core_flash * 0.65);

        COLOR = vec4(col * COLOR.rgb, alpha * COLOR.a);
    }
}
