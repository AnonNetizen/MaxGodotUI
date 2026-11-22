shader_type canvas_item;
render_mode unshaded;

uniform float clock = 0.0;
uniform int detail = 2;
uniform vec4 primary_color : source_color = vec4(0.0, 1.0, 0.95, 1.0);
uniform vec4 secondary_color : source_color = vec4(1.0, 0.90, 0.16, 1.0);
uniform vec4 accent_color : source_color = vec4(1.0, 0.14, 0.49, 1.0);
uniform int fx_style = 0;
uniform float speed = 1.4;
uniform float intensity = 1.0;
uniform float seed = 3.0;

void fragment() {
    if (detail <= 0) {
        if (fx_style == 2) {
            // Detail Off still keeps a crisp subtle static highlight strip on counters/catwalks.
            float edge = smoothstep(0.0, 0.2, UV.y) * (1.0 - smoothstep(0.8, 1.0, UV.y));
            COLOR = vec4(mix(primary_color.rgb, secondary_color.rgb, UV.x) * COLOR.rgb, edge * 0.65 * intensity * COLOR.a);
        } else {
            COLOR = vec4(0.0);
        }
    } else {
        float t = detail == 2 ? clock : 0.0;
        vec3 col = vec3(0.0);
        float alpha = 0.0;

        if (fx_style == 0) {
            // Tapered comic plasma thruster plume shooting from x=0 (nozzle) toward x=1 (tail) + shock rings.
            float x = UV.x;
            float y = abs(UV.y - 0.5) * 2.0;
            float flicker = detail == 2
                ? 1.0 + 0.11 * sin(x * 16.0 - t * 18.0 * speed + seed) + 0.06 * sin(x * 29.0 - t * 27.0 * speed)
                : 1.0;
            float half_h = mix(0.68, 0.04, pow(x, 0.72)) * flicker;
            float tail_fade = (1.0 - smoothstep(0.55, 0.98, x)) * smoothstep(0.0, 0.05, x);

            float outer_mask = (1.0 - smoothstep(half_h - 0.08, half_h + 0.08, y)) * tail_fade;
            float mid_mask = (1.0 - smoothstep(half_h * 0.62 - 0.06, half_h * 0.62 + 0.06, y)) * (1.0 - smoothstep(0.38, 0.80, x));
            float core_mask = (1.0 - smoothstep(half_h * 0.30 - 0.04, half_h * 0.30 + 0.04, y)) * (1.0 - smoothstep(0.18, 0.52, x));

            // Two comic plasma shock rings traveling down the jet stream.
            float rings = 0.0;
            for (int i = 0; i < 2; i++) {
                float p = fract(t * 0.85 * speed + float(i) * 0.5 + seed * 0.1);
                float rx = mix(0.08, 0.78, p);
                float ry_rad = mix(0.38, 0.72, p);
                float dx = abs(x - rx) * 5.2;
                float dy = abs(y / max(ry_rad, 0.1) - 1.0) * 1.4;
                float ring_d = length(vec2(dx, dy));
                rings = max(rings, (1.0 - smoothstep(0.16, 0.32, ring_d)) * (1.0 - p));
            }

            alpha = clamp(max(outer_mask * 0.92, rings * 0.88) * intensity, 0.0, 1.0);
            col = primary_color.rgb;
            col = mix(col, secondary_color.rgb, clamp(mid_mask * 1.1, 0.0, 1.0));
            col = mix(col, vec3(1.0), clamp(core_mask * 1.2 + rings * 0.35, 0.0, 1.0));
            col = mix(col, accent_color.rgb, clamp(rings * (1.0 - mid_mask) * 0.85, 0.0, 1.0));
        } else if (fx_style == 1) {
            // Rising vertical holographic light pillar (repair bay & treasure vault).
            float x = abs(UV.x - 0.5) * 2.0;
            float y = UV.y; // 0 top, 1 base
            float width = mix(0.58, 0.86, y);
            float shaft = exp(-pow(x / max(width, 0.1), 2.0) * 2.6);
            float v_fade = smoothstep(0.02, 0.25, y) * (1.0 - smoothstep(0.92, 1.0, y));

            float scroll = sin((y * 12.0 + t * 2.2 * speed) * 3.14159);
            float ribs = 0.78 + 0.22 * smoothstep(-0.3, 0.8, scroll);
            float inner_beam = exp(-pow(x / 0.28, 2.0) * 3.5) * v_fade;
            float base_flare = exp(-pow((1.0 - y) * 6.5, 2.0) - pow(x * 1.35, 2.0));

            alpha = clamp((shaft * v_fade * 0.56 * ribs + inner_beam * 0.32 + base_flare * 0.45) * intensity, 0.0, 0.95);
            col = mix(primary_color.rgb, secondary_color.rgb, clamp(inner_beam + base_flare * 0.8, 0.0, 1.0));
            col = mix(col, vec3(1.0), clamp(base_flare * 0.55 + inner_beam * 0.35, 0.0, 1.0));
        } else if (fx_style == 2) {
            // Horizontal scrolling wave energy strip along catwalks & counters.
            float cap_x = smoothstep(0.0, 0.03, UV.x) * (1.0 - smoothstep(0.97, 1.0, UV.x));
            float cap_y = smoothstep(0.0, 0.16, UV.y) * (1.0 - smoothstep(0.84, 1.0, UV.y));
            float inside = cap_x * cap_y;
            float wave = 0.5 + 0.5 * sin((UV.x * 3.2 - t * 0.95 * speed + seed) * 6.283185);
            float glint = pow(max(0.0, sin((UV.x * 1.4 - t * 0.65 * speed) * 6.283185)), 6.0);

            col = mix(primary_color.rgb, secondary_color.rgb, wave);
            col = mix(col, vec3(1.0), glint * 0.72);
            alpha = clamp(inside * (0.85 + 0.15 * glint) * intensity, 0.0, 1.0);
        } else {
            // Sweeping laser calibration curtain (deck-armory).
            float scan_y = 0.5 + 0.38 * sin(t * 1.15 * speed + seed);
            float dist = abs(UV.y - scan_y);
            float beam = exp(-dist * 34.0);
            float line = 1.0 - smoothstep(0.008, 0.022, dist);
            float side_mask = smoothstep(0.0, 0.12, UV.x) * (1.0 - smoothstep(0.88, 1.0, UV.x));
            float wake = smoothstep(0.18, 0.0, UV.y - scan_y) * step(scan_y - 0.18, UV.y) * 0.25;

            alpha = clamp((beam * 0.52 + line * 0.85 + wake) * side_mask * intensity, 0.0, 0.92);
            col = mix(primary_color.rgb, vec3(1.0), line * 0.75);
        }

        COLOR = vec4(col * COLOR.rgb, alpha * COLOR.a);
    }
}
