// Included inside the renderer implementation, sharing its owner-thread guard.
uint32_t NCMA_CALL DescribeFrameAdapter(uint64_t context,uint64_t handle,NcmaFrameAdapterV1* output,NcmaErrorV1* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->uint32_t {
        const auto valid=Instance(context,handle,error);if(valid)return valid;
        if(!output||output->struct_size!=sizeof(*output))return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        NcmaFrameAdapterV1 result{sizeof(*output),1,renderer->vsync?1u:0u};
        ComPtr<IDXGIDevice> device;ComPtr<IDXGIAdapter> adapter;
        DXGI_ADAPTER_DESC desc{};LARGE_INTEGER driver{};
        if(SUCCEEDED(renderer->backend->GetDevice()->QueryInterface(IID_PPV_ARGS(device.GetAddressOf())))&&
           SUCCEEDED(device->GetAdapter(adapter.GetAddressOf()))&&SUCCEEDED(adapter->GetDesc(&desc))) {
            result.flags=1;result.vendor=desc.VendorId;result.device=desc.DeviceId;
            std::memcpy(result.description,desc.Description,sizeof(result.description));result.description[127]=0;
            if(SUCCEEDED(adapter->CheckInterfaceSupport(__uuidof(IDXGIDevice),&driver))) {
                result.flags|=2;result.driver=static_cast<uint64_t>(driver.QuadPart);
            }
        }
        *output=result;return NCMA_OK;
    });
}
uint32_t NCMA_CALL BeginGpuFrame(uint64_t context,uint64_t handle,uint64_t frame,NcmaErrorV1* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->uint32_t {
        const auto valid=Instance(context,handle,error);if(valid)return valid;
        auto& r=*renderer;
        if(r.failed)return NcmaPlugin::Error(error,r.faultResult);
        if(r.active||r.frameSample.timing.state==NCMA_GPU_SAMPLE_RECORDING)return NcmaPlugin::Error(error,NCMA_BUSY);
        if(frame<=r.lastFrame)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        if(!r.frameTiming) {
            auto kernel=std::make_unique<Rendering::GpuWorkTimingKernel>(*r.backend,r.frameSample,r.frameResolved);
            std::string message;
            if(!kernel->Initialize(message))kernel->Invalidate(NCMA_GPU_SAMPLE_FAILED);
            r.frameTiming=std::move(kernel);
        }
        r.frameTiming->Begin(frame);return NCMA_OK;
    });
}
uint32_t NCMA_CALL ReadGpuFrame(uint64_t context,uint64_t handle,uint32_t domain,NcmaGpuTimingSnapshotV1* output,NcmaErrorV1* error) noexcept {
    return NcmaPlugin::Guard(error,[&]()->uint32_t {
        const auto valid=Instance(context,handle,error);if(valid)return valid;
        if(!output||domain!=4)return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT);
        if(renderer->frameTiming)renderer->frameTiming->Resolve();
        NcmaGpuTimingSnapshotV1 s{renderer->frameSample,renderer->frameResolved};
        for(auto* sample:{&s.current,&s.last_resolved}) {
            sample->timing.generation=handle;sample->timing.domain=4;sample->timing.observed_frame=renderer->lastFrame;
        }
        *output=s;return NCMA_OK;
    });
}
