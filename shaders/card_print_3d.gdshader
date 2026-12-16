shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2D print_texture : source_color, filter_linear, repeat_disable;
uniform vec4 glint : source_color = vec4(1.0, 0.97, 0.87, 0.46);

void fragment() {
    vec3 ink = texture(print_texture, UV).rgb;
    // The reflection sweeps diagonally as the face turns. At rest the ink is unchanged.
    float angle = abs(NORMAL.x);
    float line = UV.x + UV.y * 0.35 - (angle * 1.76 - 0.22);
    float gloss = 1.0 - smoothstep(0.025, 0.18, abs(line));
    ALBEDO = mix(ink * (1.0 - 0.16 * angle), glint.rgb, gloss * glint.a);
}
