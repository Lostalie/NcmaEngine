#version 450
layout(location=0) in vec4 color;
layout(location=1) in float altitude;
layout(location=2) in vec2 ground;
layout(location=0) out vec4 result;
void main(){
    if(altitude<0.) discard;
    vec3 rgb=color.rgb;
    if(altitude>.80 && altitude<.939) {
        vec2 offset=ground-vec2(.42,-.20);
        float shadow=1.-smoothstep(.84,1.07,length(offset));
        vec2 house=abs(ground-vec2(-1.17,.58))-vec2(.68,.52);
        shadow=max(shadow,1.-smoothstep(.0,.22,length(max(house,0.))));
        rgb*=1.-.48*shadow;
    }
    result=vec4(mix(vec3(.30,.59,.64),rgb,smoothstep(.02,.09,altitude)),1.);
}
