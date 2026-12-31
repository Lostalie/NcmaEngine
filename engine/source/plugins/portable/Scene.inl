template<bool EnvironmentProfile>
u32 NCMA_CALL CreateScene(u64 c,u64 h,const NcmaScenePipelineDescriptionV4* d,const NcmaSceneShadersV1* code,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!output||!d||!code||d->struct_size!=16||!dimensions(d->width,d->height)||r.pipelines.size()>=8)return NCMA_INVALID_ARGUMENT;
        const auto resolution=d->shadow_resolution;
        if((resolution&&(resolution<256||resolution>2048||!std::has_single_bit(resolution)))||
            !validScene(*code,resolution!=0,EnvironmentProfile))return NCMA_INVALID_ARGUMENT;
        Pipeline p{};p.width=d->width;p.height=d->height;p.resolution=resolution;p.environment=EnvironmentProfile;
        p.bytes=static_cast<u64>(p.width)*p.height*12+resolution*resolution*4+(EnvironmentProfile?424:408);
        if(r.sceneStats.resident_bytes+p.bytes>512*MiB)return NCMA_INVALID_ARGUMENT;
        p.programs=prepare(r,*code,resolution!=0,EnvironmentProfile);
        p.hdr=r.gpu->texture({p.width,p.height,Format::Hdr});p.depth=r.gpu->texture({p.width,p.height,Format::Depth});
        if(resolution)p.shadow=r.gpu->texture({resolution,resolution,Format::Depth});
        if(!r.white) {
            const uint8_t white[4]{255,255,255,255};r.white=r.gpu->texture({1,1},white);
        }
        if(!r.normal) {
            const uint8_t normal[4]{128,128,255,255};r.normal=r.gpu->texture({1,1},normal);
        }
        if constexpr(EnvironmentProfile) {
            const float clear[24]{};
            if(!r.blackCube)r.blackCube=r.gpu->texture({1,1,Format::Float4,1,6},clear);
            if(!r.blackLut)r.blackLut=r.gpu->texture({1,1,Format::Float2},clear);
        }
        auto id=token();
        const auto bytes=p.bytes;r.pipelines.emplace(id,std::move(p));
        ++r.sceneStats.creates;++r.sceneStats.pipelines;r.sceneStats.resident_bytes+=bytes;
        *output={id,h};return NCMA_OK;
    });
}
template<bool EnvironmentProfile>
u32 NCMA_CALL ReplaceScene(u64 c,u64 h,Key key,const NcmaSceneShadersV1* code,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!r.has(r.pipelines,key))return NCMA_INVALID_HANDLE;
        auto& scene=r.pipelines.at(key.value);
        if(!code||scene.environment!=EnvironmentProfile||!validScene(*code,scene.resolution!=0,EnvironmentProfile))return NCMA_INVALID_ARGUMENT;
        scene.programs=prepare(r,*code,scene.resolution!=0,EnvironmentProfile);return NCMA_OK;
    });
}
u32 NCMA_CALL ReleaseScene(u64 c,u64 h,Key key,Error* e) noexcept {
    return run(c,h,e,Access::Retire,[&](Renderer& r)->u32{
        if(!r.has(r.pipelines,key))return NCMA_INVALID_HANDLE;
        auto& p=r.pipelines.at(key.value);
        if(p.binding)--r.environments.at(p.binding).pins;
        clearPost(r,p);--r.sceneStats.pipelines;r.sceneStats.resident_bytes-=p.bytes;r.pipelines.erase(key.value);
        if(r.pipelines.empty()){r.white.reset();r.normal.reset();r.blackCube.reset();r.blackLut.reset();}
        return NCMA_OK;
    });
}
bool invertible(const float* values) {
    Eigen::Map<const Eigen::Matrix4f> matrix(values);
    return matrix.allFinite()&&std::abs(matrix.cast<double>().determinant())>=1e-20;
}
bool validDraw(const Renderer& r,const NcmaSceneDrawV4& item,u64 frame) {
    const auto& draw=item.draw;const auto& values=item.override_surface;
    if(!r.has(r.meshes,draw.mesh)||!r.has(r.materials,draw.material))return false;
    const auto& mesh=r.meshes.at(draw.mesh.value);
    return (!mesh.bindings||mesh.frame==frame)&&!draw.reserved[0]&&!draw.reserved[1]&&draw.index_count&&
        draw.first_index%3==0&&draw.index_count%3==0&&draw.first_index<=mesh.count&&draw.index_count<=mesh.count-draw.first_index&&
        invertible(draw.model_view_projection)&&transformValid(draw.model,draw.normal_matrix,1e-8)&&
        in(values[0],0,1)&&in(values[1],.045f,1)&&(values[2]==0||values[2]==1)&&(values[3]==0||values[3]==1);
}
bool validFrame(const NcmaSceneFrameV4& f,const Pipeline& p,u32 width,u32 height) {
    const auto& b=f.base;
    if(!range(b.viewport,0,4096)||b.viewport[2]!=p.width||b.viewport[3]!=p.height||
        b.viewport[0]+b.viewport[2]>width||b.viewport[1]+b.viewport[3]>height||
        !range(b.clear,0,1)||b.camera[3]!=1||b.light_direction[3]!=0||!invertible(f.light_view_projection))return false;
    float length=0;
    for(u32 i=0;i<4;++i){
        if(!finite(b.camera[i])||!in(b.light_color[i],0,i==3?100000.f:16.f))return false;
        length+=b.light_direction[i]*b.light_direction[i];
    }
    return finite(length)&&length>=.0001f&&in(f.shadow[0],0,.1f)&&in(f.shadow[1],0,.1f)&&
        (f.shadow[2]==0||f.shadow[2]==1)&&in(f.shadow[3],1,16);
}
void executeDraw(Renderer& r,const Pipeline& p,const NcmaSceneFrameV4& f,const NcmaSceneDrawV4& item,bool shadow,float ambient) {
    const auto& b=f.base;const auto& d=item.draw;
    const auto& m=r.materials.at(d.material.value);const auto& mesh=r.meshes.at(d.mesh.value);
    float constants[104]{};
    std::memcpy(constants,d.model_view_projection,64);std::memcpy(constants+16,d.model,64);
    std::memcpy(constants+32,d.normal_matrix,64);std::memcpy(constants+48,f.light_view_projection,64);
    std::memcpy(constants+64,m.data.base_color,16);std::memcpy(constants+68,m.data.emissive,16);std::memcpy(constants+72,m.data.surface,16);
    if(item.override_surface[2])std::memcpy(constants+72,item.override_surface,8);
    std::memcpy(constants+76,b.camera,16);std::memcpy(constants+80,b.light_direction,16);std::memcpy(constants+84,b.light_color,16);
    if(item.override_surface[3])constants[87]=0;
    constants[88]=b.exposure;constants[89]=ambient;constants[90]=p.resolution?1.f:0.f;constants[91]=static_cast<float>(m.data.flags);
    for(u32 channel=0;channel<3;++channel)constants[92+channel]=static_cast<float>((m.data.channels[0]>>(channel*8))&255);
    constants[95]=p.resolution?1.f/static_cast<float>(p.resolution):0;
    std::memcpy(constants+96,f.shadow,16);std::memcpy(constants+100,p.settings.data(),16);
    Call call{};call.program=shadow?p.programs.shadow:p.programs.geometry;
    call.vertices=mesh.vertices;call.indices=mesh.indices;call.first=d.first_index;call.count=d.index_count;
    call.constants=constants;call.byteCount=p.environment?416:400;
    for(u32 i=0;i<(shadow?1u:6u);++i)call.images[i]=m.images[i]?m.images[i]:(i==1?r.normal:r.white);
    if(!shadow){
        call.images[6]=p.shadow;
        if(p.environment){
            if(p.binding)std::copy_n(r.environments.at(p.binding).images.begin(),3,call.images.begin()+7);
            else{call.images[7]=call.images[8]=r.blackCube;call.images[9]=r.blackLut;}
        }
    }
    r.gpu->draw(call);
}
u32 NCMA_CALL SubmitScene(u64 c,u64 h,const NcmaSceneFrameV4* f,const NcmaSceneDrawV4* geometry,
    const NcmaSceneDrawV4* casters,const NcmaScenePassV4* passes,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!f||!passes||f->base.struct_size!=240||f->base.generation!=h||f->base.frame<=r.lastFrame||
           f->base.mode||f->base.reserved||f->base.draw_count>4096||(f->base.draw_count&&!geometry)||
           f->caster_count>4096||(f->caster_count&&!casters)||f->pass_count<2||f->pass_count>16)return NCMA_INVALID_ARGUMENT;
        if(!r.has(r.pipelines,f->pipeline))return NCMA_INVALID_HANDLE;
        const auto& p=r.pipelines.at(f->pipeline.value);
        const auto& b=f->base;
        Target* target=nullptr;
        if(b.target.value||b.target.generation) {
            if(!r.has(r.targets,b.target))return NCMA_INVALID_HANDLE;
            target=&r.targets.at(b.target.value);
        }
        if(!validFrame(*f,p,target?target->width:r.stats.width,target?target->height:r.stats.height))return NCMA_INVALID_ARGUMENT;
        const bool shadows=p.resolution!=0;
        const u32 firstTone=shadows?2u:1u;
        if(f->pass_count<=firstTone||(!shadows&&f->caster_count)||(p.post&&f->pass_count!=firstTone+1))return NCMA_INVALID_ARGUMENT;
        for(u32 i=0;i<f->pass_count;++i){
            const auto& pass=passes[i];
            const u32 expected=i>=firstTone?8u:i+1==firstTone?7u:6u;
            if(pass.operation!=expected||pass.parameters[1]||pass.parameters[2]||
                !in(pass.parameters[0],expected==8?.01f:0.f,expected==8?16.f:expected==7?1.f:0.f))return NCMA_INVALID_ARGUMENT;
        }
        auto geo=std::span(geometry,b.draw_count),depth=std::span(casters,f->caster_count);
        for(auto& draw:geo)if(!validDraw(r,draw,b.frame))return NCMA_INVALID_ARGUMENT;
        for(auto& draw:depth)if(!validDraw(r,draw,b.frame))return NCMA_INVALID_ARGUMENT;
        const auto start=Clock::now();r.begin(b.frame);
        if(shadows) {
            r.gpu->pass({},p.shadow,nullptr);
            for(auto& item:depth)executeDraw(r,p,*f,item,true,0);
            r.gpu->endPass();
        }
        r.gpu->pass(p.hdr,p.depth,b.clear);
        for(auto& item:geo)executeDraw(r,p,*f,item,false,passes[firstTone-1].parameters[0]);
        r.gpu->endPass();
        auto source=applyEffects(r,p);
        for(u32 i=firstTone;i<f->pass_count;++i){
            const float exposure=passes[i].parameters[0];
            float constants[100]{};constants[88]=exposure;
            float clear[4]{.035f,.039f,.052f,1};
            if(target)for(int k=0;k<3;++k) {
                float x=b.clear[k]*exposure;
                x=std::clamp(x*(2.51f*x+.03f)/(x*(2.43f*x+.59f)+.14f),0.f,1.f);
                clear[k]=x<=.0031308f?12.92f*x:1.055f*std::pow(x,1.f/2.4f)-.055f;
            }
            Call tone{};tone.program=p.programs.tone;tone.images[0]=source;
            tone.viewport={static_cast<u32>(b.viewport[0]),static_cast<u32>(b.viewport[1]),p.width,p.height};
            tone.constants=constants;tone.byteCount=400;
            r.gpu->pass(target?target->color:r.color,{},clear);r.gpu->draw(tone);r.gpu->endPass();
        }
        if(target)target->frame=b.frame;
        r.sceneStats.geometry_draws+=b.draw_count;r.sceneStats.shadow_draws+=f->caster_count;
        r.sceneStats.copied_bytes+=240+(b.draw_count+f->caster_count)*256+f->pass_count*16;
        r.sceneStats.constant_upload_bytes+=(b.draw_count+f->caster_count)*(p.environment?416:400)+(f->pass_count-firstTone)*400;
        r.submitted(b.frame,start);return NCMA_OK;
    },NCMA_GPU_FAULT_EXECUTION);
}
