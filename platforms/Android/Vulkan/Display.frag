#version 450
layout(location=0) in vec2 uv;
layout(binding=1) uniform texture2D hdr;
layout(binding=11) uniform sampler pointSampler;
layout(location=0) out vec4 result;
void main() {
    vec4 tap=texture(sampler2D(hdr,pointSampler),uv);
    vec3 sky=mix(vec3(.018,.056,.118),vec3(.19,.41,.47),smoothstep(.0,.77,uv.y));
    vec3 rgb=mix(sky,tap.rgb,tap.a);
    rgb*=1.-.16*dot(uv-.5,uv-.5);
    vec3 mapped=rgb*(2.51*rgb+.03)/(rgb*(2.43*rgb+.59)+.14);
    result=vec4(pow(clamp(mapped,0.,1.),vec3(1./2.2)),1.);
}
