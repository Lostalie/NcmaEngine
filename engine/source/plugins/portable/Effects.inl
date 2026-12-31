bool postValid(const NcmaPostProgramV1* programs,u32 count) {
    if(!programs||!count||count>8)return false;
    u64 bytes=0;
    for(auto& program:std::span(programs,count)) {
        if(program.inputs<1||program.inputs>2||program.reserved||!pairValid(program.shaders,11,program.inputs))return false;
        bytes+=program.shaders.vertex_bytes+program.shaders.pixel_bytes;
    }
    return bytes<=8*MiB;
}
u32 NCMA_CALL ValidatePost(u64 c,u64 h,const NcmaPostProgramV1* programs,u32 count,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer&){return postValid(programs,count)?NCMA_OK:NCMA_INVALID_ARGUMENT;});
}
void clearPost(Renderer& r,Pipeline& scene) {
    if(!scene.post)return;
    auto& stats=r.postStats;
    --stats.bindings;stats.programs-=scene.post->programs.size();stats.targets-=scene.post->targets.size()-1;
    stats.resident_bytes-=scene.post->bytes;scene.post.reset();
}
u32 NCMA_CALL BindPost(u64 c,u64 h,Key key,const NcmaPostDescriptionV1* d,Error* e) noexcept {
    return run(c,h,e,Access::SceneOnly,[&](Renderer& r)->u32{
        if(!r.has(r.pipelines,key))return NCMA_INVALID_HANDLE;
        auto& scene=r.pipelines.at(key.value);
        auto& stats=r.postStats;
        std::unique_ptr<Effects> candidate;
        if(d) {
            if(d->struct_size!=56||d->version!=1||d->width!=scene.width||d->height!=scene.height||
                !postValid(d->programs,d->program_count))return NCMA_INVALID_ARGUMENT;
            candidate=std::make_unique<Effects>();
            if(!Rendering::Effects::Graph(*d,candidate->bytes)||candidate->bytes+stats.resident_bytes>Rendering::Effects::Budget)
                return NCMA_INVALID_ARGUMENT;
            candidate->passes.assign(d->passes,d->passes+d->pass_count);
            candidate->targets.push_back(scene.hdr);
            for(auto& target:std::span(d->targets,d->target_count))
                candidate->targets.push_back(r.gpu->texture({target.width,target.height,Format::Hdr}));
            for(auto& p:std::span(d->programs,d->program_count))
                candidate->programs.push_back(build(r,Kind::Post,p.shaders,p.inputs==2));
            candidate->final=d->output;
        }
        clearPost(r,scene);
        if(candidate){
            ++stats.bindings;stats.targets+=candidate->targets.size()-1;stats.programs+=candidate->programs.size();
            stats.resident_bytes+=candidate->bytes;scene.post=std::move(candidate);
        }
        ++stats.publications;return NCMA_OK;
    });
}
ImageRef applyEffects(Renderer& r,const Pipeline& scene) {
    if(!scene.post)return scene.hdr;
    auto& effect=*scene.post;
    for(const auto& op:effect.passes) {
        Call call{};call.program=effect.programs[op.program];
        call.constants=op.parameters;call.byteCount=16;
        call.images[0]=effect.targets[op.input0];
        if(op.input1!=UINT32_MAX)call.images[1]=effect.targets[op.input1];
        r.gpu->pass(effect.targets[op.output],{},nullptr);
        r.gpu->draw(call);r.gpu->endPass();
        ++r.postStats.draws;r.postStats.constant_upload_bytes+=16;
    }
    return effect.targets[effect.final];
}
