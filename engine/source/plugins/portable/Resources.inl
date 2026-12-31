u32 NCMA_CALL CreateTexture(u64 c,u64 h,const NcmaTextureDescriptionV3* d,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!output||d->struct_size!=sizeof(*d)||!dimensions(d->width,d->height)||d->format<1||d->format>2||
            d->reserved[0]||d->reserved[1]||!d->mips||!d->pixels||!d->mip_count||d->mip_count>13||
            d->data_bytes>64*MiB||r.resources.resident_bytes+d->data_bytes>256*MiB||r.textures.size()>=256)return NCMA_INVALID_ARGUMENT;
        u32 w=d->width,t=d->height,offset=0;
        for(u32 i=0;i<d->mip_count;++i) {
            const auto& mip=d->mips[i];
            if(mip.width!=w||mip.height!=t||mip.offset!=offset||mip.row_pitch!=w*4||
               (i+1==d->mip_count)!=(w==1&&t==1))return NCMA_INVALID_ARGUMENT;
            offset+=w*t*4;w=std::max(1u,w/2);t=std::max(1u,t/2);
        }
        if(offset!=d->data_bytes)return NCMA_INVALID_ARGUMENT;
        const auto id=token();
        auto texture=r.gpu->texture({d->width,d->height,d->format==1?Format::Rgba:Format::Srgb,d->mip_count},d->pixels);
        r.textures.emplace(id,Texture{texture,d->data_bytes,d->format});
        ++r.resources.creates;++r.resources.textures;r.resources.resident_bytes+=offset;r.resources.uploaded_bytes+=offset;
        *output={id,h};return NCMA_OK;
    });
}
u32 NCMA_CALL CreateMaterial(u64 c,u64 h,const NcmaMaterialDescriptionV3* d,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!output||d->struct_size!=160||d->flags>7||((d->flags&4)&&!(d->flags&2))||
            d->channels[1]||(d->channels[0]&0xfffcfcfc)||r.materials.size()>=256||!range(d->base_color,0,1)||
            !range(d->emissive,0,16)||!in(d->surface[0],0,1)||!in(d->surface[1],.045f,1)||
            !in(d->surface[2],0,4)||!in(d->surface[3],0,1))return NCMA_INVALID_ARGUMENT;
        Material material{};material.data=*d;
        for(u32 i=0;i<6;++i){
            auto key=d->textures[i];
            if(!key.value&&!key.generation)continue;
            if(!r.has(r.textures,key))return NCMA_INVALID_HANDLE;
            const auto& texture=r.textures.at(key.value);
            if(texture.format!=(i==0||i==5?2u:1u))return NCMA_INVALID_ARGUMENT;
            material.images[i]=texture.image;
        }
        const auto id=token();r.materials.emplace(id,std::move(material));
        for(auto key:d->textures)if(key.value)++r.textures.at(key.value).pins;
        ++r.resources.materials;++r.resources.creates;*output={id,h};return NCMA_OK;
    });
}
u32 NCMA_CALL CreateTarget(u64 c,u64 h,const NcmaTargetDescriptionV3* d,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!output||d->struct_size!=16||d->reserved||!dimensions(d->width,d->height)||
            r.targets.size()>=16||r.resources.resident_bytes+d->width*d->height*4>256*MiB)return NCMA_INVALID_ARGUMENT;
        const auto id=token();
        r.targets.emplace(id,Target{r.gpu->texture({d->width,d->height}),d->width,d->height});
        ++r.resources.targets;++r.resources.creates;r.resources.resident_bytes+=d->width*d->height*4;
        *output={id,h};return NCMA_OK;
    });
}
u32 NCMA_CALL ReleaseResource(u64 c,u64 h,Key key,Error* e) noexcept {
    return run(c,h,e,Access::Retire,[&](Renderer& r)->u32{
        if(r.has(r.materials,key)) {
            for(auto t:r.materials.at(key.value).data.textures)if(t.value)--r.textures.at(t.value).pins;
            r.materials.erase(key.value);--r.resources.materials;
        }else if(r.has(r.textures,key)) {
            auto& value=r.textures.at(key.value);
            if(value.pins)return NCMA_BUSY;
            r.resources.resident_bytes-=value.bytes;r.textures.erase(key.value);--r.resources.textures;
        }else if(r.has(r.targets,key)) {
            auto& value=r.targets.at(key.value);
            r.resources.resident_bytes-=value.width*value.height*4;r.targets.erase(key.value);--r.resources.targets;
        }else return NCMA_INVALID_HANDLE;
        return NCMA_OK;
    });
}
u32 NCMA_CALL CaptureTarget(u64 c,u64 h,Key key,uint8_t* output,u32 bytes,Error* e) noexcept {
    return run(c,h,e,Access::Submit,[&](Renderer& r)->u32{
        if(!r.has(r.targets,key))return NCMA_INVALID_HANDLE;
        const auto& target=r.targets.at(key.value);
        if(!target.frame||!output||bytes!=target.width*target.height*4)return NCMA_INVALID_ARGUMENT;
        r.gpu->read(target.color,output,bytes);return NCMA_OK;
    },NCMA_GPU_FAULT_READBACK);
}

u32 NCMA_CALL PublishEnvironment(u64 c,u64 h,Key previous,const NcmaEnvironmentGpuDescriptionV1* d,Key* output,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!d||!output||!d->values||!Rendering::EnvironmentLayout::Describe(*d))return NCMA_INVALID_ARGUMENT;
        if(!(r.identity.features&NCMA_FEATURE_CUBE))return NCMA_UNSUPPORTED_FEATURE;
        if(previous.value||previous.generation) {
            if(!r.has(r.environments,previous))return NCMA_INVALID_HANDLE;
            if(r.environments.at(previous.value).pins)return NCMA_BUSY;
        }
        if((!previous.value&&r.environments.size()>=8)||r.envStats.resident_bytes+d->float_count*4>r.envStats.budget_bytes)
            return NCMA_BUSY;
        std::vector<float> values(d->values,d->values+d->float_count);
        if(!Rendering::EnvironmentLayout::ValidValues(*d,values))return NCMA_INVALID_ARGUMENT;
        Environment fresh{};
        fresh.layouts[0]={d->irradiance_size,d->irradiance_size,Format::Float4,1,6};
        fresh.layouts[1]={d->cube_size,d->cube_size,Format::Float4,d->levels,6};
        fresh.layouts[2]={d->lut_size,d->lut_size,Format::Float2};
        for(size_t i=0;i<3;++i) {
            fresh.images[i]=r.gpu->texture(fresh.layouts[i],values.data()+fresh.bytes/4);
            fresh.bytes+=fresh.layouts[i].bytes();
        }
        auto id=token();r.environments.emplace(id,std::move(fresh));
        if(previous.value) {
            r.envStats.resident_bytes-=r.environments.at(previous.value).bytes;
            r.environments.erase(previous.value);++r.envStats.retirements;
        }
        r.envStats.live=r.environments.size();r.envStats.resident_bytes+=d->float_count*4;
        r.envStats.uploaded_bytes+=d->float_count*4;++r.envStats.publications;*output={id,h};return NCMA_OK;
    });
}
u32 NCMA_CALL ReleaseEnvironment(u64 c,u64 h,Key key,Error* e) noexcept {
    return run(c,h,e,Access::Retire,[&](Renderer& r)->u32{
        if(!r.has(r.environments,key))return NCMA_INVALID_HANDLE;
        const auto& environment=r.environments.at(key.value);
        if(environment.pins)return NCMA_BUSY;
        r.envStats.resident_bytes-=environment.bytes;--r.envStats.live;++r.envStats.retirements;
        r.environments.erase(key.value);return NCMA_OK;
    });
}
u32 NCMA_CALL ReadEnvironment(u64 c,u64 h,Key key,float* output,u32 count,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!r.has(r.environments,key))return NCMA_INVALID_HANDLE;
        const auto& environment=r.environments.at(key.value);
        if(!output||count!=environment.bytes/4)return NCMA_INVALID_ARGUMENT;
        std::vector<float> buffer(count);
        u32 offset=0;
        for(size_t i=0;i<3;++i) {
            u32 bytes=environment.layouts[i].bytes();
            r.gpu->read(environment.images[i],buffer.data()+offset,bytes);offset+=bytes/4;
        }
        std::memcpy(output,buffer.data(),environment.bytes);++r.envStats.captures;
        return NCMA_OK;
    },NCMA_GPU_FAULT_READBACK);
}
u32 NCMA_CALL BindEnvironment(u64 c,u64 h,Key key,const NcmaEnvironmentBindingV1* d,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!r.has(r.pipelines,key))return NCMA_INVALID_HANDLE;
        auto& scene=r.pipelines.at(key.value);
        if(!scene.environment||!d||d->struct_size!=40||d->version!=1||d->reserved||d->reserved2||
            !in(d->strength,0,16)||!in(d->rotation,-std::numbers::pi_v<float>,std::numbers::pi_v<float>))return NCMA_INVALID_ARGUMENT;
        if(d->environment.value) {
            if(!r.has(r.environments,d->environment))return NCMA_INVALID_HANDLE;
            auto& value=r.environments.at(d->environment.value);
            scene.settings={d->strength,std::cos(d->rotation),std::sin(d->rotation),static_cast<float>(value.layouts[1].mips-1)};
            ++value.pins;
        }else {
            if(d->strength||d->rotation||d->environment.generation)return NCMA_INVALID_ARGUMENT;
            scene.settings={0,1,0,0};
        }
        if(scene.binding)--r.environments.at(scene.binding).pins;
        scene.binding=d->environment.value;return NCMA_OK;
    });
}
