u32 NCMA_CALL CreateCache(u64 c,u64 h,const NcmaUiTargetDescriptionV1* d,NcmaUiKeyV1* output,Error* e) noexcept {
    return run(c,h,e,Access::Idle,[&](Renderer& r)->u32{
        if(!r.ui||!d||!output||d->struct_size!=16||d->reserved||!dimensions(d->width,d->height)||
            r.cached.size()>=4||r.cachedStats.resident_bytes+r.uiStats.resident_bytes+d->width*d->height*4>128*MiB)
            return NCMA_INVALID_ARGUMENT;
        auto id=token();
        r.cached.emplace(id,CachedTarget{{r.gpu->texture({d->width,d->height}),d->width,d->height}});
        ++r.cachedStats.targets;r.cachedStats.resident_bytes+=d->width*d->height*4;*output={id,h};return NCMA_OK;
    });
}
u32 NCMA_CALL DropCache(u64 c,u64 h,NcmaUiKeyV1 key,Error* e) noexcept {
    return run(c,h,e,Access::Retire,[&](Renderer& r)->u32{
        if(!r.has(r.cached,key))return NCMA_INVALID_HANDLE;
        const auto& entry=r.cached.at(key.value);if(entry.pins)return NCMA_BUSY;
        r.cachedStats.resident_bytes-=entry.target.width*entry.target.height*4;--r.cachedStats.targets;
        r.cached.erase(key.value);return NCMA_OK;
    });
}
u32 NCMA_CALL ProduceCache(u64 c,u64 h,const NcmaUiTargetFrameV1* f,Error* e) noexcept {
    return run(c,h,e,Access::Idle,[&](Renderer& r)->u32{
        if(!f||f->struct_size!=72||f->reserved||!range(f->clear,0,1)||f->frame<=r.lastFrame)return NCMA_INVALID_ARGUMENT;
        if(!r.has(r.cached,f->target)||!r.has(r.lists,f->list))return NCMA_INVALID_HANDLE;
        auto& entry=r.cached.at(f->target.value);auto& t=entry.target;
        if(!f->content_revision||f->content_revision<=entry.revision||f->frame<t.frame)return NCMA_INVALID_ARGUMENT;
        if(entry.pins)return NCMA_BUSY;
        r.attempt=f->frame;auto& timer=r.timers[2];auto& current=timer.snapshot.current;
        u64 sequence=current.timing.sequence;
        timer.start(*r.gpu,f->frame,std::max(r.lastFrame,current.timing.origin_frame),r.timed());
        if(sequence!=current.timing.sequence){current.resource=f->target.value;current.content_revision=f->content_revision;}
        renderUi(r,r.lists.at(f->list.value),t.color,t.width,t.height,f->clear,false);
        timer.end(*r.gpu);
        t.frame=f->frame;entry.revision=f->content_revision;r.attempt=0;++r.cachedStats.productions;return NCMA_OK;
    },NCMA_GPU_FAULT_EXECUTION);
}
u32 NCMA_CALL ReadCache(u64 c,u64 h,NcmaUiKeyV1 key,uint8_t* output,u32 bytes,Error* e) noexcept {
    return run(c,h,e,Access::Idle,[&](Renderer& r)->u32{
        if(!r.has(r.cached,key))return NCMA_INVALID_HANDLE;
        auto& t=r.cached.at(key.value).target;
        if(!t.frame||!output||bytes!=t.width*t.height*4)return NCMA_INVALID_ARGUMENT;
        r.gpu->read(t.color,output,bytes);return NCMA_OK;
    },NCMA_GPU_FAULT_READBACK);
}
u32 NCMA_CALL AcquireCache(u64 c,u64 h,NcmaUiKeyV1 key,u64 revision,u64 frame,NcmaUiKeyV1* output,Error* e) noexcept {
    return run(c,h,e,Access::Idle,[&](Renderer& r)->u32{
        if(!r.has(r.cached,key))return NCMA_INVALID_HANDLE;
        auto& entry=r.cached.at(key.value);
        if(!output||!revision||entry.revision!=revision||frame<entry.target.frame||frame<=r.lastFrame)return NCMA_INVALID_ARGUMENT;
        if(r.leases.size()>=64)return NCMA_BUSY;
        auto id=token();r.leases.emplace(id,UiLease{key.value,frame,revision});
        ++entry.pins;++r.cachedStats.presentations;++r.cachedStats.leases;*output={id,h};return NCMA_OK;
    });
}
u32 NCMA_CALL ReleaseCache(u64 c,u64 h,NcmaUiKeyV1 key,Error* e) noexcept {
    return run(c,h,e,Access::Query,[&](Renderer& r)->u32{
        if(!r.has(r.leases,key))return NCMA_INVALID_HANDLE;
        --r.cached.at(r.leases.at(key.value).key).pins;r.leases.erase(key.value);--r.cachedStats.leases;return NCMA_OK;
    });
}
