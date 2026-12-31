#version 450
layout(binding=0) uniform View { vec4 camera; vec4 time; };
layout(binding=1) uniform texture2D scene;
layout(binding=11) uniform sampler pointSampler;
layout(location=0) in vec2 uv;
layout(location=0) out vec4 result;

float hash(vec2 p) {
    vec3 q=fract(p.xyx*vec3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}

float ridge(float x,float seed) {
    float f=fract(x);
    return mix(hash(vec2(floor(x),seed)),hash(vec2(floor(x)+1.,seed)),f);
}

void main() {
    vec4 rock=texture(sampler2D(scene,pointSampler),uv);
    vec2 p=(uv-.5)*vec2(camera.z,1.);
    vec2 sun=vec2(.44,-.30);
    float d=distance(p,sun);
    float horizon=.5-.5*tan(.15)/camera.w;
    float h=uv.y-horizon;
    vec3 peach=vec3(1.,.695,.456);
    vec3 pink=vec3(.93,.43,.43);
    vec3 sky=mix(peach,pink,smoothstep(.0,.125,-h));
    sky=mix(sky,vec3(.224,.24,.492),smoothstep(.08,.34,-h));
    float t=time.x;
    float x=p.x+camera.x*.23;
    float cloud=ridge(uv.y*67.,21.)*.36+ridge(uv.y*185.,71.)*.15+ridge(x*3.+t*.006,17.)*.58;
    sky+=vec3(.23,.16,.08)*smoothstep(.70,.85,cloud);
    sky+=exp(-d*6.)*vec3(.4,.32,.12);
    sky=mix(sky,vec3(1.,.977,.784),1.-smoothstep(.064,.065,d));
    float hills=.053*ridge(x*8.,2.)+.017*ridge(x*33.,3.)+.045*abs(p.x-.4);
    if(h>-hills) sky=mix(sky,vec3(.56,.323,.44),.51);
    if(h>-.72*hills+.014*ridge(x*26.,8.)) sky=mix(sky,vec3(.31,.258,.419),.5);
    if(h>0.) {
        // Project waves onto a horizontal plane. The stippled band follows the setting sun.
        float z=1./(.048+h);
        float sx=p.x*z;
        float row=floor((z+.038*t)*75.);
        float wave=hash(vec2(floor(sx*9.+t*.31+hash(vec2(row,13.))*6.),row));
        float stripe=smoothstep(.92,1.,wave);
        float trail=exp(-abs(p.x-sun.x)*9.);
        vec3 water=mix(vec3(.75,.436,.478),vec3(.13,.39,.49),smoothstep(-.035,.29,h));
        water=mix(water,vec3(.026,.084,.19),smoothstep(.20,.82,h));
        water+=(wave-.5)*.037+stripe*vec3(.12,.16,.17);
        water+=vec3(1.,.55,.225)*trail*(.35+smoothstep(.45,.94,wave))*(1.-smoothstep(.08,.78,h));
        sky=water;
    }
    vec3 rgb=mix(sky,rock.rgb,rock.a);
    rgb*=1.-.13*dot(p,p);
    result=vec4(rgb,1.);
}
