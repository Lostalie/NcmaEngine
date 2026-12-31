bool transformValid(const float* model,const float* normal,double threshold) {
    using Matrix=Eigen::Map<const Eigen::Matrix4f>;
    if(!Matrix(model).allFinite()||!Matrix(normal).allFinite()||model[3]||model[7]||model[11]||model[15]!=1)return false;
    double determinant=Matrix(model).block<3,3>(0,0).cast<double>().determinant();
    if(!(determinant>threshold))return false;
    for(int row=0;row<3;++row)for(int col=0;col<3;++col){
        double dot=0;
        for(int k=0;k<3;++k)dot+=static_cast<double>(model[row*4+k])*normal[col*4+k];
        if(std::abs(dot-(row==col?1.:0.))>.01)return false;
    }
    return true;
}
bool verticesValid(const NcmaMeshDescriptionV1& d,u32 layout,u32 bindings) {
    if(d.struct_size!=(layout==1?48u:layout==2?64u:56u)||d.layout!=layout||d.stride!=(layout==1?48u:80u)||d.reserved||
       !d.vertices||!d.indices||!d.vertex_count||!d.index_count||d.index_count%3||
       static_cast<u64>(d.vertex_count)*d.stride!=d.vertex_bytes||static_cast<u64>(d.index_count)*4!=d.index_bytes||
       static_cast<u64>(d.vertex_bytes)+d.index_bytes>64*MiB)return false;
    for(u32 i=0;i<d.vertex_count;++i){
        const auto* row=d.vertices+static_cast<size_t>(i)*d.stride;
        float v[12];std::memcpy(v,row,48);
        for(float x:v)if(!finite(x))return false;
        float n=0,t=0,dot=0;
        for(int k=0;k<3;++k){
            if(layout==3&&std::abs(v[k])>1e6f)return false;
            n+=v[k+3]*v[k+3];t+=v[k+8]*v[k+8];dot+=v[k+3]*v[k+8];
        }
        if(std::abs(n-1)>.002f||std::abs(t-1)>.002f||std::abs(dot)>.002f||std::abs(v[11])!=1)return false;
        if(layout==1)continue;
        float weights[4];u32 joints[4]{};
        if(layout==2){
            uint16_t shortIndices[4];u64 padding{};
            std::memcpy(shortIndices,row+48,8);std::copy_n(shortIndices,4,joints);
            std::memcpy(weights,row+56,16);std::memcpy(&padding,row+72,8);
            if(padding)return false;
        }else{std::memcpy(joints,row+48,16);std::memcpy(weights,row+64,16);}
        float total=0;
        for(int k=0;k<4;++k) {
            if(!in(weights[k],0,1)||((layout==3||weights[k]>0)&&joints[k]>=bindings))return false;
            total+=weights[k];
        }
        if(std::abs(total-1)>.001f)return false;
    }
    for(u32 i=0;i<d.index_count;++i)if(d.indices[i]>=d.vertex_count)return false;
    return true;
}
u32 publishMesh(Renderer& r,const NcmaMeshDescriptionV1& d,Key* output,u32 bindings=0,const NcmaComputeShaderV1* program=nullptr) {
    const u64 cost=static_cast<u64>(d.vertex_count)*48+d.index_bytes;
    if(r.meshes.size()>=128||cost+r.meshStats.resident_bytes>256*MiB)return NCMA_INVALID_ARGUMENT;
    const u64 skinCost=cost+d.vertex_bytes;
    Mesh mesh{};mesh.count=d.index_count;mesh.vertexCount=d.vertex_count;mesh.bytes=static_cast<u32>(cost);
    auto compute=r.skin;
    if(program) {
        if(!(r.identity.features&NCMA_FEATURE_COMPUTE))return NCMA_UNSUPPORTED_FEATURE;
        if(skinCost>64*MiB||skinCost+r.skinStats.resident_bytes>512*MiB||r.skinStats.meshes>=64)return NCMA_INVALID_ARGUMENT;
        if(!compute)compute=prepareProgram(r,Kind::Skin,{program->bytecode,program->bytes});
        mesh.bindings=bindings;mesh.skinBytes=static_cast<u32>(skinCost);
        mesh.source=r.gpu->buffer(Usage::SkinInput,d.vertex_bytes,d.vertices);
        mesh.vertices=r.gpu->buffer(Usage::SkinOutput,d.vertex_count*48);
    }else if(d.layout==2) {
        // BindPoseMeshUploadData already supplies bind-space positions; match DX11's first 48 bytes.
        std::vector<uint8_t> packed(d.vertex_count*48);
        for(u32 i=0;i<d.vertex_count;++i)std::memcpy(packed.data()+48*i,d.vertices+80*i,48);
        mesh.vertices=r.gpu->buffer(Usage::Vertex,static_cast<u32>(packed.size()),packed.data());
    }else mesh.vertices=r.gpu->buffer(Usage::Vertex,d.vertex_bytes,d.vertices);
    mesh.indices=r.gpu->buffer(Usage::Index,d.index_bytes,d.indices);
    const auto id=token();r.meshes.emplace(id,std::move(mesh));
    if(program){r.skin=std::move(compute);r.skinStats.resident_bytes+=skinCost;++r.skinStats.meshes;++r.skinStats.creates;}
    ++r.meshStats.live_meshes;++r.meshStats.mesh_creates;r.meshStats.resident_bytes+=cost;
    r.meshStats.uploaded_bytes+=d.vertex_bytes+d.index_bytes;*output={id,r.handle};return NCMA_OK;
}
u32 NCMA_CALL CreateMesh(u64 c,u64 h,const NcmaMeshDescriptionV1* d,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!output||!verticesValid(*d,1,0))return NCMA_INVALID_ARGUMENT;
        return publishMesh(r,*d,output);
    });
}
u32 NCMA_CALL CreateBindPose(u64 c,u64 h,const NcmaBindPoseMeshDescriptionV2* d,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!output||d->mesh.struct_size!=sizeof(*d)||!d->palette||!d->palette_count||d->palette_count>4096||
            d->palette_bytes!=d->palette_count*64)return NCMA_INVALID_ARGUMENT;
        const auto& base=d->mesh;
        if(!verticesValid(base,2,d->palette_count))return NCMA_INVALID_ARGUMENT;
        for(u32 i=0;i<d->palette_count;++i) {
            const auto* m=d->palette+i*16;
            if(!Eigen::Map<const Eigen::Matrix4f>(m).allFinite()||m[3]||m[7]||m[11]||m[15]!=1)return NCMA_INVALID_ARGUMENT;
        }
        return publishMesh(r,base,output);
    });
}
u32 NCMA_CALL CreateSkin(u64 c,u64 h,const NcmaSkinMeshV5* d,const NcmaComputeShaderV1* program,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!program||!output||!validCompute(*program)||d->reserved||!d->binding_count||d->binding_count>1024||
           !verticesValid(d->mesh,3,d->binding_count))return NCMA_INVALID_ARGUMENT;
        return publishMesh(r,d->mesh,output,d->binding_count,program);
    });
}
u32 NCMA_CALL ReplaceSkin(u64 c,u64 h,const NcmaComputeShaderV1* program,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!program||!validCompute(*program)||!r.skin)return NCMA_INVALID_ARGUMENT;
        r.skin=prepareProgram(r,Kind::Skin,{program->bytecode,program->bytes});
        for(auto& entry:r.meshes)entry.second.frame=0;
        return NCMA_OK;
    });
}
template<bool Skin>
u32 NCMA_CALL ReleaseMesh(u64 c,u64 h,Key key,Error* e) noexcept {
    return run(c,h,e,Access::Retire,[&](Renderer& r)->u32{
        if(!r.has(r.meshes,key))return NCMA_INVALID_HANDLE;
        auto& mesh=r.meshes.at(key.value);
        if(Skin!=(mesh.bindings!=0))return NCMA_INVALID_HANDLE;
        if constexpr(Skin) {
            r.skinStats.resident_bytes-=mesh.skinBytes;
            if(!--r.skinStats.meshes)r.skin.reset();
        }
        --r.meshStats.live_meshes;r.meshStats.resident_bytes-=mesh.bytes;
        r.meshes.erase(key.value);return NCMA_OK;
    });
}
u32 NCMA_CALL UpdateSkin(u64 c,u64 h,const NcmaSkinBatchV5* group,const NcmaSkinRequestV5* requests,const NcmaSkinPaletteV5* data,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!r.skin||!group||group->struct_size!=32||group->generation!=h||group->reserved||!requests||!data||
           group->frame<=r.lastFrame||group->frame<=r.lastSkin||!group->request_count||group->request_count>32||
           !group->palette_count||group->palette_count>32768)return NCMA_INVALID_ARGUMENT;
        auto jobs=std::span(requests,group->request_count);
        auto palette=std::span(data,group->palette_count);
        u32 next=0;u64 total=0;
        for(size_t i=0;i<jobs.size();++i) {
            const auto& job=jobs[i];
            if(!r.has(r.meshes,job.mesh))return NCMA_INVALID_HANDLE;
            for(size_t j=0;j<i;++j)if(jobs[j].mesh.value==job.mesh.value)return NCMA_INVALID_ARGUMENT;
            auto& mesh=r.meshes.at(job.mesh.value);
            if(!mesh.bindings||job.palette_offset!=next||job.palette_count!=mesh.bindings||mesh.bindings>group->palette_count-next)
                return NCMA_INVALID_ARGUMENT;
            next+=mesh.bindings;total+=mesh.vertexCount;
        }
        if(next!=group->palette_count)return NCMA_INVALID_ARGUMENT;
        for(auto& row:palette)if(!range(row.model,-1e8f,1e8f)||!range(row.normal,-1e8f,1e8f)||
            !transformValid(row.model,row.normal,1e-15))return NCMA_INVALID_ARGUMENT;
        auto start=Clock::now();r.attempt=group->frame;r.gpu->palette(palette);
        r.timers[1].start(*r.gpu,group->frame,r.lastSkin,r.timed());
        for(auto& job:jobs){
            auto& m=r.meshes.at(job.mesh.value);
            r.gpu->dispatch(r.skin,m.source,m.vertices,m.vertexCount,job.palette_offset);
            m.frame=group->frame;
        }
        r.timers[1].end(*r.gpu);r.lastSkin=group->frame;r.attempt=0;
        ++r.skinStats.batches;r.skinStats.vertices+=total;r.skinStats.palette_bytes+=palette.size_bytes();
        r.skinStats.cpu_ms=elapsed(start);return NCMA_OK;
    },NCMA_GPU_FAULT_EXECUTION);
}
u32 NCMA_CALL CaptureSkin(u64 c,u64 h,Key key,uint8_t* output,u32 size,Error* e) noexcept {
    return run(c,h,e,Access::Submit,[&](Renderer& r)->u32{
        if(!r.has(r.meshes,key))return NCMA_INVALID_HANDLE;
        const auto& m=r.meshes.at(key.value);
        if(!m.bindings||!m.frame||!output||size!=m.vertexCount*48)return NCMA_INVALID_ARGUMENT;
        r.gpu->read(m.vertices,output,size);++r.skinStats.captures;return NCMA_OK;
    },NCMA_GPU_FAULT_READBACK);
}
