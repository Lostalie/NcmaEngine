template<class T> bool emptyGroup(const T& value) {
    const T empty{};
    return !std::memcmp(&value,&empty,sizeof(T));
}
bool pairValid(const NcmaShaderPairV1& pair,u32 role,u32 variant=0) {
    return pair.struct_size==32 && pair.version==1 && pair.vertex && pair.pixel &&
        approved({pair.vertex,pair.vertex_bytes},role) && approved({pair.pixel,pair.pixel_bytes},role+1,variant);
}
bool validCompute(const NcmaComputeShaderV1& program) {
    return program.struct_size==24&&program.version==1&&!program.reserved&&program.bytecode&&
        approved({program.bytecode,program.bytes},8);
}
bool validScene(const NcmaSceneShadersV1& code,bool shadows,bool environment) {
    return code.struct_size==104 && code.version==(environment?2u:1u) &&
        pairValid(code.geometry,environment?9u:2u,shadows?1u:0u) && pairValid(code.tone,4) &&
        (shadows?pairValid(code.shadow,6):emptyGroup(code.shadow));
}
template<bool EnvironmentProfile>
u32 NCMA_CALL Admit(u64 c,u64 h,const NcmaRuntimeShadersV1* group,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(!group||group->struct_size!=176||group->version!=(EnvironmentProfile?2u:1u)||group->flags>3)return NCMA_INVALID_ARGUMENT;
        if constexpr(!EnvironmentProfile)if(group->profile==0) {
            if(group->flags||!emptyGroup(group->scene)||!emptyGroup(group->skin)||!pairValid(group->ui,0))return NCMA_INVALID_ARGUMENT;
            return NCMA_OK;
        }
        if(r.pureUi||group->profile!=(EnvironmentProfile?3u:1u)||!emptyGroup(group->ui)||
            !validScene(group->scene,(group->flags&1)!=0,EnvironmentProfile)||
            ((group->flags&2)?!validCompute(group->skin):!emptyGroup(group->skin)))
            return NcmaPlugin::Error(error,NCMA_INVALID_ARGUMENT,"Target shader digest, role or feature layout mismatch.");
        if((group->flags&2)&&!(r.identity.features&NCMA_FEATURE_COMPUTE))return NCMA_UNSUPPORTED_FEATURE;
        return NCMA_OK;
    });
}
ProgramRef prepareProgram(Renderer& r,Kind kind,Bytes first,Bytes second={},bool shadows=false,bool environment=false) {
    for(const auto& item:r.prepared)
        if(item.kind==kind&&item.shadows==shadows&&item.environment==environment&&
            std::ranges::equal(item.first,first)&&std::ranges::equal(item.second,second))
            return item.value;
    auto value=r.gpu->program(kind,first,second,shadows,environment);
    const auto bytes=first.size()+second.size();
    if(r.prepared.size()<32&&r.preparedBytes+bytes<=2*MiB) {
        PreparedProgram item{kind,shadows,environment,{},{},value};
        item.first.assign(first.begin(),first.end());
        if(!second.empty())item.second.assign(second.begin(),second.end());
        r.prepared.push_back(std::move(item));
        r.preparedBytes+=bytes;
    }
    return value;
}
ProgramRef build(Renderer& r,Kind kind,const NcmaShaderPairV1& pair,bool shadows=false,bool environment=false) {
    return prepareProgram(r,kind,{pair.vertex,pair.vertex_bytes},{pair.pixel,pair.pixel_bytes},shadows,environment);
}
Programs prepare(Renderer& r,const NcmaSceneShadersV1& code,bool shadows,bool environment) {
    Programs result{};
    result.geometry=build(r,Kind::Geometry,code.geometry,shadows,environment);
    result.tone=build(r,Kind::Tone,code.tone);
    if(shadows)result.shadow=build(r,Kind::Shadow,code.shadow);
    return result;
}
template<bool CreateNew>
u32 NCMA_CALL InstallUi(u64 c,u64 h,const NcmaShaderPairV1* pair,Error* error) noexcept {
    return run(c,h,error,Access::Idle,[&](Renderer& r)->u32{
        if(!pair || !pairValid(*pair,0))return NCMA_INVALID_ARGUMENT;
        if(CreateNew==static_cast<bool>(r.ui))return NCMA_BUSY;
        r.ui=build(r,Kind::Ui,*pair);return NCMA_OK;
    });
}
u32 NCMA_CALL ValidateIdle(u64 c,u64 h,Error* e) noexcept {
    return run(c,h,e,Access::Idle,[](Renderer&){return NCMA_OK;});
}
// ABI prefixes expose legacy authoring and editor-only operations. These Player modules
// deliberately have neither a source compiler nor an editor preview implementation.
template<class... Args>
u32 NCMA_CALL Unavailable(u64 c,u64 h,Args... args) noexcept {
    auto* error=std::get<sizeof...(Args)-1>(std::tie(args...));
    return run(c,h,error,Access::Query,[&](Renderer&){
        return NcmaPlugin::Error(error,NCMA_UNSUPPORTED_FEATURE,"Only offline Player programs are available for this backend.");
    });
}
