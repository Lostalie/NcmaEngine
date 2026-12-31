#include "Context.h"
#include <cstdio>
#ifdef NCMA_GRAPHICS_PROBE
#include <bit>
#include "RendererFaultProbe.h"
#endif

namespace Ncma::Portable {
namespace {
void APIENTRY report(GLenum,GLenum type,GLuint,GLenum severity,GLsizei count,const GLchar* message,const void* user) {
    if(severity==GL_DEBUG_SEVERITY_NOTIFICATION || type==GL_DEBUG_TYPE_MARKER ||
        type==GL_DEBUG_TYPE_PUSH_GROUP || type==GL_DEBUG_TYPE_POP_GROUP)return;
    auto& owner=*static_cast<const State*>(user);
    owner.messages->append(type==GL_DEBUG_TYPE_ERROR||severity==GL_DEBUG_SEVERITY_HIGH,
        std::string_view(message,static_cast<size_t>(std::max(0,count))));
}
}
void State::check(const char* operation) {
    if(glfwGetCurrentContext()!=window)throw Failure(NCMA_DEVICE_LOST,"OpenGL context is not current on its owner thread.");
    const auto status=gl.GetGraphicsResetStatus();
    if(status!=GL_NO_ERROR){
        lost=true;throw Failure(NCMA_DEVICE_LOST,"OpenGL graphics reset.",static_cast<int32_t>(status));
    }
    const auto error=gl.GetError();
    if(error!=GL_NO_ERROR){
        lost=error==GL_CONTEXT_LOST;
        throw Failure(lost?NCMA_DEVICE_LOST:NCMA_INTERNAL_ERROR,operation,static_cast<int32_t>(error));
    }
}
void State::init(const NcmaRendererDescriptionV1& desc,NcmaRendererDeviceV1& id) {
    require(glfwGetWindowAttrib(window,GLFW_CLIENT_API)==GLFW_OPENGL_API,"OpenGL 4.6 Core context required.");
    glfwMakeContextCurrent(window);
    require(glfwGetCurrentContext()==window,"Cannot bind OpenGL context.");
    gl.init();ready=true;pure=id.pure_ui!=0;
    auto integer=[&](GLenum name){GLint value=0;gl.GetIntegerv(name,&value);return value;};
    id.api_major=static_cast<u32>(integer(GL_MAJOR_VERSION));id.api_minor=static_cast<u32>(integer(GL_MINOR_VERSION));
    require(id.api_major==4 && id.api_minor>=6 && (integer(GL_CONTEXT_PROFILE_MASK)&GL_CONTEXT_CORE_PROFILE_BIT),
        "Desktop OpenGL 4.6 Core required. Update the display driver.");
    auto text=[&](GLenum token){
        auto bytes=gl.GetString(token);require(bytes!=nullptr,"OpenGL driver identity missing.");
        return reinterpret_cast<const char*>(bytes);
    };
    const auto* adapter=text(GL_RENDERER);
    const std::string_view name(adapter);
    for(auto sw:{"llvmpipe","softpipe","SwiftShader","GDI Generic","Microsoft Basic","Software Rasterizer"})
        require(name.find(sw)==std::string_view::npos,"opengl_hardware");
    std::snprintf(id.adapter,sizeof(id.adapter),"%s",adapter);
    std::snprintf(id.driver,sizeof(id.driver),"%s %s",text(GL_VENDOR),text(GL_VERSION));
    if(desc.validation){
        require((integer(GL_CONTEXT_FLAGS)&GL_CONTEXT_FLAG_DEBUG_BIT)!=0,"OpenGL debug context unavailable.");
        gl.Enable(GL_DEBUG_OUTPUT);gl.Enable(GL_DEBUG_OUTPUT_SYNCHRONOUS);
        gl.DebugMessageCallback(report,this);debug=true;
#ifdef NCMA_GRAPHICS_PROBE
        if(Ncma::FaultProbe::take(Ncma::FaultProbe::Diagnostic)){
            const auto insert=std::bit_cast<PFNGLDEBUGMESSAGEINSERTPROC>(glfwGetProcAddress("glDebugMessageInsert"));
            require(insert!=nullptr,"glDebugMessageInsert");
            insert(GL_DEBUG_SOURCE_APPLICATION,GL_DEBUG_TYPE_ERROR,17,GL_DEBUG_SEVERITY_HIGH,-1,"Ncma probe message");
        }
#endif
        id.features|=NCMA_FEATURE_VALIDATION;
    }
    if(integer(GL_RESET_NOTIFICATION_STRATEGY)==GL_LOSE_CONTEXT_ON_RESET)id.features|=NCMA_FEATURE_RESET_NOTIFICATION;
    bool spirv=false;
    for(GLint i=0,count=integer(GL_NUM_EXTENSIONS);i<count;++i){
        auto value=gl.GetStringi(GL_EXTENSIONS,static_cast<GLuint>(i));
        if(value&&!std::strcmp(reinterpret_cast<const char*>(value),"GL_ARB_gl_spirv"))spirv=true;
    }
    require(spirv,"opengl_spirv");
    require(integer(GL_MAX_TEXTURE_SIZE)>=4096 && integer(GL_MAX_FRAMEBUFFER_WIDTH)>=4096 &&
        integer(GL_MAX_FRAMEBUFFER_HEIGHT)>=4096 && integer(GL_MAX_TEXTURE_IMAGE_UNITS)>=11 &&
        integer(GL_MAX_UNIFORM_BLOCK_SIZE)>=416,"OpenGL texture or constant limits insufficient.");
    auto supports=[&](GLenum target,GLenum format,GLenum feature) {
        GLint value{};gl.GetInternalformativ(target,format,feature,1,&value);return value!=GL_NONE;
    };
    if(supports(GL_TEXTURE_2D,GL_RGBA8,GL_FRAMEBUFFER_RENDERABLE)&&supports(GL_TEXTURE_2D,GL_RGBA8,GL_FRAMEBUFFER_BLEND))id.features|=NCMA_FEATURE_RGBA8;
    if(supports(GL_TEXTURE_2D,GL_RGBA8,GL_FILTER))id.features|=NCMA_FEATURE_LINEAR;
    if(supports(GL_TEXTURE_2D,GL_SRGB8_ALPHA8,GL_INTERNALFORMAT_SUPPORTED))id.features|=NCMA_FEATURE_SRGB;
    if(supports(GL_TEXTURE_2D,GL_RGBA16F,GL_FRAMEBUFFER_RENDERABLE)&&supports(GL_TEXTURE_2D,GL_RGBA16F,GL_FILTER))
        id.features|=NCMA_FEATURE_HDR16;
    if(supports(GL_TEXTURE_2D,GL_DEPTH_COMPONENT32F,GL_FRAMEBUFFER_RENDERABLE))id.features|=NCMA_FEATURE_DEPTH32;
    if(supports(GL_TEXTURE_CUBE_MAP,GL_RGBA32F,GL_FILTER)&&supports(GL_TEXTURE_2D,GL_RG32F,GL_FILTER))id.features|=NCMA_FEATURE_CUBE;
    GLint group=0;gl.GetIntegeri_v(GL_MAX_COMPUTE_WORK_GROUP_SIZE,0,&group);
    if(group>=64 && integer(GL_MAX_COMPUTE_WORK_GROUP_INVOCATIONS)>=64 && integer(GL_MAX_COMPUTE_SHADER_STORAGE_BLOCKS)>=3)
        id.features|=NCMA_FEATURE_COMPUTE;
    id.features|=NCMA_FEATURE_SYNC|NCMA_FEATURE_TIMESTAMPS|NCMA_FEATURE_READBACK;
    alignment=static_cast<u32>(integer(GL_UNIFORM_BUFFER_OFFSET_ALIGNMENT));capacity=(pure?1u:8u)*1024*1024;
    require(std::has_single_bit(alignment),"OpenGL uniform alignment.");
    // DXC inverts clip Y once. GL's lower row is logical top, including textures
    // and readback. Only the final window blit converts to physical screen rows.
    gl.ClipControl(GL_LOWER_LEFT,GL_ZERO_TO_ONE);
    gl.PixelStorei(GL_UNPACK_ALIGNMENT,1);gl.PixelStorei(GL_PACK_ALIGNMENT,1);
    gl.CreateQueries(GL_TIMESTAMP,8,queries);
    gl.CreateFramebuffers(1,&fbo);
    initDraw();
    glfwGetError(nullptr);glfwSwapInterval(desc.vsync?1:0);
    require(glfwGetError(nullptr)==GLFW_NO_ERROR,"OpenGL swap interval rejected.");
    check("OpenGL initialization");
}
Device::Device(GLFWwindow* window,const NcmaRendererDescriptionV1& desc,NcmaRendererDeviceV1& id,Messages& messages):state(std::make_unique<State>()){
    state->window=window;state->messages=&messages;state->init(desc,id);
}
Device::~Device()=default;
void State::wait(Frame& frame) {
    if(!frame.done)return;
    const auto status=gl.ClientWaitSync(frame.done,GL_SYNC_FLUSH_COMMANDS_BIT,2000000000ull);
    if(status==GL_TIMEOUT_EXPIRED)throw Failure(NCMA_SHUTDOWN_TIMEOUT,"OpenGL frame completion timeout.");
    if(status==GL_WAIT_FAILED){check("glClientWaitSync");throw Failure(NCMA_INTERNAL_ERROR,"OpenGL frame wait failed.");}
    gl.DeleteSync(frame.done);frame.done=nullptr;frame.retained.clear();
}
Frame& State::start() {
    auto& frame=current();
    if(!open){
        check("OpenGL frame begin");wait(frame);
        if(!frame.constants) {
            gl.CreateBuffers(1,&frame.constants);
            gl.NamedBufferData(frame.constants,capacity,nullptr,GL_STREAM_DRAW);
            frame.retained.reserve(512);
        }
        frame.offset=0;open=true;
    }
    return frame;
}
void State::constants(const void* input,u32 bytes) {
    auto& frame=start();
    u32 offset=(frame.offset+alignment-1)&~(alignment-1);
    require(offset+bytes<=capacity,"OpenGL frame constant budget.");
    gl.NamedBufferSubData(frame.constants,offset,bytes,input);
    gl.BindBufferRange(GL_UNIFORM_BUFFER,0,frame.constants,offset,bytes);
    frame.offset=offset+bytes;
}
void State::finish() {
    if(!open)return;
    auto& frame=current();
    frame.done=gl.FenceSync(GL_SYNC_GPU_COMMANDS_COMPLETE,0);gl.Flush();
    check("OpenGL frame completion fence");
    if(!frame.done)throw Failure(NCMA_INTERNAL_ERROR,"OpenGL completion fence unavailable.");
    open=false;slot=1-slot;
}
void Device::wait(){
    auto& s=*state;s.finish();for(auto& frame:s.frames)s.wait(frame);
    s.targets.trim(s.gl);s.check("OpenGL wait");
}
void Device::checkOwner(bool retiring) {
    auto& s=*state;
    if(glfwGetCurrentContext()==s.window)return;
    // Never issue deletes against another context. A handoff can only be undone for teardown.
    if(retiring)glfwMakeContextCurrent(s.window);
    if(glfwGetCurrentContext()!=s.window)throw Failure(NCMA_DEVICE_LOST,"OpenGL context is no longer current.");
}
std::string Device::allocationReport() const {
    const auto& pool=state->targets;
    return "glScratchBytes="+std::to_string(pool.spare)+" glScratchCount="+std::to_string(pool.count)+
        " glScratchReused="+std::to_string(pool.reuses)+"\n";
}
void Device::abandon() noexcept {state->open=false;}
void Device::resize(u32,u32) {state->targets.trim(state->gl);state->check("OpenGL resize");}
bool Device::present(const ImageRef& color) {
    auto& s=*state;auto& gl=s.gl;s.start().retained.push_back(color);
    int w=0,h=0;glfwGetFramebufferSize(s.window,&w,&h);
    if(w<=0||h<=0){s.finish();return false;}
    gl.Disable(GL_SCISSOR_TEST);gl.Disable(GL_FRAMEBUFFER_SRGB);
    gl.NamedFramebufferTexture(s.fbo,GL_COLOR_ATTACHMENT0,color->handle,0);
    gl.NamedFramebufferTexture(s.fbo,GL_DEPTH_ATTACHMENT,0,0);
    gl.NamedFramebufferReadBuffer(s.fbo,GL_COLOR_ATTACHMENT0);
    gl.BlitNamedFramebuffer(s.fbo,0,0,0,color->desc.width,color->desc.height,0,h,w,0,GL_COLOR_BUFFER_BIT,GL_NEAREST);
    gl.NamedFramebufferTexture(s.fbo,GL_COLOR_ATTACHMENT0,0,0);
    s.finish();glfwGetError(nullptr);glfwSwapBuffers(s.window);
    if(glfwGetError(nullptr)!=GLFW_NO_ERROR)throw Failure(NCMA_DEVICE_LOST,"OpenGL swap failed.");
    s.check("OpenGL present");return true;
}
void Device::stamp(u32 domain,bool start) {
    auto& s=*state;s.start();s.gl.QueryCounter(s.queries[(domain-1)*2+(start?0:1)],GL_TIMESTAMP);
}
bool Device::poll(u32 domain,double& ms) {
    auto& s=*state;auto* q=s.queries+(domain-1)*2;
    GLint available=0;s.gl.GetQueryObjectiv(q[1],GL_QUERY_RESULT_AVAILABLE,&available);
    if(!available)return false;
    GLuint64 begin=0,end=0;s.gl.GetQueryObjectui64v(q[0],GL_QUERY_RESULT,&begin);s.gl.GetQueryObjectui64v(q[1],GL_QUERY_RESULT,&end);
    ms=end>=begin?static_cast<double>(end-begin)/1000000.:-1.;
    s.check("OpenGL timestamp");return true;
}
State::~State(){
    if(ready && glfwGetCurrentContext()==window) {
        gl.UseProgram(0);gl.BindVertexArray(0);gl.BindFramebuffer(GL_FRAMEBUFFER,0);
        gl.DeleteFramebuffers(1,&fbo);gl.DeleteVertexArrays(4,vaos);
        for(auto& f:frames){
            if(f.done)gl.DeleteSync(f.done);
            f.retained.clear();gl.DeleteBuffers(1,&f.constants);gl.DeleteBuffers(1,&f.bones);
        }
        targets.trim(gl);
        gl.DeleteSamplers(4,samplers);gl.DeleteQueries(8,queries);
        if(debug)gl.DebugMessageCallback(nullptr,nullptr);
    }
    if(glfwGetCurrentContext()==window)glfwMakeContextCurrent(nullptr);
}
}
