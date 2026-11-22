shader_type canvas_item;
render_mode unshaded;

uniform float clock = 0.0;
uniform int detail = 2;
uniform vec4 ink_color : source_color = vec4(0.078, 0.102, 0.290, 1.0);
uniform float outline_width = 0.0;
uniform float crease_strength = 0.0;
uniform float crease_threshold = 0.18;
uniform float halftone_strength = 0.0;
uniform float highlight_dot_strength = 0.0;
uniform float shadow_cutoff = 0.54;
uniform float highlight_cutoff = 0.84;
uniform float dot_pitch = 6.5;
uniform bool screen_space_dots = true;
uniform vec2 layer_size = vec2(1920.0, 1080.0);
uniform float brightness = 1.0;
uniform float saturation = 1.0;
uniform vec4 wash_color : source_color = vec4(0.08, 0.14, 0.30, 1.0);
uniform float wash_strength = 0.0;
uniform float print_offset = 0.0;

varying vec4 modulation;

void vertex() {
    modulation = COLOR;
}

void fragment() {
    vec4 base = texture(TEXTURE, UV);
    vec2 px = TEXTURE_PIXEL_SIZE;
    vec2 uv_min = vec2(0.0005);
    vec2 uv_max = vec2(0.9995);

    vec3 rgb = base.rgb * brightness;
    float luma = dot(rgb, vec3(0.299, 0.587, 0.114));
    rgb = mix(vec3(luma), rgb, saturation);
    rgb = mix(rgb, wash_color.rgb, clamp(wash_strength, 0.0, 1.0));
    rgb = clamp(rgb, vec3(0.0), vec3(1.0));
    float graded_luma = dot(rgb, vec3(0.299, 0.587, 0.114));

    if (detail >= 1 && (halftone_strength > 0.005 || highlight_dot_strength > 0.005) && base.a > 0.15) {
        vec2 dot_coord = screen_space_dots ? FRAGCOORD.xy : (UV * max(layer_size, vec2(64.0)));
        vec2 rot = vec2(dot_coord.x + dot_coord.y, dot_coord.y - dot_coord.x) * 0.70710678;
        vec2 cell = fract(rot / max(dot_pitch, 2.0)) - 0.5;
        float dist = length(cell);
        float aa = max(fwidth(dist), 0.045);

        if (halftone_strength > 0.005) {
            float sf = smoothstep(shadow_cutoff, 0.06, graded_luma);
            float sr = sf * 0.43;
            float sdot = (1.0 - smoothstep(sr - aa, sr + aa, dist)) * step(0.03, sr) * halftone_strength;
            rgb = mix(rgb, ink_color.rgb, clamp(sdot * 0.85, 0.0, 1.0));
        }
        if (highlight_dot_strength > 0.005) {
            float hf = smoothstep(highlight_cutoff, 0.99, graded_luma);
            float hr = hf * 0.28;
            float hdot = (1.0 - smoothstep(hr - aa, hr + aa, dist)) * step(0.03, hr) * highlight_dot_strength;
            rgb = mix(rgb, vec3(1.0), clamp(hdot * 0.55, 0.0, 1.0));
        }
    }

    float crease = 0.0;
    if (detail >= 1 && crease_strength > 0.005 && base.a > 0.25) {
        vec2 cstep = px * 1.35;
        vec3 c_tl = texture(TEXTURE, clamp(UV + vec2(-cstep.x, -cstep.y), uv_min, uv_max)).rgb;
        vec3 c_br = texture(TEXTURE, clamp(UV + vec2( cstep.x,  cstep.y), uv_min, uv_max)).rgb;
        vec3 c_tr = texture(TEXTURE, clamp(UV + vec2( cstep.x, -cstep.y), uv_min, uv_max)).rgb;
        vec3 c_bl = texture(TEXTURE, clamp(UV + vec2(-cstep.x,  cstep.y), uv_min, uv_max)).rgb;
        float edge_mag = length(c_tl - c_br) + length(c_tr - c_bl);
        crease = smoothstep(crease_threshold, crease_threshold + 0.18, edge_mag) * clamp(crease_strength, 0.0, 1.0) * base.a;
        rgb = mix(rgb, ink_color.rgb, crease);
    }

    float ink_a = 0.0;
    if (detail >= 1 && outline_width > 0.05) {
        vec2 ostep = px * outline_width;
        vec2 odiag = ostep * 0.70710678;
        float max_a = 0.0;
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2( ostep.x, 0.0), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2(-ostep.x, 0.0), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2(0.0,  ostep.y), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2(0.0, -ostep.y), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2( odiag.x,  odiag.y), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2(-odiag.x,  odiag.y), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2( odiag.x, -odiag.y), uv_min, uv_max)).a);
        max_a = max(max_a, texture(TEXTURE, clamp(UV + vec2(-odiag.x, -odiag.y), uv_min, uv_max)).a);

        vec2 istep = px * (outline_width * 0.45);
        float min_in_a = 1.0;
        min_in_a = min(min_in_a, texture(TEXTURE, clamp(UV + vec2( istep.x, 0.0), uv_min, uv_max)).a);
        min_in_a = min(min_in_a, texture(TEXTURE, clamp(UV + vec2(-istep.x, 0.0), uv_min, uv_max)).a);
        min_in_a = min(min_in_a, texture(TEXTURE, clamp(UV + vec2(0.0,  istep.y), uv_min, uv_max)).a);
        min_in_a = min(min_in_a, texture(TEXTURE, clamp(UV + vec2(0.0, -istep.y), uv_min, uv_max)).a);

        float outer_mask = smoothstep(0.16, 0.72, max_a) * (1.0 - smoothstep(0.35, 0.85, base.a));
        float inner_mask = (1.0 - smoothstep(0.28, 0.82, min_in_a)) * base.a * 0.75;
        ink_a = clamp(max(outer_mask, inner_mask), 0.0, 1.0);
    }

    float plate_a = 0.0;
    vec3 plate_rgb = vec3(0.0);
    if (detail == 2 && print_offset > 0.05 && outline_width > 0.05) {
        vec2 pstep = px * (outline_width + print_offset);
        float c_a = texture(TEXTURE, clamp(UV + vec2(-pstep.x, 0.0), uv_min, uv_max)).a;
        float m_a = texture(TEXTURE, clamp(UV + vec2( pstep.x, 0.0), uv_min, uv_max)).a;
        vec3 p_col = vec3(0.0);
        float p_w = 0.0;
        if (c_a > 0.2) {
            p_col += vec3(0.0, 0.94, 1.0) * smoothstep(0.2, 0.8, c_a);
            p_w += smoothstep(0.2, 0.8, c_a);
        }
        if (m_a > 0.2) {
            p_col += vec3(1.0, 0.14, 0.49) * smoothstep(0.2, 0.8, m_a);
            p_w += smoothstep(0.2, 0.8, m_a);
        }
        float outside_solid = 1.0 - clamp(max(base.a, ink_a), 0.0, 1.0);
        plate_a = clamp(p_w * 0.42, 0.0, 0.55) * outside_solid;
        plate_rgb = p_w > 0.001 ? clamp(p_col / p_w, vec3(0.0), vec3(1.0)) : vec3(0.0);
    }

    float base_vis = base.a * (1.0 - ink_a);
    vec3 premul = plate_rgb * plate_a + rgb * base_vis + ink_color.rgb * ink_a;
    float out_a = clamp(ink_a + base_vis + plate_a, 0.0, 1.0);
    vec3 out_rgb = out_a > 0.001 ? premul / out_a : vec3(0.0);

    COLOR = vec4(out_rgb * modulation.rgb, out_a * modulation.a);
}
