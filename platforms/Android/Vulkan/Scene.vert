#version 450
#include "Scene.glsl"
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=0) out vec3 world;
layout(location=1) out vec3 surfaceNormal;
layout(location=2) out vec3 lightPosition;

void main() {
    vec4 p=scene.model*vec4(position,1);
    world=p.xyz;
    surfaceNormal=mat3(scene.normalMatrix)*normal;
    vec4 q=scene.sunProjection*p;
    lightPosition=q.xyz/q.w*vec3(.5,-.5,1)+vec3(.5,.5,0);
    gl_Position=scene.viewProjection*p;
    gl_Position.y=-gl_Position.y;
}
