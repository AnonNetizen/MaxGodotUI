shader_type canvas_item;
render_mode unshaded;

uniform vec4 scrim_color : source_color = vec4(0.03, 0.05, 0.11, 0.54);
uniform int cutout_count = 0;
uniform vec4 cutout_0 = vec4(0.0);
uniform vec4 cutout_1 = vec4(0.0);
uniform vec4 cutout_2 = vec4(0.0);
uniform vec4 cutout_3 = vec4(0.0);
uniform float feather = 10.0;
uniform float corner_radius = 12.0;

varying vec2 local_position;

float rounded_box_sdf(vec2 p, vec4 rect, float r) {
    vec2 half_size = max(rect.zw * 0.5, vec2(1.0));
    vec2 center = rect.xy + half_size;
    float clamped_r = clamp(r, 0.0, min(half_size.x, half_size.y));
    vec2 q = abs(p - center) - half_size + clamped_r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - clamped_r;
}

void vertex() {
    local_position = VERTEX;
}

void fragment() {
    float alpha_mask = 1.0;
    if (cutout_count > 0) {
        float d = rounded_box_sdf(local_position, cutout_0, corner_radius);
        if (cutout_count > 1) d = min(d, rounded_box_sdf(local_position, cutout_1, corner_radius));
        if (cutout_count > 2) d = min(d, rounded_box_sdf(local_position, cutout_2, corner_radius));
        if (cutout_count > 3) d = min(d, rounded_box_sdf(local_position, cutout_3, corner_radius));
        alpha_mask = smoothstep(0.0, max(1.0, feather), d);
    }
    COLOR = vec4(scrim_color.rgb, scrim_color.a * alpha_mask);
}
