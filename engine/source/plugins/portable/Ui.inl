u32 NCMA_CALL UiImage(u64 c,u64 h,const NcmaUiImageV1* d,NcmaUiKeyV1* output,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(!r.ui||!output||!d||d->struct_size!=sizeof(*d)||!d->pixels||!dimensions(d->width,d->height)||
           d->byte_count!=d->width*d->height*4||r.images.size()>=128||r.uiStats.resident_bytes+r.cachedStats.resident_bytes+d->byte_count>128*MiB)
            return NCMA_INVALID_ARGUMENT;
        auto key=token();
        auto image=r.gpu->texture({d->width,d->height},d->pixels);
        r.images.emplace(key,Texture{std::move(image),d->byte_count});
        r.uiStats.resident_bytes+=d->byte_count;r.uiStats.uploaded_bytes+=d->byte_count;
        ++r.uiStats.images;*output={key,h};return NCMA_OK;
    });
}
u32 NCMA_CALL UiList(u64 c,u64 h,const NcmaUiListV1* d,NcmaUiKeyV1* output,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(!r.ui||!output||!d||d->struct_size!=sizeof(*d)||!d->vertices||!d->batches||d->reserved||
            !d->vertex_count||d->vertex_count>65536||!d->batch_count||d->batch_count>4096||r.lists.size()>=64)return NCMA_INVALID_ARGUMENT;
        const u32 bytes=d->vertex_count*52;
        if(r.uiStats.resident_bytes+r.cachedStats.resident_bytes+bytes+sizeof(NcmaUiBatchV1)*d->batch_count>128*MiB)return NCMA_INVALID_ARGUMENT;
        for(const auto& v:std::span(d->vertices,d->vertex_count)) {
            float values[13];std::memcpy(values,&v,sizeof(values));
            if(!range(values,-65536,65536)||!range(v.color,0,1)||v.extent[0]<0||v.extent[1]<0||
                !in(v.radius,0,std::min(v.extent[0],v.extent[1])*.5f))return NCMA_INVALID_ARGUMENT;
        }
        List list{};list.batches.assign(d->batches,d->batches+d->batch_count);
        u32 consumed=0;
        for(auto& b:list.batches) {
            if(!r.has(r.images,b.image))return NCMA_INVALID_HANDLE;
            if(!range(b.clip,0,16384)||b.first_vertex!=consumed||!b.vertex_count||b.vertex_count%3||b.vertex_count>d->vertex_count-consumed)
                return NCMA_INVALID_ARGUMENT;
            consumed+=b.vertex_count;
        }
        if(consumed!=d->vertex_count)return NCMA_INVALID_ARGUMENT;
        auto key=token();list.buffer=r.gpu->buffer(Usage::Vertex,bytes,d->vertices);list.bytes=bytes;
        auto& entry=r.lists.emplace(key,std::move(list)).first->second;
        for(auto& b:entry.batches)++r.images.at(b.image.value).pins;
        r.uiStats.resident_bytes+=bytes;r.uiStats.uploaded_bytes+=bytes;
        ++r.uiStats.lists;*output={key,h};return NCMA_OK;
    });
}
u32 NCMA_CALL ReleaseUi(u64 c,u64 h,NcmaUiKeyV1 key,Error* error) noexcept {
    return run(c,h,error,Access::Retire,[&](Renderer& r)->u32{
        if(r.has(r.lists,key)) {
            auto& list=r.lists.at(key.value);
            for(auto& batch:list.batches)--r.images.at(batch.image.value).pins;
            r.uiStats.resident_bytes-=list.bytes;--r.uiStats.lists;r.lists.erase(key.value);
        }else if(r.has(r.images,key)){
            auto& image=r.images.at(key.value);if(image.pins)return NCMA_BUSY;
            r.uiStats.resident_bytes-=image.bytes;--r.uiStats.images;r.images.erase(key.value);
        }else return NCMA_INVALID_HANDLE;
        return NCMA_OK;
    });
}
void renderUi(Renderer& r,const List& list,const ImageRef& target,u32 width,u32 height,const float* clear,bool overlay) {
    r.gpu->pass(target,{},clear,overlay);
    const float size[4]{static_cast<float>(width),static_cast<float>(height)};
    Call draw{};draw.program=r.ui;draw.vertices=list.buffer;draw.constants=size;draw.byteCount=16;
    for(auto& b:list.batches) {
        const u32 x=static_cast<u32>(std::ceil(b.clip[0])),y=static_cast<u32>(std::ceil(b.clip[1]));
        const u32 right=std::min(static_cast<u32>(b.clip[0]+b.clip[2]),width);
        const u32 bottom=std::min(static_cast<u32>(b.clip[1]+b.clip[3]),height);
        if(right<=x||bottom<=y)continue;
        draw.images[0]=r.images.at(b.image.value).image;
        draw.clip={x,y,right-x,bottom-y};draw.first=b.first_vertex;draw.count=b.vertex_count;
        r.gpu->draw(draw);++r.uiStats.draws;
    }
    r.gpu->endPass();++r.uiStats.submits;
}
u32 NCMA_CALL DrawUi(u64 c,u64 h,const NcmaUiFrameV1* f,Error* error) noexcept {
    return run(c,h,error,Access::Submit,[&](Renderer& r)->u32{
        if(!f||f->struct_size!=sizeof(*f)||f->overlay>1||!f->frame||!range(f->clear,0,1))return NCMA_INVALID_ARGUMENT;
        if(!r.ui||!r.has(r.lists,f->list))return NCMA_INVALID_HANDLE;
        if(f->frame<=r.lastUi||(f->overlay?(!r.active||f->frame!=r.lastFrame):(r.active||f->frame<=r.lastFrame)))return NCMA_BUSY;
        const auto& list=r.lists.at(f->list.value);
        auto start=Clock::now();
        if(!f->overlay)r.begin(f->frame);else r.attempt=f->frame;
        renderUi(r,list,r.color,r.stats.width,r.stats.height,f->clear,f->overlay!=0);r.lastUi=f->frame;
        if(!f->overlay)r.submitted(f->frame,start);else r.attempt=0;
        return NCMA_OK;
    },NCMA_GPU_FAULT_EXECUTION);
}
