#version 450
layout(binding=1) uniform texture2D atlas;
layout(binding=11) uniform sampler linearSampler;
layout(location=0) in vec2 uv;
layout(location=0) out vec4 result;
void main(){
    result=texture(sampler2D(atlas,linearSampler),uv);
}
