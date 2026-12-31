template<auto Field,class T>
u32 NCMA_CALL CopyField(u64 c,u64 h,T* output,Error* error) noexcept {
    return run(c,h,error,Access::Query,[&](Renderer& r)->u32{
        if(!output)return NCMA_INVALID_ARGUMENT;
        *output=r.*Field;return NCMA_OK;
    });
}
u32 NCMA_CALL ReadLedger(u64 c,u64 h,NcmaRendererResourceLedgerV1* value,u32 capacity,Error* error) noexcept {
    return run(c,h,error,Access::Query,[&](Renderer& r)->u32{
        if(capacity<sizeof(*value)){error->required_bytes=sizeof(*value);error->code=NCMA_BUFFER_TOO_SMALL;return NCMA_BUFFER_TOO_SMALL;}
        if(!value)return NCMA_INVALID_ARGUMENT;
        *value={sizeof(*value),1,h,(r.pureUi?1u:0u)|(r.failed?2u:0u)|(r.active?4u:0u),0,
            {r.meshStats.resident_bytes,r.skinStats.resident_bytes,r.resources.resident_bytes,r.sceneStats.resident_bytes,
             r.envStats.resident_bytes,r.uiStats.resident_bytes,r.cachedStats.resident_bytes,r.postStats.resident_bytes},
            {r.meshes.size(),r.skinStats.meshes,r.textures.size()+r.materials.size()+r.targets.size(),r.pipelines.size(),
             r.environments.size(),r.images.size()+r.lists.size(),r.cached.size(),r.postStats.bindings}};
        return NCMA_OK;
    });
}
u32 NCMA_CALL Adapter(u64 c,u64 h,NcmaFrameAdapterV1* output,Error* error) noexcept {
    return run(c,h,error,Access::Query,[&](Renderer& r)->u32{
        if(!output||output->struct_size!=sizeof(*output))return NCMA_INVALID_ARGUMENT;
        *output={sizeof(*output),1,r.vsync?1u:0u,r.identity.vendor_id,r.identity.device_id,1};
        if(!MultiByteToWideChar(CP_UTF8,0,r.identity.adapter,-1,reinterpret_cast<wchar_t*>(output->description),128))output->flags=0;
        return NCMA_OK;
    });
}
u32 NCMA_CALL BeginFrame(u64 c,u64 h,u64 frame,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(frame<=r.lastFrame)return NCMA_INVALID_ARGUMENT;
        r.timers[3].start(*r.gpu,frame,r.lastFrame,r.timed());return NCMA_OK;
    },NCMA_GPU_FAULT_TIMING);
}
template<bool Whole>
u32 NCMA_CALL Snapshot(u64 c,u64 h,u32 domain,NcmaGpuTimingSnapshotV1* value,Error* error) noexcept {
    return run(c,h,error,Access::Query,[&](Renderer& r)->u32{
        if(!value||(Whole?domain!=4:domain<1||domain>3))return NCMA_INVALID_ARGUMENT;
        auto& timer=r.timers[domain-1];
        if(!r.failed)timer.poll(*r.gpu,domain==2?r.lastSkin:domain==3?std::max(r.lastFrame,timer.snapshot.current.timing.origin_frame):r.lastFrame);
        *value=timer.snapshot;return NCMA_OK;
    },NCMA_GPU_FAULT_TIMING);
}
u32 NCMA_CALL ReadMain(u64 c,u64 h,NcmaGpuSampleV1* output,Error* error) noexcept {
    if(!output)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
    NcmaGpuTimingSnapshotV1 snapshot{};
    auto result=Snapshot<false>(c,h,1,&snapshot,error);
    if(!result)*output=snapshot.current.timing;
    return result;
}
u32 NCMA_CALL ReadWork(u64 c,u64 h,u32 domain,NcmaGpuWorkSampleV1* output,Error* error) noexcept {
    if(!output||domain<2||domain>3)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
    NcmaGpuTimingSnapshotV1 snapshot{};
    auto result=Snapshot<false>(c,h,domain,&snapshot,error);
    if(!result)*output=snapshot.current;
    return result;
}
