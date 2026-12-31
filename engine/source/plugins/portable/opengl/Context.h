#pragma once
#include "../Device.h"
#include <Windows.h>
#include <GL/glcorearb.h>
#include <GLFW/glfw3.h>
#include <bit>
#include <cstring>

namespace Ncma::Portable {
inline void require(bool ok,const char* message) {
    if(!ok)throw Failure(NCMA_UNSUPPORTED_FEATURE,message);
}
// Pointers and object names belong to the current context and are discarded on recovery.
struct Dispatch {
    template<class T> static T load(const char* name) {
        const auto address=glfwGetProcAddress(name);
        require(address!=nullptr,name);return std::bit_cast<T>(address);
    }
    PFNGLGETSTRINGPROC GetString{};
    PFNGLGETSTRINGIPROC GetStringi{};
    PFNGLGETINTEGERVPROC GetIntegerv{};
    PFNGLGETINTEGERI_VPROC GetIntegeri_v{};
    PFNGLGETINTERNALFORMATIVPROC GetInternalformativ{};
    PFNGLGETERRORPROC GetError{};
    PFNGLGETGRAPHICSRESETSTATUSPROC GetGraphicsResetStatus{};
    PFNGLDEBUGMESSAGECALLBACKPROC DebugMessageCallback{};
    PFNGLENABLEPROC Enable{};
    PFNGLDISABLEPROC Disable{};
    PFNGLCLIPCONTROLPROC ClipControl{};
    PFNGLPIXELSTOREIPROC PixelStorei{};
    PFNGLCREATEFRAMEBUFFERSPROC CreateFramebuffers{};
    PFNGLDELETEFRAMEBUFFERSPROC DeleteFramebuffers{};
    PFNGLNAMEDFRAMEBUFFERTEXTUREPROC NamedFramebufferTexture{};
    PFNGLNAMEDFRAMEBUFFERDRAWBUFFERPROC NamedFramebufferDrawBuffer{};
    PFNGLNAMEDFRAMEBUFFERREADBUFFERPROC NamedFramebufferReadBuffer{};
    PFNGLCHECKNAMEDFRAMEBUFFERSTATUSPROC CheckNamedFramebufferStatus{};
    PFNGLBINDFRAMEBUFFERPROC BindFramebuffer{};
    PFNGLBLITNAMEDFRAMEBUFFERPROC BlitNamedFramebuffer{};
    PFNGLCREATETEXTURESPROC CreateTextures{};
    PFNGLTEXTURESTORAGE2DPROC TextureStorage2D{};
    PFNGLTEXTUREPARAMETERIPROC TextureParameteri{};
    PFNGLTEXTURESUBIMAGE2DPROC TextureSubImage2D{};
    PFNGLTEXTURESUBIMAGE3DPROC TextureSubImage3D{};
    PFNGLGETTEXTUREIMAGEPROC GetTextureImage{};
    PFNGLDELETETEXTURESPROC DeleteTextures{};
    PFNGLCREATESAMPLERSPROC CreateSamplers{};
    PFNGLSAMPLERPARAMETERIPROC SamplerParameteri{};
    PFNGLSAMPLERPARAMETERFVPROC SamplerParameterfv{};
    PFNGLDELETESAMPLERSPROC DeleteSamplers{};
    PFNGLBINDSAMPLERPROC BindSampler{};
    PFNGLBINDTEXTUREUNITPROC BindTextureUnit{};
    PFNGLCREATEBUFFERSPROC CreateBuffers{};
    PFNGLNAMEDBUFFERDATAPROC NamedBufferData{};
    PFNGLNAMEDBUFFERSTORAGEPROC NamedBufferStorage{};
    PFNGLCOPYNAMEDBUFFERSUBDATAPROC CopyNamedBufferSubData{};
    PFNGLNAMEDBUFFERSUBDATAPROC NamedBufferSubData{};
    PFNGLGETNAMEDBUFFERSUBDATAPROC GetNamedBufferSubData{};
    PFNGLBINDBUFFERBASEPROC BindBufferBase{};
    PFNGLBINDBUFFERRANGEPROC BindBufferRange{};
    PFNGLDELETEBUFFERSPROC DeleteBuffers{};
    PFNGLCREATEVERTEXARRAYSPROC CreateVertexArrays{};
    PFNGLENABLEVERTEXARRAYATTRIBPROC EnableVertexArrayAttrib{};
    PFNGLVERTEXARRAYATTRIBFORMATPROC VertexArrayAttribFormat{};
    PFNGLVERTEXARRAYATTRIBBINDINGPROC VertexArrayAttribBinding{};
    PFNGLVERTEXARRAYVERTEXBUFFERPROC VertexArrayVertexBuffer{};
    PFNGLVERTEXARRAYELEMENTBUFFERPROC VertexArrayElementBuffer{};
    PFNGLBINDVERTEXARRAYPROC BindVertexArray{};
    PFNGLDELETEVERTEXARRAYSPROC DeleteVertexArrays{};
    PFNGLBINDBUFFERPROC BindBuffer{};
    PFNGLCREATESHADERPROC CreateShader{};
    PFNGLSHADERBINARYPROC ShaderBinary{};
    PFNGLSPECIALIZESHADERPROC SpecializeShader{};
    PFNGLGETSHADERIVPROC GetShaderiv{};
    PFNGLGETSHADERINFOLOGPROC GetShaderInfoLog{};
    PFNGLDELETESHADERPROC DeleteShader{};
    PFNGLCREATEPROGRAMPROC CreateProgram{};
    PFNGLATTACHSHADERPROC AttachShader{};
    PFNGLDETACHSHADERPROC DetachShader{};
    PFNGLLINKPROGRAMPROC LinkProgram{};
    PFNGLGETPROGRAMIVPROC GetProgramiv{};
    PFNGLGETPROGRAMINFOLOGPROC GetProgramInfoLog{};
    PFNGLUSEPROGRAMPROC UseProgram{};
    PFNGLDELETEPROGRAMPROC DeleteProgram{};
    PFNGLDISPATCHCOMPUTEPROC DispatchCompute{};
    PFNGLMEMORYBARRIERPROC MemoryBarrier{};
    PFNGLVIEWPORTPROC Viewport{};
    PFNGLSCISSORPROC Scissor{};
    PFNGLDEPTHMASKPROC DepthMask{};
    PFNGLDEPTHFUNCPROC DepthFunc{};
    PFNGLCOLORMASKPROC ColorMask{};
    PFNGLBLENDEQUATIONSEPARATEPROC BlendEquationSeparate{};
    PFNGLBLENDFUNCSEPARATEPROC BlendFuncSeparate{};
    PFNGLFRONTFACEPROC FrontFace{};
    PFNGLCLEARBUFFERFVPROC ClearBufferfv{};
    PFNGLDRAWARRAYSPROC DrawArrays{};
    PFNGLDRAWELEMENTSPROC DrawElements{};
    PFNGLFENCESYNCPROC FenceSync{};
    PFNGLCLIENTWAITSYNCPROC ClientWaitSync{};
    PFNGLDELETESYNCPROC DeleteSync{};
    PFNGLFLUSHPROC Flush{};
    PFNGLCREATEQUERIESPROC CreateQueries{};
    PFNGLDELETEQUERIESPROC DeleteQueries{};
    PFNGLQUERYCOUNTERPROC QueryCounter{};
    PFNGLGETQUERYOBJECTIVPROC GetQueryObjectiv{};
    PFNGLGETQUERYOBJECTUI64VPROC GetQueryObjectui64v{};
    void init() {
        GetString=load<decltype(GetString)>("glGetString");
        GetStringi=load<decltype(GetStringi)>("glGetStringi");
        GetIntegerv=load<decltype(GetIntegerv)>("glGetIntegerv");
        GetIntegeri_v=load<decltype(GetIntegeri_v)>("glGetIntegeri_v");
        GetInternalformativ=load<decltype(GetInternalformativ)>("glGetInternalformativ");
        GetError=load<decltype(GetError)>("glGetError");
        GetGraphicsResetStatus=load<decltype(GetGraphicsResetStatus)>("glGetGraphicsResetStatus");
        DebugMessageCallback=load<decltype(DebugMessageCallback)>("glDebugMessageCallback");
        Enable=load<decltype(Enable)>("glEnable");
        Disable=load<decltype(Disable)>("glDisable");
        ClipControl=load<decltype(ClipControl)>("glClipControl");
        PixelStorei=load<decltype(PixelStorei)>("glPixelStorei");
        CreateFramebuffers=load<decltype(CreateFramebuffers)>("glCreateFramebuffers");
        DeleteFramebuffers=load<decltype(DeleteFramebuffers)>("glDeleteFramebuffers");
        NamedFramebufferTexture=load<decltype(NamedFramebufferTexture)>("glNamedFramebufferTexture");
        NamedFramebufferDrawBuffer=load<decltype(NamedFramebufferDrawBuffer)>("glNamedFramebufferDrawBuffer");
        NamedFramebufferReadBuffer=load<decltype(NamedFramebufferReadBuffer)>("glNamedFramebufferReadBuffer");
        CheckNamedFramebufferStatus=load<decltype(CheckNamedFramebufferStatus)>("glCheckNamedFramebufferStatus");
        BindFramebuffer=load<decltype(BindFramebuffer)>("glBindFramebuffer");
        BlitNamedFramebuffer=load<decltype(BlitNamedFramebuffer)>("glBlitNamedFramebuffer");
        CreateTextures=load<decltype(CreateTextures)>("glCreateTextures");
        TextureStorage2D=load<decltype(TextureStorage2D)>("glTextureStorage2D");
        TextureParameteri=load<decltype(TextureParameteri)>("glTextureParameteri");
        TextureSubImage2D=load<decltype(TextureSubImage2D)>("glTextureSubImage2D");
        TextureSubImage3D=load<decltype(TextureSubImage3D)>("glTextureSubImage3D");
        GetTextureImage=load<decltype(GetTextureImage)>("glGetTextureImage");
        DeleteTextures=load<decltype(DeleteTextures)>("glDeleteTextures");
        CreateSamplers=load<decltype(CreateSamplers)>("glCreateSamplers");
        SamplerParameteri=load<decltype(SamplerParameteri)>("glSamplerParameteri");
        SamplerParameterfv=load<decltype(SamplerParameterfv)>("glSamplerParameterfv");
        DeleteSamplers=load<decltype(DeleteSamplers)>("glDeleteSamplers");
        BindSampler=load<decltype(BindSampler)>("glBindSampler");
        BindTextureUnit=load<decltype(BindTextureUnit)>("glBindTextureUnit");
        CreateBuffers=load<decltype(CreateBuffers)>("glCreateBuffers");
        NamedBufferData=load<decltype(NamedBufferData)>("glNamedBufferData");
        NamedBufferStorage=load<decltype(NamedBufferStorage)>("glNamedBufferStorage");
        CopyNamedBufferSubData=load<decltype(CopyNamedBufferSubData)>("glCopyNamedBufferSubData");
        NamedBufferSubData=load<decltype(NamedBufferSubData)>("glNamedBufferSubData");
        GetNamedBufferSubData=load<decltype(GetNamedBufferSubData)>("glGetNamedBufferSubData");
        BindBufferBase=load<decltype(BindBufferBase)>("glBindBufferBase");
        BindBufferRange=load<decltype(BindBufferRange)>("glBindBufferRange");
        DeleteBuffers=load<decltype(DeleteBuffers)>("glDeleteBuffers");
        CreateVertexArrays=load<decltype(CreateVertexArrays)>("glCreateVertexArrays");
        EnableVertexArrayAttrib=load<decltype(EnableVertexArrayAttrib)>("glEnableVertexArrayAttrib");
        VertexArrayAttribFormat=load<decltype(VertexArrayAttribFormat)>("glVertexArrayAttribFormat");
        VertexArrayAttribBinding=load<decltype(VertexArrayAttribBinding)>("glVertexArrayAttribBinding");
        VertexArrayVertexBuffer=load<decltype(VertexArrayVertexBuffer)>("glVertexArrayVertexBuffer");
        VertexArrayElementBuffer=load<decltype(VertexArrayElementBuffer)>("glVertexArrayElementBuffer");
        BindVertexArray=load<decltype(BindVertexArray)>("glBindVertexArray");
        DeleteVertexArrays=load<decltype(DeleteVertexArrays)>("glDeleteVertexArrays");
        BindBuffer=load<decltype(BindBuffer)>("glBindBuffer");
        CreateShader=load<decltype(CreateShader)>("glCreateShader");
        ShaderBinary=load<decltype(ShaderBinary)>("glShaderBinary");
        SpecializeShader=load<decltype(SpecializeShader)>("glSpecializeShader");
        GetShaderiv=load<decltype(GetShaderiv)>("glGetShaderiv");
        GetShaderInfoLog=load<decltype(GetShaderInfoLog)>("glGetShaderInfoLog");
        DeleteShader=load<decltype(DeleteShader)>("glDeleteShader");
        CreateProgram=load<decltype(CreateProgram)>("glCreateProgram");
        AttachShader=load<decltype(AttachShader)>("glAttachShader");
        DetachShader=load<decltype(DetachShader)>("glDetachShader");
        LinkProgram=load<decltype(LinkProgram)>("glLinkProgram");
        GetProgramiv=load<decltype(GetProgramiv)>("glGetProgramiv");
        GetProgramInfoLog=load<decltype(GetProgramInfoLog)>("glGetProgramInfoLog");
        UseProgram=load<decltype(UseProgram)>("glUseProgram");
        DeleteProgram=load<decltype(DeleteProgram)>("glDeleteProgram");
        DispatchCompute=load<decltype(DispatchCompute)>("glDispatchCompute");
        MemoryBarrier=load<decltype(MemoryBarrier)>("glMemoryBarrier");
        Viewport=load<decltype(Viewport)>("glViewport");
        Scissor=load<decltype(Scissor)>("glScissor");
        DepthMask=load<decltype(DepthMask)>("glDepthMask");
        DepthFunc=load<decltype(DepthFunc)>("glDepthFunc");
        ColorMask=load<decltype(ColorMask)>("glColorMask");
        BlendEquationSeparate=load<decltype(BlendEquationSeparate)>("glBlendEquationSeparate");
        BlendFuncSeparate=load<decltype(BlendFuncSeparate)>("glBlendFuncSeparate");
        FrontFace=load<decltype(FrontFace)>("glFrontFace");
        ClearBufferfv=load<decltype(ClearBufferfv)>("glClearBufferfv");
        DrawArrays=load<decltype(DrawArrays)>("glDrawArrays");
        DrawElements=load<decltype(DrawElements)>("glDrawElements");
        FenceSync=load<decltype(FenceSync)>("glFenceSync");
        ClientWaitSync=load<decltype(ClientWaitSync)>("glClientWaitSync");
        DeleteSync=load<decltype(DeleteSync)>("glDeleteSync");
        Flush=load<decltype(Flush)>("glFlush");
        CreateQueries=load<decltype(CreateQueries)>("glCreateQueries");
        DeleteQueries=load<decltype(DeleteQueries)>("glDeleteQueries");
        QueryCounter=load<decltype(QueryCounter)>("glQueryCounter");
        GetQueryObjectiv=load<decltype(GetQueryObjectiv)>("glGetQueryObjectiv");
        GetQueryObjectui64v=load<decltype(GetQueryObjectui64v)>("glGetQueryObjectui64v");
    }
};
// Only fresh, fully cleared HDR/depth passes can reuse immutable target storage.
struct ScratchTargets {
    struct Entry { GLuint handle{}; ImageDesc desc; };
    std::array<Entry,16> idle{};
    size_t count{};
    u64 spare{},reuses{};
    GLuint acquire(ImageDesc desc) noexcept;
    bool retire(GLuint handle,ImageDesc desc) noexcept;
    void trim(Dispatch& gl) noexcept;
};
struct Image {
    Dispatch* gl{};
    GLuint handle{};
    ImageDesc desc;
    ScratchTargets* targets{};
    ~Image(){if(handle&&(!targets||!targets->retire(handle,desc)))gl->DeleteTextures(1,&handle);}
};
struct Buffer {
    Dispatch* gl{};
    GLuint handle{};
    u32 size{};
    ~Buffer(){if(handle)gl->DeleteBuffers(1,&handle);}
};
struct Program {
    Dispatch* gl{};
    GLuint handle{};
    Kind kind{};
    u32 mask{};
    ~Program(){if(handle)gl->DeleteProgram(handle);}
};
struct Frame {
    GLsync done{};
    GLuint constants{},bones{};
    u32 offset{};
    std::vector<std::shared_ptr<void>> retained;
};
struct State {
    GLFWwindow* window{};
    Dispatch gl;
    ScratchTargets targets;
    Messages* messages{};
    bool ready{},debug{},lost{},open{},pure{};
    u32 alignment{},capacity{},slot{};
    GLuint fbo{},queries[8]{},samplers[4]{},vaos[4]{};
    Rect area{};
    std::array<Frame,2> frames;
    Frame& current(){return frames[slot];}
    void init(const NcmaRendererDescriptionV1&,NcmaRendererDeviceV1&);
    void initDraw();
    void check(const char* operation);
    void wait(Frame&);
    Frame& start();
    void constants(const void*,u32);
    void finish();
    ~State();
};
}
