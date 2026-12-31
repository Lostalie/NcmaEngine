#include "Context.h"

namespace Ncma::Portable {
namespace {
VkFormat native(Format value) {
    switch(value){
    case Format::Rgba:return VK_FORMAT_R8G8B8A8_UNORM;
    case Format::Srgb:return VK_FORMAT_R8G8B8A8_SRGB;
    case Format::Hdr:return VK_FORMAT_R16G16B16A16_SFLOAT;
    case Format::Depth:return VK_FORMAT_D32_SFLOAT;
    case Format::Float4:return VK_FORMAT_R32G32B32A32_SFLOAT;
    case Format::Float2:return VK_FORMAT_R32G32_SFLOAT;
    }
    throw Failure(NCMA_INVALID_ARGUMENT,"Invalid image format.");
}
struct Access {VkPipelineStageFlags stage;VkAccessFlags mask;};
Access access(VkImageLayout value) {
    switch(value) {
    case VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL:return {VK_PIPELINE_STAGE_COLOR_ATTACHMENT_OUTPUT_BIT,VK_ACCESS_COLOR_ATTACHMENT_WRITE_BIT|VK_ACCESS_COLOR_ATTACHMENT_READ_BIT};
    case VK_IMAGE_LAYOUT_DEPTH_STENCIL_ATTACHMENT_OPTIMAL:return {VK_PIPELINE_STAGE_EARLY_FRAGMENT_TESTS_BIT|VK_PIPELINE_STAGE_LATE_FRAGMENT_TESTS_BIT,VK_ACCESS_DEPTH_STENCIL_ATTACHMENT_WRITE_BIT|VK_ACCESS_DEPTH_STENCIL_ATTACHMENT_READ_BIT};
    case VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL:return {VK_PIPELINE_STAGE_FRAGMENT_SHADER_BIT,VK_ACCESS_SHADER_READ_BIT};
    case VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL:return {VK_PIPELINE_STAGE_TRANSFER_BIT,VK_ACCESS_TRANSFER_READ_BIT};
    case VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL:return {VK_PIPELINE_STAGE_TRANSFER_BIT,VK_ACCESS_TRANSFER_WRITE_BIT};
    default:return {VK_PIPELINE_STAGE_TOP_OF_PIPE_BIT,0};
    }
}
}
MemoryBlock DeviceMemory::acquire(VkDevice device,const VkMemoryAllocateInfo& request,bool image) {
    if(!request.pNext)for(size_t i=0;i<count;++i) {
        const auto block=idle[i];
        if(block.image!=image||block.bytes!=request.allocationSize||block.type!=request.memoryTypeIndex)continue;
        idle[i]=idle[--count];
        spare-=block.bytes;++hits;
        return block;
    }
    if(allocations-releases>=limit)trim(device);
    if(allocations-releases>=limit)throw Failure(NCMA_INTERNAL_ERROR,"Vulkan memory allocation count limit.");
    MemoryBlock block{VK_NULL_HANDLE,request.allocationSize,request.memoryTypeIndex,image,request.pNext!=nullptr};
    auto result=vkAllocateMemory(device,&request,nullptr,&block.handle);
    if(count && (result==VK_ERROR_OUT_OF_DEVICE_MEMORY||result==VK_ERROR_OUT_OF_HOST_MEMORY||result==VK_ERROR_TOO_MANY_OBJECTS)) {
        trim(device);
        result=vkAllocateMemory(device,&request,nullptr,&block.handle);
    }
    check(result,image?"Vulkan image memory":"Vulkan buffer memory");
    ++allocations;
    reserved+=block.bytes;
    peak=std::max(peak,reserved);
    return block;
}
void DeviceMemory::retire(VkDevice device,MemoryBlock block) noexcept {
    if(!block.handle)return;
    if(!block.dedicated && count<idle.size() && block.bytes<=48*MiB-spare) {
        idle[count++]=block;
        spare+=block.bytes;
        return;
    }
    vkFreeMemory(device,block.handle,nullptr);
    ++releases;reserved-=block.bytes;
}
void DeviceMemory::trim(VkDevice device) noexcept {
    while(count) {
        const auto& block=idle[--count];
        vkFreeMemory(device,block.handle,nullptr);
        ++releases;reserved-=block.bytes;
    }
    spare=0;
}
std::string Device::allocationReport() const {
    const auto& m=state->memory;
    return "vkReserved="+std::to_string(m.reserved)+" vkSpare="+std::to_string(m.spare)+
        " vkPeak="+std::to_string(m.peak)+" vkAllocated="+std::to_string(m.allocations)+
        " vkFreed="+std::to_string(m.releases)+" vkReused="+std::to_string(m.hits)+"\n";
}
Buffer::~Buffer(){
    if(mapped)vkUnmapMemory(device,memory.handle);
    vkDestroyBuffer(device,handle,nullptr);owner->retire(device,memory);
}
Image::~Image(){
    vkDestroyImageView(device,view,nullptr);vkDestroyImage(device,handle,nullptr);owner->retire(device,memory);
}
u32 State::memoryIndex(u32 bits,VkMemoryPropertyFlags flags) const {
    VkPhysicalDeviceMemoryProperties properties{};
    vkGetPhysicalDeviceMemoryProperties(physical,&properties);
    for(u32 i=0;i<properties.memoryTypeCount;++i)
        if((bits&(1u<<i)) && (properties.memoryTypes[i].propertyFlags&flags)==flags)return i;
    throw Failure(NCMA_UNSUPPORTED_FEATURE,"No compatible Vulkan memory type.");
}
BufferRef State::makeBuffer(VkBufferUsageFlags usage,u32 bytes,bool host) {
    auto value=std::make_shared<Buffer>();value->device=device;value->owner=&memory;value->size=bytes;
    VkBufferCreateInfo create{VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO};
    create.size=bytes;create.usage=usage;create.sharingMode=VK_SHARING_MODE_EXCLUSIVE;
    check(vkCreateBuffer(device,&create,nullptr,&value->handle),"vkCreateBuffer");
    VkMemoryDedicatedRequirements dedicated{VK_STRUCTURE_TYPE_MEMORY_DEDICATED_REQUIREMENTS};
    VkBufferMemoryRequirementsInfo2 info{VK_STRUCTURE_TYPE_BUFFER_MEMORY_REQUIREMENTS_INFO_2,nullptr,value->handle};
    VkMemoryRequirements2 required{VK_STRUCTURE_TYPE_MEMORY_REQUIREMENTS_2,&dedicated};
    vkGetBufferMemoryRequirements2(device,&info,&required);
    const auto& req=required.memoryRequirements;
    VkMemoryAllocateInfo alloc{VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO};
    VkMemoryDedicatedAllocateInfo one{VK_STRUCTURE_TYPE_MEMORY_DEDICATED_ALLOCATE_INFO};
    if(dedicated.requiresDedicatedAllocation){one.buffer=value->handle;alloc.pNext=&one;}
    alloc.allocationSize=req.size;alloc.memoryTypeIndex=memoryIndex(req.memoryTypeBits,host?
        VK_MEMORY_PROPERTY_HOST_VISIBLE_BIT|VK_MEMORY_PROPERTY_HOST_COHERENT_BIT:VK_MEMORY_PROPERTY_DEVICE_LOCAL_BIT);
    value->memory=memory.acquire(device,alloc,false);
    check(vkBindBufferMemory(device,value->handle,value->memory.handle,0),"vkBindBufferMemory");
    if(host) {
        void* address=nullptr;check(vkMapMemory(device,value->memory.handle,0,bytes,0,&address),"vkMapMemory");
        value->mapped=static_cast<uint8_t*>(address);
    }
    return value;
}
BufferRef Device::buffer(Usage usage,u32 bytes,const void* data) {
    VkBufferUsageFlags flags=VK_BUFFER_USAGE_VERTEX_BUFFER_BIT;
    if(usage==Usage::Index)flags=VK_BUFFER_USAGE_INDEX_BUFFER_BIT;
    if(usage==Usage::SkinInput)flags=VK_BUFFER_USAGE_STORAGE_BUFFER_BIT;
    if(usage==Usage::SkinOutput)flags|=VK_BUFFER_USAGE_STORAGE_BUFFER_BIT|VK_BUFFER_USAGE_TRANSFER_SRC_BIT;
    auto item=state->makeBuffer(flags,bytes,data!=nullptr);
    if(data)std::memcpy(item->mapped,data,bytes);
    return item;
}
void State::transition(Image& image,VkImageLayout layout) {
    auto from=access(image.layout),to=access(layout);
    VkImageMemoryBarrier barrier{VK_STRUCTURE_TYPE_IMAGE_MEMORY_BARRIER};
    barrier.srcAccessMask=from.mask;barrier.dstAccessMask=to.mask;
    barrier.oldLayout=image.layout;barrier.newLayout=layout;
    barrier.srcQueueFamilyIndex=barrier.dstQueueFamilyIndex=VK_QUEUE_FAMILY_IGNORED;
    barrier.image=image.handle;barrier.subresourceRange={image.aspect(),0,image.desc.mips,0,image.desc.layers};
    vkCmdPipelineBarrier(cmd(),from.stage,to.stage,0,0,nullptr,0,nullptr,1,&barrier);
    image.layout=layout;
}
ImageRef Device::texture(ImageDesc desc,const void* pixels) {
    auto& s=*state;
    auto item=std::make_shared<Image>();item->desc=desc;item->device=s.device;item->owner=&s.memory;
    VkImageCreateInfo image{VK_STRUCTURE_TYPE_IMAGE_CREATE_INFO};
    image.flags=desc.layers==6?VK_IMAGE_CREATE_CUBE_COMPATIBLE_BIT:0;
    image.imageType=VK_IMAGE_TYPE_2D;image.format=native(desc.format);image.extent={desc.width,desc.height,1};
    image.mipLevels=desc.mips;image.arrayLayers=desc.layers;image.samples=VK_SAMPLE_COUNT_1_BIT;
    image.tiling=VK_IMAGE_TILING_OPTIMAL;image.sharingMode=VK_SHARING_MODE_EXCLUSIVE;
    image.usage=VK_IMAGE_USAGE_SAMPLED_BIT|VK_IMAGE_USAGE_TRANSFER_SRC_BIT;
    image.usage|=pixels?VK_IMAGE_USAGE_TRANSFER_DST_BIT:desc.format==Format::Depth?
        VK_IMAGE_USAGE_DEPTH_STENCIL_ATTACHMENT_BIT:VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT;
    check(vkCreateImage(s.device,&image,nullptr,&item->handle),"vkCreateImage");
    VkMemoryDedicatedRequirements dedicated{VK_STRUCTURE_TYPE_MEMORY_DEDICATED_REQUIREMENTS};
    VkImageMemoryRequirementsInfo2 info{VK_STRUCTURE_TYPE_IMAGE_MEMORY_REQUIREMENTS_INFO_2,nullptr,item->handle};
    VkMemoryRequirements2 required{VK_STRUCTURE_TYPE_MEMORY_REQUIREMENTS_2,&dedicated};
    vkGetImageMemoryRequirements2(s.device,&info,&required);
    const auto& req=required.memoryRequirements;
    VkMemoryAllocateInfo alloc{VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO};
    VkMemoryDedicatedAllocateInfo one{VK_STRUCTURE_TYPE_MEMORY_DEDICATED_ALLOCATE_INFO};
    if(dedicated.requiresDedicatedAllocation){one.image=item->handle;alloc.pNext=&one;}
    alloc.allocationSize=req.size;alloc.memoryTypeIndex=s.memoryIndex(req.memoryTypeBits,VK_MEMORY_PROPERTY_DEVICE_LOCAL_BIT);
    item->memory=s.memory.acquire(s.device,alloc,true);
    check(vkBindImageMemory(s.device,item->handle,item->memory.handle,0),"vkBindImageMemory");
    VkImageViewCreateInfo view{VK_STRUCTURE_TYPE_IMAGE_VIEW_CREATE_INFO};
    view.image=item->handle;view.viewType=desc.layers==6?VK_IMAGE_VIEW_TYPE_CUBE:VK_IMAGE_VIEW_TYPE_2D;view.format=image.format;
    view.subresourceRange={item->aspect(),0,desc.mips,0,desc.layers};
    check(vkCreateImageView(s.device,&view,nullptr,&item->view),"vkCreateImageView");
    if(pixels) {
        const u32 bytes=desc.bytes();
        auto stage=s.makeBuffer(VK_BUFFER_USAGE_TRANSFER_SRC_BIT,bytes,true);
        std::memcpy(stage->mapped,pixels,bytes);
        auto command=s.cmd();s.frame().retained.push_back(item);s.frame().retained.push_back(stage);
        s.transition(*item,VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL);
        desc.each([&](u32 mip,u32 layer,u32 w,u32 h,u32 offset,u32) {
            VkBufferImageCopy copy{};copy.bufferOffset=offset;copy.imageExtent={w,h,1};
            copy.imageSubresource={item->aspect(),mip,layer,1};
            vkCmdCopyBufferToImage(command,stage->handle,item->handle,item->layout,1,&copy);
        });
        s.transition(*item,VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL);
    }
    return item;
}
void Device::read(const ImageRef& item,void* output,u32 size) {
    require(size==item->desc.bytes(),"Image readback shape.");
    auto& s=*state;auto capture=s.makeBuffer(VK_BUFFER_USAGE_TRANSFER_DST_BIT,size,true);
    auto previous=item->layout;
    require(previous!=VK_IMAGE_LAYOUT_UNDEFINED,"Image has not been rendered.");
    auto command=s.cmd();s.frame().retained.push_back(capture);s.frame().retained.push_back(item);
    s.transition(*item,VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL);
    item->desc.each([&](u32 mip,u32 layer,u32 w,u32 h,u32 offset,u32) {
        VkBufferImageCopy copy{};copy.bufferOffset=offset;copy.imageExtent={w,h,1};
        copy.imageSubresource={item->aspect(),mip,layer,1};
        vkCmdCopyImageToBuffer(command,item->handle,item->layout,capture->handle,1,&copy);
    });
    s.transition(*item,previous);s.drain();
    std::memcpy(output,capture->mapped,size);
}
void Device::read(const BufferRef& item,void* output,u32 size) {
    require(item->size==size,"Buffer readback shape.");
    auto& s=*state;auto capture=s.makeBuffer(VK_BUFFER_USAGE_TRANSFER_DST_BIT,size,true);
    auto command=s.cmd();s.frame().retained.push_back(capture);s.frame().retained.push_back(item);
    VkBufferCopy copy{0,0,size};vkCmdCopyBuffer(command,item->handle,capture->handle,1,&copy);
    s.drain();std::memcpy(output,capture->mapped,size);
}
void Device::palette(std::span<const NcmaSkinPaletteV5> values) {
    auto& s=*state;s.cmd();auto& f=s.frame();
    if(!f.bones)f.bones=s.makeBuffer(VK_BUFFER_USAGE_STORAGE_BUFFER_BIT,4*1024*1024,true);
    std::memcpy(f.bones->mapped,values.data(),values.size_bytes());
}
void Device::dispatch(const ProgramRef& program,const BufferRef& source,const BufferRef& dest,u32 vertices,u32 offset) {
    auto& s=*state;auto command=s.cmd();auto& f=s.frame();
    f.retained.insert(f.retained.end(),{program,source,dest});
    const u32 constants[4]{vertices,offset,0,0};
    auto set=s.bind(*program,constants,sizeof(constants));
    VkDescriptorBufferInfo data[]{{source->handle,0,source->size},{f.bones->handle,0,f.bones->size},{dest->handle,0,dest->size}};
    VkWriteDescriptorSet writes[3]{};
    for(u32 i=0;i<3;i++){
        auto& w=writes[i];w.sType=VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET;w.dstSet=set;w.dstBinding=1+i;
        w.descriptorCount=1;w.descriptorType=VK_DESCRIPTOR_TYPE_STORAGE_BUFFER;w.pBufferInfo=&data[i];
    }
    vkUpdateDescriptorSets(s.device,3,writes,0,nullptr);
    VkBufferMemoryBarrier barrier{VK_STRUCTURE_TYPE_BUFFER_MEMORY_BARRIER};
    barrier.srcQueueFamilyIndex=barrier.dstQueueFamilyIndex=VK_QUEUE_FAMILY_IGNORED;
    barrier.buffer=dest->handle;barrier.size=VK_WHOLE_SIZE;
    barrier.srcAccessMask=VK_ACCESS_VERTEX_ATTRIBUTE_READ_BIT|VK_ACCESS_TRANSFER_READ_BIT|VK_ACCESS_SHADER_WRITE_BIT;
    barrier.dstAccessMask=VK_ACCESS_SHADER_WRITE_BIT;
    vkCmdPipelineBarrier(command,VK_PIPELINE_STAGE_VERTEX_INPUT_BIT|VK_PIPELINE_STAGE_TRANSFER_BIT|VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT,
        VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT,0,0,nullptr,1,&barrier,0,nullptr);
    vkCmdBindPipeline(command,VK_PIPELINE_BIND_POINT_COMPUTE,program->handle);
    vkCmdBindDescriptorSets(command,VK_PIPELINE_BIND_POINT_COMPUTE,program->layout,0,1,&set,0,nullptr);
    vkCmdDispatch(command,(vertices+63)/64,1,1);
    barrier.srcAccessMask=VK_ACCESS_SHADER_WRITE_BIT;barrier.dstAccessMask=VK_ACCESS_VERTEX_ATTRIBUTE_READ_BIT|VK_ACCESS_TRANSFER_READ_BIT;
    vkCmdPipelineBarrier(command,VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT,VK_PIPELINE_STAGE_VERTEX_INPUT_BIT|VK_PIPELINE_STAGE_TRANSFER_BIT,
        0,0,nullptr,1,&barrier,0,nullptr);
}
}
