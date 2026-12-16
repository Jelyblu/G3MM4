// URP's Vignette override (non-rounded), drawn as a full-screen multiply over the world.
// Unity scales intensity by 3 and smoothness by 5 before this formula (VignetteParams2).
shader_type canvas_item;
render_mode blend_mul, unshaded;

uniform vec4 vignette_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform vec2 center = vec2(0.5, 0.5);
uniform float intensity : hint_range(0.0, 1.0) = 0.38;
uniform float smoothness : hint_range(0.01, 1.0) = 0.5;

void fragment() {
	vec2 dist = abs(UV - center) * intensity * 3.0;
	float factor = pow(clamp(1.0 - dot(dist, dist), 0.0, 1.0), smoothness * 5.0);
	COLOR = vec4(mix(vignette_color.rgb, vec3(1.0), factor), 1.0);
}
