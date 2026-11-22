shader_type canvas_item;
render_mode unshaded;

uniform float clock = 0.0;
uniform int detail = 2;
uniform vec4 primary_color : source_color = vec4(1.0, 0.14, 0.49, 1.0);
uniform vec4 secondary_color : source_color = vec4(1.0, 0.90, 0.16, 1.0);
uniform int fx_style = 0;
uniform float speed = 2.4;
uniform float phase = 0.0;
uniform float intensity = 1.0;

float hash21(vec2 p) {
    p = fract(p * vec2(234.34, 435.345) + phase * 0.17);
    p += dot(p, p + 34.23);
    return fract(p.x * p.y);
}

float star4(vec2 p, float radius) {
    vec2 ap = abs(p);
    float d = min(ap.x + ap.y * 2.8, ap.y + ap.x * 2.8);
    float aa = max(fwidth(d), 0.015);
    return 1.0 - smoothstep(radius * 0.36 - aa, radius * 0.36 + aa, d) * step(radius * 0.01, length(p));
}

void fragment() {
    if (detail <= 0) {
        COLOR = vec4(0.0);
    } else {
        float t = detail == 2 ? clock : 0.0;
        vec3 col = vec3(0.0);
        float alpha = 0.0;

        if (fx_style == 0) {
            // Pulsing docking beacon + 4-point comic lens flare.
            vec2 p = (UV - vec2(0.5)) * 2.0;
            float d = length(p);
            float pulse = detail == 2 ? 0.72 + 0.28 * sin(t * speed + phase * 6.2831) : 0.85;
            float halo = exp(-d * (3.8 - 0.9 * pulse)) * 0.70;
            float flare = star4(p, 0.42 + 0.24 * pulse);
            float core = 1.0 - smoothstep(0.10, 0.18, d);

            alpha = clamp((halo + flare * 0.90 + core) * intensity, 0.0, 1.0);
            col = mix(primary_color.rgb, secondary_color.rgb, clamp(halo * 0.85, 0.0, 1.0));
            col = mix(col, vec3(1.0), clamp(flare * 0.75 + core, 0.0, 1.0));
        } else if (fx_style == 1) {
            // Deterministic grid of twinkling 4-point comic starbursts.
            vec2 grid = UV * vec2(12.0, 5.5);
            vec2 cell = floor(grid);
            vec2 local = fract(grid) - 0.5;
            float rnd = hash21(cell);
            if (rnd > 0.76) {
                vec2 jitter = vec2(hash21(cell + 13.1), hash21(cell + 79.3)) - 0.5;
                vec2 q = local - jitter * 0.52;
                float pulse = detail == 2 ? 0.55 + 0.45 * sin(t * speed * (0.8 + rnd) + rnd * 19.0) : 0.80;
                float r = mix(0.16, 0.34, fract(rnd * 7.3)) * pulse;
                float s = max(star4(q, r), 0.0) * smoothstep(0.45, 0.10, length(q));
                alpha = clamp(s * intensity, 0.0, 0.95);
                col = mix(vec3(1.0), secondary_color.rgb, step(0.88, rnd) * 0.7);
            }
        } else if (fx_style == 2) {
            // Expanding concentric radar ping arcs emitting upward from bottom-center origin.
            vec2 origin = vec2(0.5, 0.92);
            vec2 d = UV - origin;
            float r = length(d);
            float cone = smoothstep(0.45, 0.75, -d.y / max(r, 0.001));
            float arcs = 0.0;
            for (int i = 0; i < 2; i++) {
                float prog = fract(t * 0.55 * speed + float(i) * 0.5 + phase);
                float ring_r = mix(0.10, 0.88, prog);
                float dist = abs(r - ring_r);
                float aa = max(fwidth(dist), 0.012);
                arcs = max(arcs, (1.0 - smoothstep(0.024 - aa, 0.024 + aa, dist)) * (1.0 - prog));
            }
            float sweep = exp(-r * 2.2) * cone * 0.22;
            alpha = clamp((arcs * cone + sweep) * intensity, 0.0, 0.95);
            col = mix(primary_color.rgb, vec3(1.0), clamp(arcs * 0.55, 0.0, 1.0));
        } else {
            // Periodic comic electric arc sparks (repair cradle arms).
            float cycle = fract(t * 0.42 * speed + phase);
            float active = detail == 2 ? smoothstep(0.0, 0.04, cycle) * (1.0 - smoothstep(0.18, 0.30, cycle)) : 0.45;
            if (active > 0.01) {
                vec2 p = UV - vec2(0.5);
                float snap = detail == 2 ? floor(t * 16.0) * 0.37 : 1.0;
                float jag1 = sin(p.x * 26.0 + snap * 7.0 + phase * 11.0) * 0.11;
                float jag2 = cos(p.x * 38.0 - snap * 13.0) * 0.08;
                float bolt1 = 1.0 - smoothstep(0.015, 0.045, abs(p.y - jag1));
                float bolt2 = 1.0 - smoothstep(0.012, 0.040, abs(p.y + jag2 - 0.04));
                float x_mask = 1.0 - smoothstep(0.28, 0.48, abs(p.x));
                float flash = exp(-length(p) * 5.5) * 0.65;
                alpha = clamp((max(bolt1, bolt2) * x_mask + flash) * active * intensity, 0.0, 1.0);
                col = mix(primary_color.rgb, secondary_color.rgb, clamp(bolt2, 0.0, 1.0));
                col = mix(col, vec3(1.0), clamp(max(bolt1, bolt2) * x_mask * 0.75, 0.0, 1.0));
            }
        }

        COLOR = vec4(col * COLOR.rgb, alpha * COLOR.a);
    }
}
