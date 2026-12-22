shader_type spatial;
render_mode unshaded, cull_disabled;
#include "occlusion_3d.gdshaderinc"

varying vec3 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ALPHA = COLOR.a * (1.0 - occlusion_fade(SCREEN_UV * VIEWPORT_SIZE, -VERTEX.z, world_position, mat3(INV_VIEW_MATRIX) * VIEW));
}
