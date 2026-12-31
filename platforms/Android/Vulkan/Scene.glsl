// System.Numerics row-major matrices are read here as transposed column-major matrices.
layout(std140, binding=0) uniform Scene {
    mat4 viewProjection;
    mat4 sunProjection;
    vec4 eyeShadow;
    vec4 toSun;
    vec4 sunColor;
    mat4 model;
    mat4 normalMatrix;
    vec4 albedoRoughness;
    vec4 emissionMetallic;
} scene;
