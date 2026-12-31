#include "Device.h"
#ifdef NCMA_GRAPHICS_PROBE
#include "RendererFaultProbe.h"
#endif
#include "../renderer/GraphicsValidation.h"
#include "../PluginSupport.h"
#include "../WindowsHandle.h"
#include "../platform/PlatformPrivate.h"
#include "../renderer/EnvironmentCookKernel.h"
#include "../contracts/NcmaScenePipeline.h"
#include "../contracts/NcmaEnvironmentScene.h"
#include "../contracts/NcmaEnvironmentGpu.h"
#include "../contracts/NcmaRendererResourceLedger.h"
#include "../contracts/NcmaRendererFrame.h"
#include "../contracts/NcmaPostProcess.h"
#include "../contracts/NcmaUiShaders.h"
#include "../contracts/NcmaUiRender.h"
#include "../contracts/NcmaUiTarget.h"
#include "../contracts/NcmaShader.h"
#include <Windows.h>
#include <bcrypt.h>
#include <Eigen/Dense>
#include <bit>
#include <chrono>
#include <cmath>
#include <cstdio>
#include <numbers>
#include <unordered_map>
#include <unordered_set>
#include <utility>
#include <tuple>

namespace {
using namespace Ncma::Portable;
namespace Rendering=NcmaEngine::Rendering;
using Error=NcmaErrorV1;
#ifdef NCMA_GRAPHICS_PROBE
void injectLoss(uint32_t operation) {
    if(Ncma::FaultProbe::take(operation))
        throw Failure(NCMA_DEVICE_LOST,"Probe loss.",Backend==2?-4:0x8253);
}
#endif
using Key=NcmaGpuResourceV3;
using Clock=std::chrono::steady_clock;
template<class T>using Map=std::unordered_map<u64,T>;
double elapsed(Clock::time_point start){return std::chrono::duration<double,std::milli>(Clock::now()-start).count();}
u64 token(){return NcmaPlugin::NewWindowsHandle();}
bool dimensions(u32 w,u32 h){return w&&h&&w<=4096&&h<=4096;}
bool finite(float value){return std::isfinite(value)!=0;}
bool in(float value,float lo,float hi){return value>=lo && value<=hi;}
template<size_t N> bool range(const float(&values)[N],float lo,float hi) {
    return std::all_of(values,values+N,[&](float x){return in(x,lo,hi);});
}
struct ApprovedProgram {u32 role,variant;const char* hash;};
#include "PortablePrograms.h"
static_assert(ApprovedBackend==Backend);
}
extern "C" __declspec(dllexport) const char NcmaShaderInventory[]=NCMA_SHADER_INVENTORY;
namespace {
bool approved(Bytes code,u32 role,u32 variant=0) {
    if(!code.data()||code.size()<40||code.size()>MiB||code.size()%4)return false;
    std::array<uint8_t,32> digest{};
    if(BCryptHash(BCRYPT_SHA256_ALG_HANDLE,nullptr,0,const_cast<uint8_t*>(code.data()),static_cast<ULONG>(code.size()),
        digest.data(),static_cast<ULONG>(digest.size()))<0)return false;
    constexpr char digits[]="0123456789ABCDEF";
    char hash[64];
    for(size_t i=0;i<digest.size();++i){hash[i*2]=digits[digest[i]>>4];hash[i*2+1]=digits[digest[i]&15];}
    for(const auto& entry:ApprovedPrograms)
        if(entry.role==role&&entry.variant==variant&&!std::memcmp(entry.hash,hash,64))return true;
    return false;
}
struct Mesh {
    BufferRef vertices,indices,source;
    u32 count{},vertexCount{},bindings{},bytes{},skinBytes{};
    u64 frame{};
};
struct Texture {ImageRef image;u32 bytes{},format{},pins{};};
struct List {BufferRef buffer;std::vector<NcmaUiBatchV1> batches;u32 bytes{};};
struct Target {ImageRef color;u32 width{},height{};u64 frame{};};
struct CachedTarget {Target target;u64 revision{},pins{};};
struct UiLease {u64 key{},frame{},revision{};};
struct Material {NcmaMaterialDescriptionV3 data;std::array<ImageRef,6> images;};
struct Environment {
    std::array<ImageRef,3> images;
    std::array<ImageDesc,3> layouts;
    u32 pins{},bytes{};
};
struct Programs {ProgramRef geometry,tone,shadow;};
// Device-local, immutable and bounded. All callers validate the role and the bytecode
// against the offline inventory before looking here. No views or scene assets are held.
struct PreparedProgram {
    Kind kind;
    bool shadows,environment;
    std::vector<uint8_t> first,second;
    ProgramRef value;
};
struct Effects {
    std::vector<ProgramRef> programs;
    std::vector<NcmaPostPassV1> passes;
    std::vector<ImageRef> targets;
    u32 final{};
    u64 bytes{};
};
struct Pipeline {
    Programs programs;
    ImageRef hdr,depth,shadow;
    u32 width{},height{},resolution{};
    bool environment{};
    u64 binding{},bytes{};
    std::array<float,4> settings{};
    std::unique_ptr<Effects> post;
};
struct Renderer {
    u64 handle{},platform{},window{},lastFrame{},lastUi{},lastSkin{},abandoned{},attempt{};
    bool active{},failed{},vsync{},pureUi{};
    u32 faultResult{};
    NcmaRendererDeviceV1 identity{};
    NcmaRendererStatsV1 stats{};
    NcmaRendererFaultV1 fault{};
    NcmaSceneRenderStatsV1 meshStats{};
    NcmaScenePipelineStatsV4 sceneStats{};
    NcmaResourceStatsV3 resources{};
    NcmaSkinStatsV5 skinStats{};
    NcmaUiStatsV1 uiStats{};
    NcmaUiTargetStatsV1 cachedStats{};
    NcmaPostStatsV1 postStats{};
    NcmaEnvironmentGpuStatsV1 envStats{};
    std::array<Timer,4> timers{};
    Messages messages;
    // Destruction is in reverse order. The device outlives all resources and owns in-flight references.
    std::unique_ptr<Device> gpu;
    ImageRef color,white,normal,blackCube,blackLut;
    ProgramRef ui,skin;
    std::vector<PreparedProgram> prepared;
    size_t preparedBytes{};
    Map<Mesh> meshes;
    Map<Texture> textures,images;
    Map<Target> targets;
    Map<List> lists;
    Map<CachedTarget> cached;
    Map<UiLease> leases;
    Map<Material> materials;
    Map<Environment> environments;
    Map<Pipeline> pipelines;
    u64 live() const {
        return meshes.size()+textures.size()+images.size()+targets.size()+lists.size()+cached.size()+leases.size()+materials.size()+environments.size()+pipelines.size();
    }
    template<class T,class K> bool has(const Map<T>& values,K key) const {
        return key.generation==handle && key.value && values.contains(key.value);
    }
    bool timed() const {return (identity.features&NCMA_FEATURE_TIMESTAMPS)!=0;}
    void begin(u64 frame){attempt=frame;timers[0].start(*gpu,frame,lastFrame,timed());}
    void submitted(u64 frame,Clock::time_point start) {
        active=true;lastFrame=frame;attempt=0;++stats.submitted_frames;stats.submit_ms=elapsed(start);
    }
    void stop(u32 result,u32 operation,int32_t native=0) {
        if(!fault.flags)fault={48,1,native?3u:1u,result,handle,attempt?attempt:lastFrame,operation,native,0,Backend};
        if(active)++abandoned;
        if(!failed)faultResult=result;
        failed=true;stats.state=2;active=false;attempt=0;
        for(auto& timer:timers)timer.cancel(operation==NCMA_GPU_FAULT_ABANDON);
        if(gpu)gpu->abandon();
    }
};
const auto loadingThread=std::this_thread::get_id();
std::unique_ptr<Renderer> renderer;
u64 module{};
bool busy{};
NcmaRendererFaultV1 startup{48,1};
struct BusyScope {BusyScope(){busy=true;}~BusyScope(){busy=false;}};
u32 Validate(u64 context,Error* error) {
    if(std::this_thread::get_id()!=loadingThread)return NcmaPlugin::Error(error,NCMA_WRONG_THREAD);
    if(!context||context!=module)return NcmaPlugin::Error(error,NCMA_INVALID_HANDLE);
    if(busy)return NcmaPlugin::Error(error,NCMA_BUSY);
    return NCMA_OK;
}
#include "../renderer/EnvironmentCookServices.inl"

enum class Access { Query, Idle, SceneOnly, Retire, Submit, Active };
template<class F>
u32 run(u64 context,u64 handle,Error* error,Access mode,F action,u32 operation=NCMA_GPU_FAULT_NATIVE_API) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(context,error))return bad;
        if(!renderer || renderer->handle!=handle)return NcmaPlugin::Error(error,NCMA_INVALID_HANDLE);
        auto& r=*renderer;
        if(mode!=Access::Query && mode!=Access::Retire && r.failed)return NcmaPlugin::Error(error,r.faultResult);
        if(mode==Access::SceneOnly && r.pureUi)return NcmaPlugin::Error(error,NCMA_UNSUPPORTED_FEATURE,"Pure UI has no 3D pipeline.");
        if((r.active && (mode==Access::Idle||mode==Access::SceneOnly||mode==Access::Retire))||(!r.active&&mode==Access::Active))
            return NcmaPlugin::Error(error,NCMA_BUSY);
        BusyScope lock;
        try {
#if defined(NCMA_PORTABLE_OPENGL)
            if(mode!=Access::Query)r.gpu->checkOwner(mode==Access::Retire);
#endif
            u32 code=action(r);
            if(code && !error->code)NcmaPlugin::Error(error,code);
            return code;
        } catch(const Failure& e) {
            if(e.result==NCMA_DEVICE_LOST||r.attempt||mode==Access::Active||e.result==NCMA_INTERNAL_ERROR||e.result==NCMA_SHUTDOWN_TIMEOUT)
                r.stop(e.result,operation,e.native);
            return NcmaPlugin::Error(error,e.result,e.what());
        } catch(...) {
            if(r.attempt||mode==Access::Active)r.stop(NCMA_INTERNAL_ERROR,operation);
            throw;
        }
    });
}

#include "Lifetime.inl"
#include "Reporting.inl"
#include "Programs.inl"
#include "Ui.inl"
#include "UiTargets.inl"
#include "Geometry.inl"
#include "Resources.inl"
#include "Effects.inl"
#include "Scene.inl"

u32 NCMA_CALL Query(u64 c,u32 version,void* output,u32 capacity,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(c,error))return bad;
        auto publish=[&](const auto& api)->u32 {
            if(!output)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
            if(capacity<sizeof(api)){
                NcmaPlugin::Error(error,NCMA_BUFFER_TOO_SMALL);error->required_bytes=sizeof(api);return NCMA_BUFFER_TOO_SMALL;
            }
            std::memcpy(output,&api,sizeof(api));return NCMA_OK;
        };
        switch(version) {
        case 1:return publish(NcmaSceneRenderApiV1{48,1,1,CreateMesh,ReleaseMesh<false>,Unavailable,CopyField<&Renderer::meshStats>});
        case 2:return publish(NcmaSceneRenderApiV2{{56,2,3,CreateMesh,ReleaseMesh<false>,Unavailable,CopyField<&Renderer::meshStats>},CreateBindPose});
        case 3:return publish(NcmaResourceRenderApiV3{72,3,0x3c,CreateTexture,CreateMaterial,CreateTarget,ReleaseResource,Unavailable,CopyField<&Renderer::resources>,CaptureTarget});
        case 4:return publish(NcmaScenePipelineApiV4{48,4,7,Unavailable,ReleaseScene,SubmitScene,CopyField<&Renderer::sceneStats>});
        case 5:return publish(NcmaSkinApiV5{56,5,3,Unavailable,ReleaseMesh<true>,UpdateSkin,CaptureSkin,CopyField<&Renderer::skinStats>});
        case 6:return publish(NcmaUiApiV1{64,1,7,Create<true>,UiImage,UiList,ReleaseUi,DrawUi,CopyField<&Renderer::uiStats>});
        case 7:return publish(NcmaUiTargetApiV1{72,1,7,CreateCache,DropCache,ProduceCache,ReadCache,AcquireCache,ReleaseCache,CopyField<&Renderer::cachedStats>});
        case 8:return publish(NcmaShaderApiV1{32,1,1,Unavailable,ValidateIdle});
        case 10:return publish(NcmaShaderStagesApiV1{56,1,3,Unavailable,CreateScene<false>,ReplaceScene<false>,CreateSkin,ReplaceSkin});
        case 11:return publish(NcmaUiShadersApiV1{40,1,1,Unavailable,InstallUi<true>,InstallUi<false>});
        case 12:return publish(NcmaRuntimeShadersApiV1{24,1,1,Admit<false>});
        case 13:return publish(NcmaEnvironmentCookApiV1{32,1,1,CookEnvironment,ValidateEnvironmentCook});
        case 14:return publish(NcmaEnvironmentGpuApiV1{56,1,3,PublishEnvironment,ReleaseEnvironment,ReadEnvironment,CopyField<&Renderer::envStats>,ValidateIdle});
        case 15:return publish(NcmaEnvironmentSceneApiV1{56,1,3,Unavailable,Admit<true>,CreateScene<true>,ReplaceScene<true>,BindEnvironment});
        case 16:return publish(NcmaPostApiV1{40,1,3,ValidatePost,BindPost,CopyField<&Renderer::postStats>});
        case 17:return publish(NcmaRendererFrameApiV1{32,1,1,ReadFrame,Abandon});
        case 18:return publish(NcmaRendererFaultApiV1{24,1,1,ReadFault});
        case 19:return publish(NcmaRendererTimingApiV1{24,1,1,ReadMain});
        case 20:return publish(NcmaRendererWorkTimingApiV1{24,1,3,ReadWork});
        case 21:return publish(NcmaRendererTimingSnapshotApiV1{24,1,7,Snapshot<false>});
        case 22:return publish(NcmaRendererResourceLedgerApiV1{24,1,1,ReadLedger});
        case 24:return publish(NcmaRendererFrameTimingApiV1{40,1,1,Adapter,BeginFrame,Snapshot<true>});
        case 25:return publish(NcmaRendererDeviceApiV1{24,1,Backend,0,CopyField<&Renderer::identity>});
        default:return NcmaPlugin::Error(error,NCMA_ABI_MISMATCH);
        }
    });
}
}
extern "C" NCMA_EXPORT uint32_t NCMA_CALL ncma_plugin_get_api(uint32_t major,uint32_t minor,void* output,uint32_t capacity,NcmaErrorV1* error) noexcept {
    // No legacy reference preview ABI. The Player negotiates 1.2 with device identity.
    if(minor!=2)return NcmaPlugin::Error(error,NCMA_ABI_MISMATCH);
    const NcmaRendererApiV1 base{{152,1,2,NCMA_RENDERER,15,Initialize,Shutdown,Status,Diagnostic},
        Create<false>,Unavailable,Unavailable,Submit,Present,Resize,Stats,WaitIdle,Destroy,Capture};
    const NcmaRendererApiV1_2 table{{base,Unavailable},Query};
    return NcmaPlugin::CopyApi(major,minor,output,capacity,error,table,2);
}
