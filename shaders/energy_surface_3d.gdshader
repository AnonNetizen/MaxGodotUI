shader_type spatial;
render_mode diffuse_toon, specular_disabled, cull_back;
#include "occlusion_3d.gdshaderinc"
#define ENERGY_OCCLUSION
#include "energy_common_3d.gdshaderinc"
