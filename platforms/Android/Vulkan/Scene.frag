#version 450
#include "Scene.glsl"
layout(binding=7) uniform texture2D shadowMap;
layout(binding=17) uniform sampler shadowSampler;
layout(location=0) in vec3 world;
layout(location=1) in vec3 surfaceNormal;
layout(location=2) in vec3 lightPosition;
layout(location=0) out vec4 color;

float visibility(float cosine) {
    if(scene.eyeShadow.w==0. || cosine<=0. || any(lessThan(lightPosition,vec3(0))) ||
       any(greaterThan(lightPosition,vec3(1)))) return 1.;
    // The shadow volume has twice as much depth as width. Offset the receiver
    // for the farthest tap in the 3x3 footprint to avoid self-shadow stripes.
    float slope=sqrt(max(1.-cosine*cosine,0.))/max(cosine,.2);
    float z=lightPosition.z-scene.eyeShadow.w*(.22+1.08*slope);
    float lit=0.;
    for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++) {
        vec2 p=lightPosition.xy+scene.eyeShadow.w*vec2(i,j);
        lit+=step(z,texture(sampler2D(shadowMap,shadowSampler),p).r);
    }
    return lit/9.;
}

void main() {
    vec3 n=normalize(surfaceNormal), v=normalize(scene.eyeShadow.xyz-world), l=scene.toSun.xyz;
    vec3 base=scene.albedoRoughness.rgb;
    float rough=scene.albedoRoughness.a, metal=scene.emissionMetallic.a;
    float nl=max(dot(n,l),0.);
    float gloss=mix(160.,5.,rough*rough);
    vec3 spec=mix(vec3(.04),base,metal)*((gloss+2.)*.125)*pow(max(dot(normalize(v+l),n),0.),gloss);
    vec3 sky=mix(vec3(.18,.15,.19),vec3(.44,.53,.61),n.y*.5+.5);
    vec3 direct=scene.sunColor.rgb*scene.toSun.w*nl*visibility(nl)*.31831;
    vec3 rgb=base*sky+((1.-metal)*base+spec)*direct+scene.emissionMetallic.rgb;
    rgb+=vec3(.12,.18,.19)*pow(1.-clamp(dot(n,v),0.,1.),4.)*max(n.y,0.);
    float fog=smoothstep(9.,36.,length(scene.eyeShadow.xyz-world));
    color=vec4(mix(rgb,vec3(.065,.18,.25),fog*.76),1.);
}
