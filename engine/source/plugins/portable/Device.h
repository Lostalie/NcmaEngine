#pragma once
// Private typed execution boundary. These objects never cross the plugin ABI. Only the
// selected implementation is linked. Image rows (including readback) start at logical top.
#include "../contracts/NcmaRenderer.h"
#include "../contracts/NcmaRendererDevice.h"
#include "../contracts/NcmaRendererFault.h"
#include "../contracts/NcmaRendererTiming.h"
#include "../contracts/NcmaSkin.h"
#include <algorithm>
#include <array>
#include <cstdint>
#include <memory>
#include <mutex>
#include <span>
#include <stdexcept>
#include <string>
#include <string_view>
#include <vector>
#if defined(__ANDROID__) && defined(NCMA_PORTABLE_VULKAN)
struct ANativeWindow;
#else
struct GLFWwindow;
#endif
namespace Ncma::Portable {
#if defined(__ANDROID__) && defined(NCMA_PORTABLE_VULKAN)
using PresentationWindow = ::ANativeWindow;
#else
using PresentationWindow = ::GLFWwindow;
#endif
using u32=uint32_t;
using u64=uint64_t;
using Bytes=std::span<const uint8_t>;
constexpr u64 MiB=1024ull*1024;
#if defined(NCMA_PORTABLE_VULKAN)
constexpr u32 Backend=NCMA_DEVICE_VULKAN;
#elif defined(NCMA_PORTABLE_OPENGL)
constexpr u32 Backend=NCMA_DEVICE_OPENGL;
#else
#error Select one graphics implementation
#endif

struct Failure:std::runtime_error {
    u32 result;
    int32_t native;
    Failure(u32 kind,const char* message,int32_t value=0):std::runtime_error(message),result(kind),native(value){}
};
struct Messages {
    std::mutex mutex;
    std::string text;
    u64 errors{},warnings{};
    void append(bool error,std::string_view message) noexcept {
        try {
            std::lock_guard lock(mutex);
            if(error)++errors;else ++warnings;
            if(text.size()<60000){text.append(message.substr(0,2048));text.push_back('\n');}
        } catch(...) {}
    }
};
enum class Format { Rgba, Srgb, Hdr, Depth, Float4, Float2 };
struct ImageDesc {
    u32 width{},height{};
    Format format=Format::Rgba;
    u32 mips=1,layers=1;
    u32 pixelBytes() const {return format==Format::Float4?16u:format==Format::Float2||format==Format::Hdr?8u:4u;}
    // Tight mip-major layout, +X,-X,+Y,-Y,+Z,-Z within each cube level.
    template<class Op> u32 each(Op op) const {
        u32 offset=0;
        for(u32 mip=0;mip<mips;++mip) {
            const u32 w=std::max(1u,width>>mip),h=std::max(1u,height>>mip),size=w*h*pixelBytes();
            for(u32 layer=0;layer<layers;++layer) {op(mip,layer,w,h,offset,size);offset+=size;}
        }
        return offset;
    }
    u32 bytes() const{return each([](auto...){ });}
};
struct Image;
struct Buffer;
struct Program;
using ImageRef=std::shared_ptr<Image>;
using BufferRef=std::shared_ptr<Buffer>;
using ProgramRef=std::shared_ptr<Program>;
enum class Usage { Vertex, Index, SkinInput, SkinOutput };
enum class Kind { Ui, Geometry, Shadow, Tone, Post, Skin };
enum class Sampler { Point, Shadow, Linear, Environment };
struct Rect {u32 x{},y{},width{},height{};};
struct Call {
    ProgramRef program;
    BufferRef vertices,indices;
    std::array<ImageRef,10> images;
    u32 first{},count=3;
    const void* constants{};
    u32 byteCount{};
    Rect viewport{},clip{};
};
struct State;
class Device final {
    std::unique_ptr<State> state;
public:
    Device(PresentationWindow*,const NcmaRendererDescriptionV1&,NcmaRendererDeviceV1&,Messages&);
    ~Device();
    Device(const Device&)=delete;
    Device& operator=(const Device&)=delete;
    ImageRef texture(ImageDesc desc,const void* pixels=nullptr);
    BufferRef buffer(Usage,u32 bytes,const void* data=nullptr);
    ProgramRef program(Kind,Bytes first,Bytes second={},bool shadows=false,bool environment=false);
    void pass(const ImageRef& color,const ImageRef& depth,const float* clear,bool load=false);
    void draw(const Call&);
    void endPass();
    void palette(std::span<const NcmaSkinPaletteV5> values);
    void dispatch(const ProgramRef&,const BufferRef& source,const BufferRef& dest,u32 vertices,u32 offset);
    // Nonblocking timestamp reads. Slot ownership and sample identities are tracked above the device.
    void stamp(u32 domain,bool start);
    bool poll(u32 domain,double& milliseconds);
    void read(const ImageRef&,void* output,u32 size);
    void read(const BufferRef&,void* output,u32 size);
    void resize(u32 width,u32 height);
    bool present(const ImageRef&);
    void wait();
    std::string allocationReport() const;
#if defined(NCMA_PORTABLE_OPENGL)
    void checkOwner(bool retiring);
#endif
    void abandon() noexcept;
};

struct Timer {
    NcmaGpuTimingSnapshotV1 snapshot{};
    void init(u64 generation,u32 domain) {
        auto& s=snapshot.current.timing;
        s.struct_size=sizeof(s);s.version=1;s.generation=generation;s.domain=domain;
        snapshot.last_resolved=snapshot.current;
    }
    void poll(Device& gpu,u64 observed) {
        auto& s=snapshot.current.timing;
        s.observed_frame=snapshot.last_resolved.timing.observed_frame=observed;
        if(s.state!=NCMA_GPU_SAMPLE_PENDING||s.origin_frame>observed)return;
        double ms=0;
        if(!gpu.poll(s.domain,ms))return;
        s.state=ms>=0?NCMA_GPU_SAMPLE_VALID:NCMA_GPU_SAMPLE_INVALID;
        s.milliseconds=ms>=0?ms:0;
        snapshot.last_resolved=snapshot.current;
    }
    void start(Device& gpu,u64 frame,u64 observed,bool enabled) {
        if(!enabled)return;
        poll(gpu,observed);
        auto& s=snapshot.current.timing;
        if(s.state==NCMA_GPU_SAMPLE_PENDING||s.state==NCMA_GPU_SAMPLE_RECORDING){++s.skipped;return;}
        gpu.stamp(s.domain,true);
        ++s.sequence;s.origin_frame=frame;s.state=NCMA_GPU_SAMPLE_RECORDING;s.milliseconds=0;
    }
    void end(Device& gpu) {
        auto& s=snapshot.current.timing;
        if(s.state!=NCMA_GPU_SAMPLE_RECORDING)return;
        gpu.stamp(s.domain,false);s.state=NCMA_GPU_SAMPLE_PENDING;
    }
    void cancel(bool abandoned) {
        auto& s=snapshot.current.timing;
        if(s.state==NCMA_GPU_SAMPLE_RECORDING||s.state==NCMA_GPU_SAMPLE_PENDING)
            s.state=abandoned?NCMA_GPU_SAMPLE_ABANDONED:NCMA_GPU_SAMPLE_FAILED;
    }
};
}
