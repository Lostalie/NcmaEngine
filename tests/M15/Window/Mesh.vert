#version 450
layout(binding=0) uniform View { vec4 camera; vec4 time; };
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=3) in vec4 tint;
layout(location=0) out vec4 color;
layout(location=1) out float altitude;
layout(location=2) out vec2 ground;
void main() {
    ground=position.xz;
    altitude=position.y;
    // camera = yaw, distance, screen aspect, vertical half field tangent
    float c=cos(camera.x), s=sin(camera.x);
    mat2 turn=mat2(c,-s,s,c);
    vec3 p=position-vec3(0,2.15,0);
    p.xz=turn*p.xz;
    const float pitch=.15;
    float y=p.y*cos(pitch)-p.z*sin(pitch);
    float z=camera.y-p.z*cos(pitch)-p.y*sin(pitch);
    gl_Position=vec4(p.x/(camera.z*camera.w),-y/camera.w,(z-.2)*1.005,z);
    vec3 n=normal;
    n.xz=turn*n.xz;
    float sun=max(dot(n,normalize(vec3(.85,.52,-.40))),0.);
    float bounce=max(dot(n,normalize(vec3(-.65,.8,.42))),0.);
    vec3 light=vec3(.56,.59,.73)+sun*vec3(.73,.48,.23)+bounce*vec3(.25,.25,.22);
    color=vec4(tint.rgb*mix(light,vec3(1),tint.a),1.);
}
