#include "Context.h"

namespace Ncma::Portable {
namespace {
struct Stage {
    Dispatch& gl;
    GLuint name{};
    void load(GLenum stage,Bytes data,GLuint program) {
        name=gl.CreateShader(stage);
        gl.ShaderBinary(1,&name,GL_SHADER_BINARY_FORMAT_SPIR_V,data.data(),static_cast<GLsizei>(data.size()));
        gl.SpecializeShader(name,"main",0,nullptr,nullptr);
        GLint ok=0;gl.GetShaderiv(name,GL_COMPILE_STATUS,&ok);
        if(!ok){
            char log[1024]{};gl.GetShaderInfoLog(name,sizeof(log),nullptr,log);
            throw Failure(NCMA_UNSUPPORTED_FEATURE,log[0]?log:"OpenGL SPIR-V specialization failed.");
        }
        gl.AttachShader(program,name);
    }
    ~Stage(){if(name)gl.DeleteShader(name);}
};
}
void State::initDraw() {
    gl.CreateVertexArrays(pure?1:4,vaos);
    auto attribute=[&](u32 index,u32 location,GLint components,u32 offset){
        gl.EnableVertexArrayAttrib(vaos[index],location);
        gl.VertexArrayAttribFormat(vaos[index],location,components,GL_FLOAT,GL_FALSE,offset);
        gl.VertexArrayAttribBinding(vaos[index],location,0);
    };
    attribute(0,0,2,0);attribute(0,1,2,8);attribute(0,2,4,16);attribute(0,3,2,32);attribute(0,4,2,40);attribute(0,5,1,48);
    if(!pure){
        attribute(1,0,3,0);attribute(1,1,3,12);attribute(1,2,2,24);attribute(1,3,4,32);
        attribute(2,0,3,0);attribute(2,2,2,24);
        gl.Enable(GL_TEXTURE_CUBE_MAP_SEAMLESS);
    }
    for(u32 i=0;i<4;++i) {
        if(pure&&i!=static_cast<u32>(Sampler::Linear))continue;
        auto& handle=samplers[i];gl.CreateSamplers(1,&handle);
        const bool linear=i>=static_cast<u32>(Sampler::Linear);
        const GLint mode=linear?GL_CLAMP_TO_EDGE:i==static_cast<u32>(Sampler::Shadow)?GL_CLAMP_TO_BORDER:GL_REPEAT;
        gl.SamplerParameteri(handle,GL_TEXTURE_MIN_FILTER,linear?GL_LINEAR_MIPMAP_LINEAR:GL_NEAREST_MIPMAP_NEAREST);
        gl.SamplerParameteri(handle,GL_TEXTURE_MAG_FILTER,linear?GL_LINEAR:GL_NEAREST);
        gl.SamplerParameteri(handle,GL_TEXTURE_WRAP_S,mode);gl.SamplerParameteri(handle,GL_TEXTURE_WRAP_T,mode);
        gl.SamplerParameteri(handle,GL_TEXTURE_WRAP_R,mode);
        const float border[]{1,1,1,1};gl.SamplerParameterfv(handle,GL_TEXTURE_BORDER_COLOR,border);
    }
}
ProgramRef Device::program(Kind kind,Bytes first,Bytes second,bool shadows,bool environment) {
    auto& s=*state;auto& gl=s.gl;
    auto p=std::make_shared<Program>();p->gl=&gl;p->kind=kind;p->handle=gl.CreateProgram();
    Stage a{gl},b{gl};
    a.load(kind==Kind::Skin?GL_COMPUTE_SHADER:GL_VERTEX_SHADER,first,p->handle);
    if(kind!=Kind::Skin)b.load(GL_FRAGMENT_SHADER,second,p->handle);
    gl.LinkProgram(p->handle);
    GLint linked=0;gl.GetProgramiv(p->handle,GL_LINK_STATUS,&linked);
    if(!linked){
        char log[1024]{};gl.GetProgramInfoLog(p->handle,sizeof(log),nullptr,log);
        throw Failure(NCMA_UNSUPPORTED_FEATURE,log[0]?log:"OpenGL program link failed.");
    }
    gl.DetachShader(p->handle,a.name);if(b.name)gl.DetachShader(p->handle,b.name);
    p->mask=kind==Kind::Geometry?63u:1u;
    if(kind==Kind::Geometry&&shadows)p->mask|=1u<<6;
    if(kind==Kind::Geometry&&environment)p->mask|=7u<<7;
    if(kind==Kind::Post&&shadows)p->mask|=2;
    s.check("OpenGL program specialization/link");return p;
}
void Device::pass(const ImageRef& color,const ImageRef& depth,const float* clear,bool load) {
    auto& s=*state;auto& gl=s.gl;auto& f=s.start();
    if(color)f.retained.push_back(color);
    if(depth)f.retained.push_back(depth);
    auto& desc=color?color->desc:depth->desc;
    s.area={0,0,desc.width,desc.height};
    gl.NamedFramebufferTexture(s.fbo,GL_COLOR_ATTACHMENT0,color?color->handle:0,0);
    gl.NamedFramebufferTexture(s.fbo,GL_DEPTH_ATTACHMENT,depth?depth->handle:0,0);
    gl.NamedFramebufferDrawBuffer(s.fbo,color?GL_COLOR_ATTACHMENT0:GL_NONE);
    gl.NamedFramebufferReadBuffer(s.fbo,color?GL_COLOR_ATTACHMENT0:GL_NONE);
    require(gl.CheckNamedFramebufferStatus(s.fbo,GL_FRAMEBUFFER)==GL_FRAMEBUFFER_COMPLETE,"Incomplete OpenGL framebuffer.");
    gl.BindFramebuffer(GL_FRAMEBUFFER,s.fbo);
    gl.Disable(GL_FRAMEBUFFER_SRGB);gl.Disable(GL_DITHER);gl.Disable(GL_MULTISAMPLE);
    gl.Disable(GL_SCISSOR_TEST);gl.Disable(GL_CULL_FACE);gl.Disable(GL_STENCIL_TEST);
    gl.Disable(GL_BLEND);gl.FrontFace(GL_CW);
    gl.ColorMask(GL_TRUE,GL_TRUE,GL_TRUE,GL_TRUE);
    gl.DepthMask(depth?GL_TRUE:GL_FALSE);gl.DepthFunc(GL_LEQUAL);
    if(depth)gl.Enable(GL_DEPTH_TEST);else gl.Disable(GL_DEPTH_TEST);
    gl.Viewport(0,0,desc.width,desc.height);
    const float black[4]{},one=1.f;
    if(color&&!load)gl.ClearBufferfv(GL_COLOR,0,clear?clear:black);
    if(depth)gl.ClearBufferfv(GL_DEPTH,0,&one);
    s.check("OpenGL pass begin");
}
void Device::draw(const Call& call) {
    auto& s=*state;auto& gl=s.gl;auto& f=s.current();auto& p=*call.program;
    f.retained.push_back(call.program);
    gl.UseProgram(p.handle);
    s.constants(call.constants,call.byteCount);
    auto vp=call.viewport.width?call.viewport:s.area;
    gl.Viewport(vp.x,vp.y,vp.width,vp.height);
    const bool ui=p.kind==Kind::Ui;
    if(ui){
        gl.Enable(GL_BLEND);gl.BlendEquationSeparate(GL_FUNC_ADD,GL_FUNC_ADD);
        gl.BlendFuncSeparate(GL_SRC_ALPHA,GL_ONE_MINUS_SRC_ALPHA,GL_ONE,GL_ONE_MINUS_SRC_ALPHA);
        gl.Enable(GL_SCISSOR_TEST);gl.Scissor(call.clip.x,call.clip.y,call.clip.width,call.clip.height);
    }
    for(u32 i=0;i<10;++i)if(p.mask&(1u<<i)) {
        auto& image=call.images[i];require(image!=nullptr,"OpenGL program input missing.");
        auto sampler=ui||p.kind==Kind::Post?Sampler::Linear:i==6?Sampler::Shadow:i>=7?Sampler::Environment:Sampler::Point;
        f.retained.push_back(image);gl.BindTextureUnit(i+1,image->handle);
        gl.BindSampler(i+1,s.samplers[static_cast<u32>(sampler)]);
    }
    GLuint vao=s.vaos[ui?0:p.kind==Kind::Geometry?1:p.kind==Kind::Shadow?2:3];
    if(call.vertices) {
        f.retained.push_back(call.vertices);
        gl.VertexArrayVertexBuffer(vao,0,call.vertices->handle,0,ui?52:48);
    }
    gl.BindVertexArray(vao);
    if(call.indices){
        f.retained.push_back(call.indices);gl.VertexArrayElementBuffer(vao,call.indices->handle);
        gl.DrawElements(GL_TRIANGLES,call.count,GL_UNSIGNED_INT,reinterpret_cast<void*>(static_cast<uintptr_t>(call.first)*4));
    }else gl.DrawArrays(GL_TRIANGLES,call.first,call.count);
}
void Device::endPass() {
    auto& s=*state;auto& gl=s.gl;
    gl.UseProgram(0);gl.BindVertexArray(0);
    for(u32 i=1;i<=(s.pure?1u:10u);++i){gl.BindTextureUnit(i,0);gl.BindSampler(i,0);}
    for(u32 i=0;i<(s.pure?1u:3u);++i){
        gl.VertexArrayVertexBuffer(s.vaos[i],0,0,0,48);
        if(i)gl.VertexArrayElementBuffer(s.vaos[i],0);
    }
    gl.BindFramebuffer(GL_FRAMEBUFFER,0);
    gl.NamedFramebufferTexture(s.fbo,GL_COLOR_ATTACHMENT0,0,0);
    gl.NamedFramebufferTexture(s.fbo,GL_DEPTH_ATTACHMENT,0,0);
    s.check("OpenGL draw");
}
}
