u32 NCMA_CALL Initialize(const uint8_t* input,u32 size,u64* output,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(std::this_thread::get_id()!=loadingThread)return NcmaPlugin::Error(error,NCMA_WRONG_THREAD);
        if(!output||input||size)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        if(module)return NcmaPlugin::Error(error,NCMA_BUSY);
        module=token();*output=module;startup={48,1};return NCMA_OK;
    });
}
u32 NCMA_CALL Shutdown(u64 context,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(context,error))return bad;
        if(renderer)return NcmaPlugin::Error(error,NCMA_BUSY);
        module=0;return NCMA_OK;
    });
}
u32 NCMA_CALL Status(u64 context,NcmaModuleStatusV1* output,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(context,error))return bad;
        if(!output)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        *output={sizeof(*output),renderer&&renderer->failed?2u:1u,renderer?1+renderer->live():0,0,renderer?renderer->stats.presents:0};
        return NCMA_OK;
    });
}
u32 NCMA_CALL Diagnostic(u64 context,uint8_t* output,u32 capacity,u32* required,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(context,error))return bad;
        if(!required||(capacity&&!output))return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        *required=0;if(!renderer)return NCMA_OK;
        std::lock_guard lock(renderer->messages.mutex);
        std::string message=renderer->messages.text;
        message+="programs="+std::to_string(renderer->prepared.size())+
            " programKeyBytes="+std::to_string(renderer->preparedBytes)+"\n";
        message+=renderer->gpu->allocationReport();
        *required=static_cast<u32>(message.size());
        if(capacity<*required){NcmaPlugin::Error(error,NCMA_BUFFER_TOO_SMALL);error->required_bytes=*required;return NCMA_BUFFER_TOO_SMALL;}
        if(*required)std::memcpy(output,message.data(),*required);
        return NCMA_OK;
    });
}
template<bool Pure>
u32 NCMA_CALL Create(u64 context,const NcmaRendererDescriptionV1* d,u64* output,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(context,error))return bad;
        if(!d||!output||d->struct_size!=48||d->validation>1||d->vsync>1||!dimensions(d->width,d->height)||d->reserved[0]||d->reserved[1])
            return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        if(d->backend!=Backend)return NcmaPlugin::Error(error,NCMA_UNSUPPORTED_FEATURE,"Requested backend differs from the installed renderer.");
        if(renderer)return NcmaPlugin::Error(error,NCMA_BUSY);
        auto r=std::make_unique<Renderer>();r->handle=token();r->platform=d->platform_module;r->window=d->window;
        GLFWwindow* window=nullptr;
        if(auto bad=ncma_platform_borrow_window_v1(r->platform,r->window,&window,error))return bad;
        BusyScope lock;startup={48,1};
        const auto generation=r->handle;
        auto rollback=[&](u32 result,int32_t native) {
            startup={48,1,native?3u:1u,result,generation,0,NCMA_GPU_FAULT_STARTUP,native,0,Backend};
            r.reset();Error ignored{};ncma_platform_release_window_v1(d->platform_module,d->window,&ignored);
        };
        try {
            r->pureUi=Pure;r->vsync=d->vsync!=0;
            r->identity={448,1,Backend,Pure?1u:0u,generation};r->identity.max_dimension=4096;r->identity.samples=1;
#ifdef NCMA_GRAPHICS_PROBE
            injectLoss(NCMA_GPU_FAULT_STARTUP);
#endif
            r->gpu=std::make_unique<Device>(window,*d,r->identity,r->messages);
            r->color=r->gpu->texture({d->width,d->height});
            r->stats={88,1,d->width,d->height};r->fault={48,1,0,0,generation,0,0,0,0,Backend};
            r->meshStats={56,0,generation};r->resources={72,0,generation};r->skinStats={96,32,generation};
            r->sceneStats={72,4096,generation};r->uiStats={64,Pure?1u:0u,generation};r->postStats={72,1,generation};
            r->cachedStats={56,0,generation};r->envStats={64,1};r->envStats.budget_bytes=32*MiB;
            for(u32 i=0;i<4;++i)r->timers[i].init(generation,i+1);
            {
                std::lock_guard guard(r->messages.mutex);
                r->messages.text+=std::string(r->identity.adapter)+" driver="+r->identity.driver+" API="+
                    std::to_string(r->identity.api_major)+"."+std::to_string(r->identity.api_minor)+" features="+std::to_string(r->identity.features)+"\n";
            }
#ifdef NCMA_GRAPHICS_PROBE
            if(Ncma::FaultProbe::take(Ncma::FaultProbe::WrongBackend))r->identity.backend=1;
            if(Ncma::FaultProbe::take(Ncma::FaultProbe::MissingFeature))r->identity.features&=~uint64_t(NCMA_FEATURE_READBACK);
#endif
            *output=generation;renderer=std::move(r);return NCMA_OK;
        } catch(const Failure& e){rollback(e.result,e.native);return NcmaPlugin::Error(error,e.result,e.what());}
          catch(...){rollback(NCMA_INTERNAL_ERROR,0);throw;}
    });
}
u32 NCMA_CALL Destroy(u64 context,u64 handle,Error* error) noexcept {
    return run(context,handle,error,Access::Retire,[&](Renderer& r)->u32{
        if(r.live())return NCMA_BUSY;
#ifdef NCMA_GRAPHICS_PROBE
        if(Ncma::FaultProbe::take(NCMA_GPU_FAULT_WAIT_TIMEOUT)){
            if(!r.fault.flags)r.fault={48,1,1,NCMA_SHUTDOWN_TIMEOUT,r.handle,r.lastFrame,NCMA_GPU_FAULT_WAIT_TIMEOUT,0,0,Backend};
            return NCMA_SHUTDOWN_TIMEOUT;
        }
#endif
        if(!r.failed)r.gpu->wait();
        const auto platform=r.platform,window=r.window;
        renderer.reset();
        return ncma_platform_release_window_v1(platform,window,error);
    });
}
u32 NCMA_CALL Stats(u64 context,u64 handle,NcmaRendererStatsV1* output,Error* error) noexcept {
    return run(context,handle,error,Access::Query,[&](Renderer& r)->u32{
        if(!output)return NCMA_INVALID_ARGUMENT;
        const auto& sample=r.timers[0].snapshot.last_resolved.timing;
        r.stats.gpu_sample_valid=!r.failed&&sample.state==NCMA_GPU_SAMPLE_VALID;
        r.stats.gpu_ms=r.stats.gpu_sample_valid?sample.milliseconds:0;
        std::lock_guard lock(r.messages.mutex);
        r.stats.validation_errors=r.messages.errors;r.stats.validation_warnings=r.messages.warnings;
        *output=r.stats;return NCMA_OK;
    });
}
u32 NCMA_CALL WaitIdle(u64 c,u64 h,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[](Renderer& r){r.gpu->wait();return NCMA_OK;},NCMA_GPU_FAULT_WAIT_POLL);
}
u32 NCMA_CALL Resize(u64 c,u64 h,u32 width,u32 height,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(!dimensions(width,height))return NCMA_INVALID_ARGUMENT;
        if(width==r.stats.width&&height==r.stats.height)return NCMA_OK;
        auto fresh=r.gpu->texture({width,height});
        r.gpu->resize(width,height);r.color=std::move(fresh);r.stats.width=width;r.stats.height=height;
        return NCMA_OK;
    },NCMA_GPU_FAULT_RESIZE);
}
u32 NCMA_CALL Present(u64 c,u64 h,Error* error) noexcept {
    return run(c,h,error,Access::Active,[&](Renderer& r)->u32{
        const auto start=Clock::now();
        r.timers[0].end(*r.gpu);r.timers[3].end(*r.gpu);
#ifdef NCMA_GRAPHICS_PROBE
        injectLoss(NCMA_GPU_FAULT_PRESENT);
#endif
        if(r.gpu->present(r.color))++r.stats.presents;
        else ++r.abandoned;
        r.active=false;r.stats.present_ms=elapsed(start);
        return NCMA_OK;
    },NCMA_GPU_FAULT_PRESENT);
}
u32 NCMA_CALL Capture(u64 c,u64 h,uint8_t* output,u32 capacity,u32* required,Error* error) noexcept {
    return run(c,h,error,Access::Active,[&](Renderer& r)->u32{
        if(!required)return NCMA_INVALID_ARGUMENT;
        *required=r.stats.width*r.stats.height*4;
        if(capacity<*required){error->required_bytes=*required;error->code=NCMA_BUFFER_TOO_SMALL;return NCMA_BUFFER_TOO_SMALL;}
        if(!output)return NCMA_INVALID_ARGUMENT;
#ifdef NCMA_GRAPHICS_PROBE
        injectLoss(NCMA_GPU_FAULT_READBACK);
#endif
        r.gpu->read(r.color,output,*required);return NCMA_OK;
    },NCMA_GPU_FAULT_READBACK);
}
u32 NCMA_CALL Submit(u64 c,u64 h,const NcmaRenderFrameV1* f,const NcmaRenderPassV1* p,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(!f||!p||f->struct_size!=112||f->frame<=r.lastFrame||f->reserved||f->pass_count!=1||
           p->operation!=NCMA_RENDER_CLEAR||p->resources||p->shader_contract||!range(p->color,0,1))return NCMA_INVALID_ARGUMENT;
        const auto start=Clock::now();r.begin(f->frame);
#ifdef NCMA_GRAPHICS_PROBE
        injectLoss(NCMA_GPU_FAULT_EXECUTION);
#endif
        r.gpu->pass(r.color,{},p->color);r.gpu->endPass();r.submitted(f->frame,start);return NCMA_OK;
    },NCMA_GPU_FAULT_EXECUTION);
}
u32 NCMA_CALL ReadFrame(u64 c,u64 h,NcmaRendererFrameStateV1* output,Error* error) noexcept {
    return run(c,h,error,Access::Query,[&](Renderer& r)->u32{
        if(!output)return NCMA_INVALID_ARGUMENT;
        *output={40,1,(r.active?1u:0u)|(r.failed?2u:0u),0,h,r.lastFrame,r.abandoned};return NCMA_OK;
    });
}
u32 NCMA_CALL Abandon(u64 c,u64 h,u64 frame,Error* error) noexcept {
    return run(c,h,error,Access::Active,[&](Renderer& r)->u32{
        if(!frame||frame!=r.lastFrame)return NCMA_INVALID_ARGUMENT;
        r.stop(NCMA_INTERNAL_ERROR,NCMA_GPU_FAULT_ABANDON);return NCMA_OK;
    });
}
u32 NCMA_CALL ReadFault(u64 c,u64 h,NcmaRendererFaultV1* output,Error* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->u32{
        if(auto bad=Validate(c,error))return bad;
        if(h&&(!renderer||renderer->handle!=h))return NcmaPlugin::Error(error,NCMA_INVALID_HANDLE);
        if(!output)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        *output=h?renderer->fault:startup;return NCMA_OK;
    });
}
