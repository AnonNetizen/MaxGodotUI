shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_origin = vec2(0.0);
uniform vec2 rect_size = vec2(360.0, 504.0);
uniform vec4 fill_color : source_color = vec4(1.0, 0.97, 0.91, 1.0);
uniform vec4 border_color : source_color = vec4(0.02, 0.024, 0.047, 1.0);
uniform float radius = 5.0;
uniform vec4 border_widths = vec4(4.0, 4.0, 4.0, 7.0);
uniform bool antialias = true;
varying vec2 local_position;

float sd_round_box(vec2 p, vec2 b, float r) {
    vec2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void vertex() {
    local_position = VERTEX;
}

void fragment() {
    vec2 size = max(rect_size, vec2(4.0));
    vec2 outer_half = size * 0.5;
    vec2 outer_center = rect_origin + outer_half;
    float r_out = clamp(radius, 0.0, min(outer_half.x, outer_half.y));
    float d_out = sd_round_box(local_position - outer_center, outer_half, r_out);

    vec4 bw = max(border_widths, vec4(0.0));
    vec2 inner_min = bw.xy;
    vec2 inner_max = max(inner_min + vec2(1.0), size - bw.zw);
    vec2 inner_half = (inner_max - inner_min) * 0.5;
    vec2 inner_center = rect_origin + (inner_min + inner_max) * 0.5;
    float min_border = min(min(bw.x, bw.y), min(bw.z, bw.w));
    float r_in = clamp(max(0.0, radius - min_border), 0.0, min(inner_half.x, inner_half.y));
    float d_in = sd_round_box(local_position - inner_center, inner_half, r_in);

    float aa_out = antialias ? max(fwidth(d_out) * 0.65, 0.35) : 0.001;
    float aa_in = antialias ? max(fwidth(d_in) * 0.65, 0.35) : 0.001;
    float outer_mask = 1.0 - smoothstep(-aa_out, aa_out, d_out);
    float inner_mask = 1.0 - smoothstep(-aa_in, aa_in, d_in);

    vec3 premul_rgb = mix(border_color.rgb * border_color.a, fill_color.rgb * fill_color.a, inner_mask);
    float combined_a = mix(border_color.a, fill_color.a, inner_mask) * outer_mask;
    vec3 final_rgb = combined_a > 0.001 ? (premul_rgb * outer_mask) / combined_a : vec3(0.0);
    COLOR = vec4(final_rgb * COLOR.rgb, combined_a * COLOR.a);
}
