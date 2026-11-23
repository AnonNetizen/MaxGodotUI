shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_origin = vec2(0.0);
uniform vec2 rect_size = vec2(184.0, 260.0);
uniform float radius = 4.0;
uniform vec4 ink : source_color = vec4(1.0);
uniform float line_width = 2.0;
uniform float glow_width = 8.0;
uniform float glow_opacity = 0.3;
uniform float corner_length = 0.0;
uniform float brightness = 1.0;
uniform float ink_backing = 0.0;
uniform float core_boost = 0.0;
uniform float flow_speed = 0.0;
uniform float inner_bleed = 0.0;
uniform float clock = 0.0;
varying vec2 local_position;

void vertex() { local_position = VERTEX; }

void fragment() {
    vec4 tint = COLOR;
    vec2 half_size = rect_size * 0.5;
    vec2 p = local_position - rect_origin - half_size;
    float r = clamp(radius, 0.0, min(half_size.x, half_size.y));
    vec2 q = abs(p) - half_size + r;
    float distance = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
    float aa = max(fwidth(distance), 0.35);
    // Optional inner_bleed hugs the dark outer frame cleanly while keeping art/text untouched.
    float edge_start = -inner_bleed;
    float exterior = smoothstep(edge_start - aa * 0.5, edge_start + aa * 0.5, distance);
    float rim = 1.0 - smoothstep(line_width - aa, line_width + aa, distance);
    float rim_span = max(line_width + inner_bleed, 1.0);
    float rim_center = 1.0 - clamp(abs(distance - (line_width - inner_bleed) * 0.45) / rim_span, 0.0, 1.0);
    float core = pow(rim_center, 1.4) * rim;
    float halo = 0.0;
    float halo_hot = 0.0;
    if (glow_width > 0.0) {
        float effective_glow = glow_width * (0.85 + 0.15 * brightness);
        float d_out = max(distance - line_width, 0.0);
        float t = clamp(d_out / effective_glow, 0.0, 1.0);
        float window = smoothstep(1.0, 0.72, t);
        float inner_bloom = exp(-t * 3.8) * 0.85;
        float outer_aura = pow(1.0 - t, 1.55) * 0.60;
        halo = clamp((inner_bloom + outer_aura) * window * glow_opacity, 0.0, 1.0);
        halo_hot = exp(-t * 6.5) * window * glow_opacity;
    }
    float angle = atan(p.y, abs(p.x) + abs(p.y) > 0.001 ? p.x : 1.0);
    float wave = 0.5 + 0.5 * sin(angle * 2.0 - clock * flow_speed * 6.2831853);
    float secondary = 0.5 + 0.5 * sin(angle * 3.0 + clock * flow_speed * 4.18879);
    float shimmer = mix(1.0, 0.86 + 0.24 * wave + 0.10 * secondary, step(0.001, flow_speed));
    vec2 corner_distance = half_size - abs(p);
    float at_corner = 1.0 - smoothstep(corner_length - aa, corner_length + aa, max(corner_distance.x, corner_distance.y));
    float bracket = (1.0 - smoothstep(1.35, 1.35 + aa, abs(distance - line_width - 3.5))) * at_corner * step(0.1, corner_length);
    float outer_ink = (1.0 - smoothstep(line_width + 2.4 - aa, line_width + 2.4 + aa, distance)) * (1.0 - rim) * ink_backing;
    float glow_energy = max(max(rim * 0.98, halo), bracket);
    float alpha = max(glow_energy, outer_ink * 0.85) * exterior * ink.a * clamp(brightness * shimmer, 0.0, 1.35);
    float hot = clamp((core * 0.68 + halo_hot * 0.28 + bracket * 0.55) * core_boost + bracket * 0.30 + max(0.0, shimmer - 1.0) * core_boost * 0.6, 0.0, 0.92);
    vec3 color = mix(ink.rgb, vec3(1.0), hot);
    color = mix(color, vec3(0.02, 0.03, 0.06), outer_ink * (1.0 - rim));
    COLOR = vec4(color * tint.rgb, clamp(alpha, 0.0, 1.0) * tint.a);
}
