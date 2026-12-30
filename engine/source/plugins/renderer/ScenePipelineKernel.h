#pragma once
#include "StaticMeshKernel.h"
#include "contracts/NcmaScenePipeline.h"
#include "contracts/NcmaShaderPipeline.h"
#include "contracts/NcmaShaderStages.h"
#include "PostProcessKernel.h"
#include <memory>
namespace NcmaEngine::Rendering {
class ScenePipelineKernel final {
    Rhi::IRenderBackend& backend;
    Rhi::GraphicsPipelineHandle geometry,shadowPipeline,tone;
    Rhi::BufferHandle constants;
    Rhi::SamplerHandle sampler,shadowSampler;
    Rhi::TextureHandle white,normal;
    // A shadow pass clears its entire D32 target and consumes it within
    // the same serial submission. Only scene depth escapes for readback.
    struct ShadowSurface final {
        Rhi::IRenderBackend& backend;
        Rhi::TextureHandle texture;
        ShadowSurface(Rhi::IRenderBackend& device, const Rhi::TextureDescription& desc, std::string& error)
            : backend(device), texture(device.CreateTexture(desc,error)) {}
        ShadowSurface(const ShadowSurface&) = delete;
        ShadowSurface& operator=(const ShadowSurface&) = delete;
        ~ShadowSurface() { if(texture) backend.DestroyTexture(texture); }
    };
    std::shared_ptr<ShadowSurface> shadow;
public:
    std::unique_ptr<PostProcessKernel> post;
    Rhi::TextureHandle hdr,depth;
    uint64_t lastDepthFrame=0;
    uint32_t width=0,height=0,resolution=0;
    bool environmentCapable=false;
    NcmaGpuResourceV3 environmentKey{};
    std::array<Rhi::TextureHandle,3> environmentTextures{};
    Rhi::SamplerHandle environmentSampler{};
    std::array<float,4> environmentSettings{0,1,0,0};
    uint32_t ConstantBytes() const noexcept {return environmentCapable?416u:400u;}
    uint64_t SurfaceBytes() const noexcept {return static_cast<uint64_t>(width)*height*12+ConstantBytes()+8;}
    uint64_t ShadowBytes() const noexcept {return static_cast<uint64_t>(resolution)*resolution*4;}
    // Called at publication and retirement under the renderer's owner-thread guard.
    uint64_t ExclusiveBytes() const noexcept {return SurfaceBytes()+(shadow.use_count()==1?ShadowBytes():0);}
    explicit ScenePipelineKernel(Rhi::IRenderBackend& b):backend(b){}
    ~ScenePipelineKernel();
    static std::string_view ShaderSource();
    static std::string_view EnvironmentShaderSource();
    struct Programs { Rhi::GraphicsPipelineHandle geometry,shadow,tone; };
    Programs CopyPrograms() const noexcept { return {geometry,shadowPipeline,tone}; }
    bool Initialize(const NcmaScenePipelineDescriptionV4&,std::string&,const NcmaShaderPairV1* = nullptr,
        const NcmaSceneShadersV1* = nullptr,bool environment=false,const ScenePipelineKernel* existing=nullptr);
    bool PrepareShaders(const NcmaSceneShadersV1&,Programs&,std::string&);
    void ReleasePrograms(Programs& p) noexcept { backend.DestroyGraphicsPipeline(p.geometry);backend.DestroyGraphicsPipeline(p.shadow);backend.DestroyGraphicsPipeline(p.tone);p={}; }
    void PublishShaders(Programs& p) noexcept { Programs old{geometry,shadowPipeline,tone};geometry=p.geometry;shadowPipeline=p.shadow;tone=p.tone;p={};ReleasePrograms(old); }
    Rhi::GraphicsPipelineHandle PrepareTone(const NcmaShaderPairV1&,std::string&);
    void PublishTone(Rhi::GraphicsPipelineHandle candidate) noexcept { auto old=tone;tone=candidate;backend.DestroyGraphicsPipeline(old); }
    bool BeginShadow(std::string&);
    bool BeginGeometry(const NcmaSceneFrameV4&,std::string&);
    bool Draw(const StaticMesh&,const NcmaSceneDrawV4&,const NcmaMaterialDescriptionV3&,
        const std::array<Rhi::TextureHandle,6>&,const NcmaSceneFrameV4&,bool,bool,float,std::string&);
    bool Tone(const NcmaSceneFrameV4&,Rhi::TextureHandle,float,std::string&);
};
}
