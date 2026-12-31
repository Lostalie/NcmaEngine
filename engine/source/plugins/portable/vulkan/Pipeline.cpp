#include "Context.h"

namespace Ncma::Portable {
namespace {
struct Shader {
    VkDevice device;
    VkShaderModule module{};
    VkPipelineShaderStageCreateInfo create(Bytes code,VkShaderStageFlagBits stage) {
        // Caller storage may be unaligned. The checked SPIR-V size is a multiple of four.
        std::vector<u32> words(code.size()/4);std::memcpy(words.data(),code.data(),code.size());
        VkShaderModuleCreateInfo info{VK_STRUCTURE_TYPE_SHADER_MODULE_CREATE_INFO};
        info.codeSize=code.size();info.pCode=words.data();
        check(vkCreateShaderModule(device,&info,nullptr,&module),"vkCreateShaderModule");
        VkPipelineShaderStageCreateInfo result{VK_STRUCTURE_TYPE_PIPELINE_SHADER_STAGE_CREATE_INFO};
        result.stage=stage;result.module=module;result.pName="main";return result;
    }
    ~Shader(){vkDestroyShaderModule(device,module,nullptr);}
};
constexpr u32 PoolSize=128;
}
Program::~Program() {
    vkDestroyPipeline(device,handle,nullptr);vkDestroyPipelineLayout(device,layout,nullptr);
    vkDestroyDescriptorSetLayout(device,descriptors,nullptr);
}
void State::createPasses() {
    for(u32 i=0;i<PassCount;++i) {
        if(uiOnly&&i>Overlay)continue;
        const bool color=i!=Depth,depth=i==Depth||i==Scene;
        VkAttachmentDescription targets[2]{};
        u32 count=0;
        if(color) {
            auto& c=targets[count++];
            c.format=i==Scene||i==Post?VK_FORMAT_R16G16B16A16_SFLOAT:VK_FORMAT_R8G8B8A8_UNORM;
            c.samples=VK_SAMPLE_COUNT_1_BIT;c.loadOp=i==Overlay?VK_ATTACHMENT_LOAD_OP_LOAD:VK_ATTACHMENT_LOAD_OP_CLEAR;
            c.storeOp=VK_ATTACHMENT_STORE_OP_STORE;c.stencilLoadOp=VK_ATTACHMENT_LOAD_OP_DONT_CARE;
            c.stencilStoreOp=VK_ATTACHMENT_STORE_OP_DONT_CARE;
            c.initialLayout=c.finalLayout=VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL;
        }
        if(depth) {
            auto& z=targets[count++];
            z.format=VK_FORMAT_D32_SFLOAT;z.samples=VK_SAMPLE_COUNT_1_BIT;
            z.loadOp=VK_ATTACHMENT_LOAD_OP_CLEAR;z.storeOp=VK_ATTACHMENT_STORE_OP_STORE;
            z.stencilLoadOp=VK_ATTACHMENT_LOAD_OP_DONT_CARE;z.stencilStoreOp=VK_ATTACHMENT_STORE_OP_DONT_CARE;
            z.initialLayout=z.finalLayout=VK_IMAGE_LAYOUT_DEPTH_STENCIL_ATTACHMENT_OPTIMAL;
        }
        VkAttachmentReference c{0,VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL},z{count-1,VK_IMAGE_LAYOUT_DEPTH_STENCIL_ATTACHMENT_OPTIMAL};
        VkSubpassDescription sub{};sub.pipelineBindPoint=VK_PIPELINE_BIND_POINT_GRAPHICS;
        if(color){sub.colorAttachmentCount=1;sub.pColorAttachments=&c;}
        if(depth)sub.pDepthStencilAttachment=&z;
        VkRenderPassCreateInfo info{VK_STRUCTURE_TYPE_RENDER_PASS_CREATE_INFO};
        info.attachmentCount=count;info.pAttachments=targets;info.subpassCount=1;info.pSubpasses=&sub;
        check(vkCreateRenderPass(device,&info,nullptr,&passes[i]),"vkCreateRenderPass");
    }
    for(u32 i=0;i<samplers.size();++i) {
        if(uiOnly && i!=static_cast<u32>(Sampler::Linear))continue;
        const bool linear=i>=static_cast<u32>(Sampler::Linear);
        VkSamplerCreateInfo info{VK_STRUCTURE_TYPE_SAMPLER_CREATE_INFO};
        info.magFilter=info.minFilter=linear?VK_FILTER_LINEAR:VK_FILTER_NEAREST;
        info.mipmapMode=linear?VK_SAMPLER_MIPMAP_MODE_LINEAR:VK_SAMPLER_MIPMAP_MODE_NEAREST;
        info.addressModeU=info.addressModeV=info.addressModeW=i==static_cast<u32>(Sampler::Shadow)?
            VK_SAMPLER_ADDRESS_MODE_CLAMP_TO_BORDER:linear?VK_SAMPLER_ADDRESS_MODE_CLAMP_TO_EDGE:VK_SAMPLER_ADDRESS_MODE_REPEAT;
        info.borderColor=VK_BORDER_COLOR_FLOAT_OPAQUE_WHITE;info.maxLod=VK_LOD_CLAMP_NONE;
        check(vkCreateSampler(device,&info,nullptr,&samplers[i]),"vkCreateSampler");
    }
}

ProgramRef Device::program(Kind kind,Bytes first,Bytes second,bool shadows,bool environment) {
    auto& s=*state;
    auto program=std::make_shared<Program>();auto& p=*program;p.device=s.device;p.kind=kind;
    const bool compute=kind==Kind::Skin,ui=kind==Kind::Ui,geo=kind==Kind::Geometry,shadow=kind==Kind::Shadow;
    VkDescriptorSetLayoutBinding bindings[14]{};
    u32 count=0;
    bindings[count++]={0,VK_DESCRIPTOR_TYPE_UNIFORM_BUFFER,1,
        static_cast<VkShaderStageFlags>(compute?VK_SHADER_STAGE_COMPUTE_BIT:VK_SHADER_STAGE_VERTEX_BIT|VK_SHADER_STAGE_FRAGMENT_BIT),nullptr};
    if(compute)for(u32 i=1;i<=3;++i)bindings[count++]={i,VK_DESCRIPTOR_TYPE_STORAGE_BUFFER,1,VK_SHADER_STAGE_COMPUTE_BIT,nullptr};
    else {
        p.imageMask=geo?63u:1u;
        if(geo&&shadows)p.imageMask|=1u<<6;
        if(geo&&environment)p.imageMask|=7u<<7;
        if(kind==Kind::Post && shadows)p.imageMask|=2;
        for(u32 i=0;i<10;++i)if(p.imageMask&(1u<<i))
            bindings[count++]={1+i,VK_DESCRIPTOR_TYPE_SAMPLED_IMAGE,1,VK_SHADER_STAGE_FRAGMENT_BIT,nullptr};
        auto sampler=[&](u32 slot,Sampler selected){
            bindings[count++]={11+slot,VK_DESCRIPTOR_TYPE_SAMPLER,1,VK_SHADER_STAGE_FRAGMENT_BIT,&s.samplers[static_cast<u32>(selected)]};
        };
        sampler(0,ui||kind==Kind::Post?Sampler::Linear:Sampler::Point);
        if(geo&&shadows)sampler(6,Sampler::Shadow);
        if(geo&&environment)sampler(7,Sampler::Environment);
    }
    VkDescriptorSetLayoutCreateInfo set{VK_STRUCTURE_TYPE_DESCRIPTOR_SET_LAYOUT_CREATE_INFO};
    set.bindingCount=count;set.pBindings=bindings;
    check(vkCreateDescriptorSetLayout(s.device,&set,nullptr,&p.descriptors),"Vulkan program descriptors");
    VkPipelineLayoutCreateInfo layout{VK_STRUCTURE_TYPE_PIPELINE_LAYOUT_CREATE_INFO};
    layout.setLayoutCount=1;layout.pSetLayouts=&p.descriptors;
    check(vkCreatePipelineLayout(s.device,&layout,nullptr,&p.layout),"vkCreatePipelineLayout");
    Shader vertex{s.device},fragment{s.device};
    if(compute) {
        VkComputePipelineCreateInfo info{VK_STRUCTURE_TYPE_COMPUTE_PIPELINE_CREATE_INFO};
        info.layout=p.layout;info.stage=vertex.create(first,VK_SHADER_STAGE_COMPUTE_BIT);
        check(vkCreateComputePipelines(s.device,VK_NULL_HANDLE,1,&info,nullptr,&p.handle),"Vulkan skin program");
        return program;
    }
    VkPipelineShaderStageCreateInfo stages[]{vertex.create(first,VK_SHADER_STAGE_VERTEX_BIT),fragment.create(second,VK_SHADER_STAGE_FRAGMENT_BIT)};
    VkPipelineVertexInputStateCreateInfo input{VK_STRUCTURE_TYPE_PIPELINE_VERTEX_INPUT_STATE_CREATE_INFO};
    VkVertexInputBindingDescription binding{0,ui?52u:48u,VK_VERTEX_INPUT_RATE_VERTEX};
    constexpr auto v2=VK_FORMAT_R32G32_SFLOAT,v3=VK_FORMAT_R32G32B32_SFLOAT,v4=VK_FORMAT_R32G32B32A32_SFLOAT;
    const VkVertexInputAttributeDescription display[]{{0,0,v2,0},{1,0,v2,8},{2,0,v4,16},{3,0,v2,32},{4,0,v2,40},{5,0,VK_FORMAT_R32_SFLOAT,48}};
    const VkVertexInputAttributeDescription mesh[]{{0,0,v3,0},{2,0,v2,24},{1,0,v3,12},{3,0,v4,32}};
    if(ui||geo||shadow) {
        input.vertexBindingDescriptionCount=1;input.pVertexBindingDescriptions=&binding;
        input.vertexAttributeDescriptionCount=ui?6u:shadow?2u:4u;
        input.pVertexAttributeDescriptions=ui?display:mesh;
    }
    VkPipelineInputAssemblyStateCreateInfo assembly{VK_STRUCTURE_TYPE_PIPELINE_INPUT_ASSEMBLY_STATE_CREATE_INFO};
    assembly.topology=VK_PRIMITIVE_TOPOLOGY_TRIANGLE_LIST;
    VkPipelineViewportStateCreateInfo viewport{VK_STRUCTURE_TYPE_PIPELINE_VIEWPORT_STATE_CREATE_INFO};
    viewport.viewportCount=viewport.scissorCount=1;
    VkPipelineRasterizationStateCreateInfo raster{VK_STRUCTURE_TYPE_PIPELINE_RASTERIZATION_STATE_CREATE_INFO};
    raster.polygonMode=VK_POLYGON_MODE_FILL;raster.lineWidth=1;raster.frontFace=VK_FRONT_FACE_CLOCKWISE;raster.cullMode=VK_CULL_MODE_NONE;
    VkPipelineMultisampleStateCreateInfo multi{VK_STRUCTURE_TYPE_PIPELINE_MULTISAMPLE_STATE_CREATE_INFO};
    multi.rasterizationSamples=VK_SAMPLE_COUNT_1_BIT;
    VkPipelineDepthStencilStateCreateInfo z{VK_STRUCTURE_TYPE_PIPELINE_DEPTH_STENCIL_STATE_CREATE_INFO};
    z.depthTestEnable=z.depthWriteEnable=geo||shadow;z.depthCompareOp=VK_COMPARE_OP_LESS_OR_EQUAL;
    VkPipelineColorBlendAttachmentState color{};color.colorWriteMask=15;color.blendEnable=ui;
    color.srcColorBlendFactor=VK_BLEND_FACTOR_SRC_ALPHA;color.dstColorBlendFactor=VK_BLEND_FACTOR_ONE_MINUS_SRC_ALPHA;
    color.srcAlphaBlendFactor=VK_BLEND_FACTOR_ONE;color.dstAlphaBlendFactor=VK_BLEND_FACTOR_ONE_MINUS_SRC_ALPHA;
    VkPipelineColorBlendStateCreateInfo blend{VK_STRUCTURE_TYPE_PIPELINE_COLOR_BLEND_STATE_CREATE_INFO};
    if(!shadow){blend.attachmentCount=1;blend.pAttachments=&color;}
    VkDynamicState dynamic[]{VK_DYNAMIC_STATE_VIEWPORT,VK_DYNAMIC_STATE_SCISSOR};
    VkPipelineDynamicStateCreateInfo flags{VK_STRUCTURE_TYPE_PIPELINE_DYNAMIC_STATE_CREATE_INFO};
    flags.dynamicStateCount=2;flags.pDynamicStates=dynamic;
    VkGraphicsPipelineCreateInfo info{VK_STRUCTURE_TYPE_GRAPHICS_PIPELINE_CREATE_INFO};
    info.stageCount=2;info.pStages=stages;info.pVertexInputState=&input;info.pInputAssemblyState=&assembly;
    info.pViewportState=&viewport;info.pRasterizationState=&raster;info.pMultisampleState=&multi;
    info.pDepthStencilState=&z;info.pColorBlendState=&blend;info.pDynamicState=&flags;info.layout=p.layout;
    info.renderPass=s.passes[shadow?Depth:geo?Scene:kind==Kind::Post?Post:Display];
    check(vkCreateGraphicsPipelines(s.device,VK_NULL_HANDLE,1,&info,nullptr,&p.handle),"vkCreateGraphicsPipelines");
    return program;
}
VkDescriptorSet State::bind(const Program& p,const void* constants,u32 size) {
    auto& f=frame();
    u32 pool=f.sets/PoolSize;
    if(pool>=f.pools.size()){
        require(pool<100,"Vulkan per-frame descriptor budget.");
        VkDescriptorPoolSize sizes[]{
            {VK_DESCRIPTOR_TYPE_UNIFORM_BUFFER,PoolSize},{VK_DESCRIPTOR_TYPE_SAMPLED_IMAGE,PoolSize*(uiOnly?1u:10u)},
            {VK_DESCRIPTOR_TYPE_SAMPLER,PoolSize*3},{VK_DESCRIPTOR_TYPE_STORAGE_BUFFER,PoolSize*3}};
        VkDescriptorPoolCreateInfo info{VK_STRUCTURE_TYPE_DESCRIPTOR_POOL_CREATE_INFO};
        info.maxSets=PoolSize;info.poolSizeCount=uiOnly?3u:4u;info.pPoolSizes=sizes;
        VkDescriptorPool block{};
        check(vkCreateDescriptorPool(device,&info,nullptr,&block),"vkCreateDescriptorPool");f.pools.push_back(block);
    }
    VkDescriptorSetAllocateInfo allocation{VK_STRUCTURE_TYPE_DESCRIPTOR_SET_ALLOCATE_INFO};
    allocation.descriptorPool=f.pools[pool];allocation.descriptorSetCount=1;allocation.pSetLayouts=&p.descriptors;
    VkDescriptorSet set{};
    check(vkAllocateDescriptorSets(device,&allocation,&set),"vkAllocateDescriptorSets");++f.sets;
    if(!f.constants)f.constants=makeBuffer(VK_BUFFER_USAGE_UNIFORM_BUFFER_BIT,(uiOnly?1u:8u)*1024*1024,true);
    const auto align=static_cast<u32>(props.limits.minUniformBufferOffsetAlignment);
    const u32 offset=(f.offset+align-1)&~(align-1);
    require(offset+size<=f.constants->size,"Vulkan frame constant budget.");
    std::memcpy(f.constants->mapped+offset,constants,size);f.offset=offset+size;
    VkDescriptorBufferInfo buffer{f.constants->handle,offset,size};
    VkWriteDescriptorSet write{VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET};
    write.dstSet=set;write.descriptorCount=1;write.descriptorType=VK_DESCRIPTOR_TYPE_UNIFORM_BUFFER;write.pBufferInfo=&buffer;
    vkUpdateDescriptorSets(device,1,&write,0,nullptr);
    return set;
}
void Device::pass(const ImageRef& color,const ImageRef& depth,const float* clear,bool load) {
    auto& s=*state;auto command=s.cmd();auto& f=s.frame();
    s.passId=!color?Depth:depth?Scene:color->desc.format==Format::Hdr?Post:load?Overlay:Display;
    auto desc=color?color->desc:depth->desc;
    s.area={0,0,desc.width,desc.height};
    VkImageView attachments[2]{};VkClearValue values[2]{};u32 n=0;
    if(color) {
        s.activeColor=color;f.retained.push_back(color);
        s.transition(*color,VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL);
        if(clear)std::memcpy(values[n].color.float32,clear,16);
        attachments[n++]=color->view;
    }
    if(depth) {
        s.activeDepth=depth;f.retained.push_back(depth);
        s.transition(*depth,VK_IMAGE_LAYOUT_DEPTH_STENCIL_ATTACHMENT_OPTIMAL);
        values[n].depthStencil={1.f,0};attachments[n++]=depth->view;
    }
    VkFramebufferCreateInfo info{VK_STRUCTURE_TYPE_FRAMEBUFFER_CREATE_INFO};
    info.renderPass=s.passes[s.passId];info.attachmentCount=n;info.pAttachments=attachments;
    info.width=desc.width;info.height=desc.height;info.layers=1;
    VkFramebuffer fb{};check(vkCreateFramebuffer(s.device,&info,nullptr,&fb),"vkCreateFramebuffer");f.framebuffers.push_back(fb);
    VkRenderPassBeginInfo begin{VK_STRUCTURE_TYPE_RENDER_PASS_BEGIN_INFO};
    begin.renderPass=info.renderPass;begin.framebuffer=fb;begin.renderArea.extent={desc.width,desc.height};
    begin.clearValueCount=n;begin.pClearValues=values;
    vkCmdBeginRenderPass(command,&begin,VK_SUBPASS_CONTENTS_INLINE);
}
void Device::draw(const Call& call) {
    auto& s=*state;auto& f=s.frame();auto command=f.commands;const auto& p=*call.program;
    f.retained.push_back(call.program);
    auto set=s.bind(p,call.constants,call.byteCount);
    VkDescriptorImageInfo images[10]{};VkWriteDescriptorSet writes[10]{};u32 n=0;
    for(u32 i=0;i<10;++i)if(p.imageMask&(1u<<i)) {
        auto& image=call.images[i];
        require(image&&image->layout==VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL,"Vulkan texture missing or not readable.");
        f.retained.push_back(image);
        images[n].imageView=image->view;images[n].imageLayout=image->layout;
        auto& w=writes[n];w.sType=VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET;w.descriptorType=VK_DESCRIPTOR_TYPE_SAMPLED_IMAGE;
        w.dstSet=set;w.dstBinding=i+1;w.descriptorCount=1;w.pImageInfo=&images[n];++n;
    }
    vkUpdateDescriptorSets(s.device,n,writes,0,nullptr);
    vkCmdBindPipeline(command,VK_PIPELINE_BIND_POINT_GRAPHICS,p.handle);
    vkCmdBindDescriptorSets(command,VK_PIPELINE_BIND_POINT_GRAPHICS,p.layout,0,1,&set,0,nullptr);
    const auto vp=call.viewport.width?call.viewport:s.area;
    const auto clip=call.clip.width?call.clip:s.area;
    VkViewport viewport{static_cast<float>(vp.x),static_cast<float>(vp.y),static_cast<float>(vp.width),static_cast<float>(vp.height),0,1};
    VkRect2D scissor{{static_cast<int32_t>(clip.x),static_cast<int32_t>(clip.y)},{clip.width,clip.height}};
    vkCmdSetViewport(command,0,1,&viewport);vkCmdSetScissor(command,0,1,&scissor);
    if(call.vertices){VkDeviceSize offset=0;f.retained.push_back(call.vertices);vkCmdBindVertexBuffers(command,0,1,&call.vertices->handle,&offset);}
    if(call.indices) {
        f.retained.push_back(call.indices);vkCmdBindIndexBuffer(command,call.indices->handle,0,VK_INDEX_TYPE_UINT32);
        vkCmdDrawIndexed(command,call.count,1,call.first,0,0);
    }else vkCmdDraw(command,call.count,1,call.first,0);
}
void Device::endPass() {
    auto& s=*state;vkCmdEndRenderPass(s.frame().commands);
    if(s.activeColor && s.activeColor->desc.format==Format::Hdr)s.transition(*s.activeColor,VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL);
    if(s.passId==Depth)s.transition(*s.activeDepth,VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL);
    s.activeColor.reset();s.activeDepth.reset();
}
}
