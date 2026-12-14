shader_type spatial;
render_mode unshaded, cull_disabled;
#include "occlusion_3d.gdshaderinc"

varying float world_y;

void vertex() {
	world_y = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y;
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ALPHA = COLOR.a * (1.0 - occlusion_fade(SCREEN_UV * VIEWPORT_SIZE, -VERTEX.z, world_y));
}
