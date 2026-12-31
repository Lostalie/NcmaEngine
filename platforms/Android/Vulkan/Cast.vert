#version 450
#include "Scene.glsl"
layout(location=0) in vec3 position;
void main() {
    gl_Position=scene.sunProjection*scene.model*vec4(position,1);
    gl_Position.y=-gl_Position.y;
}
