#include "Context.h"

namespace Ncma::Portable {
namespace {
struct PixelFormat {GLenum internal,external,scalar;};
PixelFormat format(Format value) {
    switch(value){
    case Format::Rgba:return {GL_RGBA8,GL_RGBA,GL_UNSIGNED_BYTE};
    case Format::Srgb:return {GL_SRGB8_ALPHA8,GL_RGBA,GL_UNSIGNED_BYTE};
    case Format::Hdr:return {GL_RGBA16F,GL_RGBA,GL_HALF_FLOAT};
    case Format::Depth:return {GL_DEPTH_COMPONENT32F,GL_DEPTH_COMPONENT,GL_FLOAT};
    case Format::Float4:return {GL_RGBA32F,GL_RGBA,GL_FLOAT};
    case Format::Float2:return {GL_RG32F,GL_RG,GL_FLOAT};
    }
    throw Failure(NCMA_INVALID_ARGUMENT,"Invalid OpenGL image format.");
}
}
GLuint ScratchTargets::acquire(ImageDesc desc) noexcept {
    for(size_t i=0;i<count;++i) {
        const auto item=idle[i];
        if(item.desc.format!=desc.format||item.desc.width!=desc.width||item.desc.height!=desc.height)continue;
        spare-=desc.bytes();
        ++reuses;idle[i]=idle[--count];return item.handle;
    }
    return 0;
}
bool ScratchTargets::retire(GLuint handle,ImageDesc desc) noexcept {
    if(count>=idle.size()||desc.bytes()>48*MiB-spare)return false;
    idle[count++]={handle,desc};
    spare+=desc.bytes();
    return true;
}
void ScratchTargets::trim(Dispatch& gl) noexcept {
    while(count)gl.DeleteTextures(1,&idle[--count].handle);
    spare=0;
}
ImageRef Device::texture(ImageDesc desc,const void* data) {
    auto& s=*state;auto& gl=s.gl;
    auto image=std::make_shared<Image>();image->gl=&gl;image->desc=desc;
    const bool scratch=!data && desc.layers==1 && desc.mips==1 &&
        (desc.format==Format::Hdr||desc.format==Format::Depth);
    if(scratch) {
        image->handle=s.targets.acquire(desc);
        if(image->handle){image->targets=&s.targets;return image;}
    }
    auto pixel=format(desc.format);
    gl.CreateTextures(desc.layers==6?GL_TEXTURE_CUBE_MAP:GL_TEXTURE_2D,1,&image->handle);
    gl.TextureStorage2D(image->handle,desc.mips,pixel.internal,desc.width,desc.height);
    gl.TextureParameteri(image->handle,GL_TEXTURE_MAX_LEVEL,static_cast<GLint>(desc.mips-1));
    if(data)desc.each([&](u32 mip,u32 layer,u32 w,u32 h,u32 offset,u32){
        const auto* bytes=static_cast<const uint8_t*>(data)+offset;
        if(desc.layers==6)gl.TextureSubImage3D(image->handle,mip,0,0,layer,w,h,1,pixel.external,pixel.scalar,bytes);
        else gl.TextureSubImage2D(image->handle,mip,0,0,w,h,pixel.external,pixel.scalar,bytes);
    });
    s.check("OpenGL texture storage/upload");
    if(scratch)image->targets=&s.targets;
    return image;
}
BufferRef Device::buffer(Usage,u32 bytes,const void* data) {
    auto& s=*state;
    auto item=std::make_shared<Buffer>();item->gl=&s.gl;item->size=bytes;
    s.gl.CreateBuffers(1,&item->handle);s.gl.NamedBufferStorage(item->handle,bytes,data,0);
    s.check("OpenGL mesh storage");return item;
}
void Device::read(const ImageRef& image,void* output,u32 size) {
    auto& s=*state;const auto& d=image->desc;auto pixel=format(d.format);
    require(size==d.bytes(),"Image readback shape.");
    d.each([&](u32 mip,u32 layer,u32,u32,u32 offset,u32 bytes){
        if(!layer)s.gl.GetTextureImage(image->handle,mip,pixel.external,pixel.scalar,bytes*d.layers,static_cast<uint8_t*>(output)+offset);
    });
    s.check("OpenGL image readback");
}
void Device::read(const BufferRef& source,void* output,u32 size) {
    require(size==source->size,"Buffer readback shape.");
    // Debug captures must not migrate the live compute output/VAO to host memory.
    auto& gl=state->gl;
    Buffer staging{&gl};
    gl.CreateBuffers(1,&staging.handle);
    gl.NamedBufferStorage(staging.handle,size,nullptr,GL_MAP_READ_BIT|GL_CLIENT_STORAGE_BIT);
    gl.CopyNamedBufferSubData(source->handle,staging.handle,0,0,size);
    gl.GetNamedBufferSubData(staging.handle,0,size,output);
    state->check("OpenGL buffer readback");
}
void Device::palette(std::span<const NcmaSkinPaletteV5> values) {
    auto& s=*state;auto& f=s.start();
    if(!f.bones)s.gl.CreateBuffers(1,&f.bones);
    s.gl.NamedBufferData(f.bones,static_cast<GLsizeiptr>(values.size_bytes()),values.data(),GL_STREAM_DRAW);
    s.check("OpenGL skin palette");
}
void Device::dispatch(const ProgramRef& p,const BufferRef& source,const BufferRef& dest,u32 vertices,u32 offset) {
    auto& s=*state;auto& gl=s.gl;auto& f=s.start();
    f.retained.insert(f.retained.end(),{p,source,dest});
    const u32 data[4]{vertices,offset,0,0};s.constants(data,16);
    gl.UseProgram(p->handle);
    gl.BindBufferBase(GL_SHADER_STORAGE_BUFFER,1,source->handle);
    gl.BindBufferBase(GL_SHADER_STORAGE_BUFFER,2,f.bones);
    gl.BindBufferBase(GL_SHADER_STORAGE_BUFFER,3,dest->handle);
    gl.MemoryBarrier(GL_SHADER_STORAGE_BARRIER_BIT);
    gl.DispatchCompute((vertices+63)/64,1,1);
    gl.MemoryBarrier(GL_VERTEX_ATTRIB_ARRAY_BARRIER_BIT|GL_BUFFER_UPDATE_BARRIER_BIT|GL_SHADER_STORAGE_BARRIER_BIT);
    for(GLuint i=1;i<=3;++i)gl.BindBufferBase(GL_SHADER_STORAGE_BUFFER,i,0);
    gl.UseProgram(0);s.check("OpenGL skin dispatch");
}
}
