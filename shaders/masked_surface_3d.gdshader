shader_type spatial;
render_mode diffuse_toon, specular_disabled, cull_back;
#include "occlusion_3d.gdshaderinc"

uniform sampler2D albedo_texture : source_color, filter_linear_mipmap_anisotropic, hint_default_white;
uniform vec4 tint : source_color = vec4(1.0);
uniform bool self_lit = false;
varying vec3 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 color = COLOR.rgb * tint.rgb * texture(albedo_texture, UV).rgb;
	ALBEDO = self_lit ? vec3(0.0) : color;
	EMISSION = self_lit ? color : vec3(0.0);
	ROUGHNESS = 0.83;
	if (!IN_SHADOW_PASS && (occlusion_count > 0 || occlusion_plane_settings.y > 0.0)
			&& occlusion_skip(SCREEN_UV * VIEWPORT_SIZE, -VERTEX.z, world_position, mat3(INV_VIEW_MATRIX) * VIEW)) discard;
}
