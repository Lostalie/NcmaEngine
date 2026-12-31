#include "Context.h"
#include <bit>
#include <cstdio>
#ifdef NCMA_GRAPHICS_PROBE
#include "RendererFaultProbe.h"
#endif

namespace Ncma::Portable {
namespace {
template<class T> T lookup(VkInstance instance,const char* name) noexcept {
#if defined(__cpp_lib_bit_cast)
    const auto result=std::bit_cast<T>(vkGetInstanceProcAddr(instance,name));
#else
    // NDK r23 libc++ has span but not bit_cast.
    const auto address=vkGetInstanceProcAddr(instance,name);
    T result{};
    static_assert(sizeof(result)==sizeof(address));
    std::memcpy(&result,&address,sizeof(result));
#endif
    return result;
}
template<class T> T proc(VkInstance instance,const char* name) {
    const auto result=lookup<T>(instance,name);
    require(result!=nullptr,name);return result;
}
VKAPI_ATTR VkBool32 VKAPI_CALL message(VkDebugUtilsMessageSeverityFlagBitsEXT severity,
    VkDebugUtilsMessageTypeFlagsEXT,const VkDebugUtilsMessengerCallbackDataEXT* callback,void* user) {
    static_cast<Messages*>(user)->append((severity&VK_DEBUG_UTILS_MESSAGE_SEVERITY_ERROR_BIT_EXT)!=0,
        callback->pMessage?callback->pMessage:"Vulkan validation");
    return VK_FALSE;
}
template<class T,class Enum> std::vector<T> enumerate(Enum operation) {
    u32 count=0;check(operation(&count,nullptr),"Vulkan enumeration count");
    std::vector<T> values(count);
    if(count)check(operation(&count,values.data()),"Vulkan enumeration");
    values.resize(count);return values;
}
bool support(VkPhysicalDevice device,VkFormat format,VkFormatFeatureFlags flags) {
    VkFormatProperties props{};vkGetPhysicalDeviceFormatProperties(device,format,&props);
    return (props.optimalTilingFeatures&flags)==flags;
}
bool extension(const std::vector<VkExtensionProperties>& extensions,const char* name) {
    return std::any_of(extensions.begin(),extensions.end(),[&](const auto& e){return !std::strcmp(e.extensionName,name);});
}
VkSurfaceFormatKHR surfaceFormat(VkPhysicalDevice device,VkSurfaceKHR surface) {
    auto formats=enumerate<VkSurfaceFormatKHR>([&](u32* n,VkSurfaceFormatKHR* data){
        return vkGetPhysicalDeviceSurfaceFormatsKHR(device,surface,n,data);});
    for(auto f:formats)
        if((f.format==VK_FORMAT_B8G8R8A8_UNORM || f.format==VK_FORMAT_R8G8B8A8_UNORM) &&
           f.colorSpace==VK_COLOR_SPACE_SRGB_NONLINEAR_KHR && support(device,f.format,VK_FORMAT_FEATURE_BLIT_DST_BIT))
            return f;
    return {};
}
// Keep the most specific unmet requirement across adapters. These fixed names are
// consumed by the Player without surfacing driver strings or file paths.
enum class Admission { Hardware, Swapchain, Surface, Formats, Queue };
const char* problem(Admission last) {
    switch(last) {
    case Admission::Swapchain:return "vulkan_swapchain";
    case Admission::Surface:return "vulkan_surface_format";
    case Admission::Formats:return "vulkan_image_formats";
    case Admission::Queue:return "vulkan_present_queue";
    default:return "vulkan_hardware";
    }
}
bool eligible(VkPhysicalDevice device,VkSurfaceKHR surface,bool pure,u32& family,u32& bits,u64& features,Admission& last) {
    VkPhysicalDeviceProperties props{};vkGetPhysicalDeviceProperties(device,&props);
    if(props.apiVersion<VK_API_VERSION_1_2 ||
       (props.deviceType!=VK_PHYSICAL_DEVICE_TYPE_DISCRETE_GPU && props.deviceType!=VK_PHYSICAL_DEVICE_TYPE_INTEGRATED_GPU) ||
       props.limits.maxImageDimension2D<4096 || props.limits.maxUniformBufferRange<416 ||
       props.limits.maxFramebufferWidth<4096 || props.limits.maxFramebufferHeight<4096)return false;
    last=std::max(last,Admission::Swapchain);
    const auto extensions=enumerate<VkExtensionProperties>([&](u32* n,VkExtensionProperties* data){
        return vkEnumerateDeviceExtensionProperties(device,nullptr,n,data);});
    if(!extension(extensions,VK_KHR_SWAPCHAIN_EXTENSION_NAME))return false;
    last=std::max(last,Admission::Surface);
    VkSurfaceCapabilitiesKHR caps{};
    check(vkGetPhysicalDeviceSurfaceCapabilitiesKHR(device,surface,&caps),"Vulkan surface capabilities");
    constexpr auto usage=VK_IMAGE_USAGE_TRANSFER_DST_BIT | VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT;
    if((caps.supportedUsageFlags&usage)!=usage || !surfaceFormat(device,surface).format)return false;

    last=std::max(last,Admission::Formats);
    VkFormatFeatureFlags sampled=VK_FORMAT_FEATURE_SAMPLED_IMAGE_BIT;
    auto linear=sampled|VK_FORMAT_FEATURE_SAMPLED_IMAGE_FILTER_LINEAR_BIT;
    if(!support(device,VK_FORMAT_R8G8B8A8_UNORM,linear|VK_FORMAT_FEATURE_BLIT_SRC_BIT|
        VK_FORMAT_FEATURE_COLOR_ATTACHMENT_BIT|VK_FORMAT_FEATURE_COLOR_ATTACHMENT_BLEND_BIT|
        VK_FORMAT_FEATURE_TRANSFER_SRC_BIT|VK_FORMAT_FEATURE_TRANSFER_DST_BIT))return false;
    features=NCMA_FEATURE_RGBA8|NCMA_FEATURE_LINEAR|NCMA_FEATURE_SYNC|NCMA_FEATURE_READBACK|NCMA_FEATURE_RESET_NOTIFICATION;
    if(support(device,VK_FORMAT_R8G8B8A8_SRGB,sampled|VK_FORMAT_FEATURE_TRANSFER_DST_BIT))features|=NCMA_FEATURE_SRGB;
    if(support(device,VK_FORMAT_D32_SFLOAT,sampled|VK_FORMAT_FEATURE_DEPTH_STENCIL_ATTACHMENT_BIT))features|=NCMA_FEATURE_DEPTH32;
    if(support(device,VK_FORMAT_R16G16B16A16_SFLOAT,linear|VK_FORMAT_FEATURE_COLOR_ATTACHMENT_BIT))features|=NCMA_FEATURE_HDR16;
    if(support(device,VK_FORMAT_R32G32B32A32_SFLOAT,linear)&&support(device,VK_FORMAT_R32G32_SFLOAT,linear))features|=NCMA_FEATURE_CUBE;
    const u64 scene=NCMA_FEATURE_SRGB|NCMA_FEATURE_DEPTH32|NCMA_FEATURE_HDR16;
    if(!pure && (features&scene)!=scene)return false;

    last=Admission::Queue;
    u32 count=0;vkGetPhysicalDeviceQueueFamilyProperties(device,&count,nullptr);
    std::vector<VkQueueFamilyProperties> queues(count);vkGetPhysicalDeviceQueueFamilyProperties(device,&count,queues.data());
    for(u32 i=0;i<count;++i) {
        VkBool32 ok=VK_FALSE;
        check(vkGetPhysicalDeviceSurfaceSupportKHR(device,i,surface,&ok),"Vulkan present support");
        if(!ok || !(queues[i].queueFlags&VK_QUEUE_GRAPHICS_BIT))continue;
        if((queues[i].queueFlags&VK_QUEUE_COMPUTE_BIT) && props.limits.maxComputeWorkGroupInvocations>=64 &&
            props.limits.maxComputeWorkGroupSize[0]>=64 && props.limits.maxPerStageDescriptorStorageBuffers>=3)
            features|=NCMA_FEATURE_COMPUTE;
        family=i;bits=queues[i].timestampValidBits;return true;
    }
    return false;
}
}
void State::init(const NcmaRendererDescriptionV1& desc,NcmaRendererDeviceV1& id,Messages& messages) {
    uiOnly=id.pure_ui!=0;vsync=desc.vsync!=0;
    u32 version=0;check(vkEnumerateInstanceVersion(&version),"Vulkan loader");
    require(version>=VK_API_VERSION_1_2,"Vulkan 1.2 loader required.");
    VkApplicationInfo app{VK_STRUCTURE_TYPE_APPLICATION_INFO};
    app.pApplicationName="NcmaPlayer";app.pEngineName="NcmaEngine";app.apiVersion=VK_API_VERSION_1_2;
    const char* layer="VK_LAYER_KHRONOS_validation";
    const char* extensions[]{VK_KHR_SURFACE_EXTENSION_NAME,windowExtension(),VK_EXT_DEBUG_UTILS_EXTENSION_NAME,VK_EXT_VALIDATION_FEATURES_EXTENSION_NAME};
    auto available=enumerate<VkExtensionProperties>([](u32* n,VkExtensionProperties* list){return vkEnumerateInstanceExtensionProperties(nullptr,n,list);});
    require(extension(available,extensions[0])&&extension(available,extensions[1]),"Missing platform Vulkan surface extensions.");
    VkInstanceCreateInfo info{VK_STRUCTURE_TYPE_INSTANCE_CREATE_INFO};
    info.pApplicationInfo=&app;info.enabledExtensionCount=2;info.ppEnabledExtensionNames=extensions;
    VkDebugUtilsMessengerCreateInfoEXT debug{VK_STRUCTURE_TYPE_DEBUG_UTILS_MESSENGER_CREATE_INFO_EXT};
    VkValidationFeatureEnableEXT enable=VK_VALIDATION_FEATURE_ENABLE_SYNCHRONIZATION_VALIDATION_EXT;
    VkValidationFeaturesEXT sync{VK_STRUCTURE_TYPE_VALIDATION_FEATURES_EXT};
    if(desc.validation) {
        auto layers=enumerate<VkLayerProperties>([](u32* n,VkLayerProperties* list){return vkEnumerateInstanceLayerProperties(n,list);});
        require(std::any_of(layers.begin(),layers.end(),[&](auto& l){return !std::strcmp(l.layerName,layer);}),"Missing VK_LAYER_KHRONOS_validation.");
        auto provided=enumerate<VkExtensionProperties>([&](u32* n,VkExtensionProperties* list){return vkEnumerateInstanceExtensionProperties(layer,n,list);});
        require(extension(available,extensions[2])&&extension(provided,extensions[3]),"Vulkan debug utils / synchronization validation unavailable.");
        debug.messageSeverity=VK_DEBUG_UTILS_MESSAGE_SEVERITY_WARNING_BIT_EXT|VK_DEBUG_UTILS_MESSAGE_SEVERITY_ERROR_BIT_EXT;
        debug.messageType=VK_DEBUG_UTILS_MESSAGE_TYPE_GENERAL_BIT_EXT|VK_DEBUG_UTILS_MESSAGE_TYPE_VALIDATION_BIT_EXT|VK_DEBUG_UTILS_MESSAGE_TYPE_PERFORMANCE_BIT_EXT;
        debug.pfnUserCallback=message;debug.pUserData=&messages;
        sync.enabledValidationFeatureCount=1;sync.pEnabledValidationFeatures=&enable;sync.pNext=&debug;
        info.pNext=&sync;info.enabledExtensionCount=4;info.enabledLayerCount=1;info.ppEnabledLayerNames=&layer;
    }
    check(vkCreateInstance(&info,nullptr,&instance),"vkCreateInstance");
    if(desc.validation)check(proc<PFN_vkCreateDebugUtilsMessengerEXT>(instance,"vkCreateDebugUtilsMessengerEXT")(instance,&debug,nullptr,&messenger),"Vulkan debug messenger");
#ifdef NCMA_GRAPHICS_PROBE
    if(desc.validation && Ncma::FaultProbe::take(Ncma::FaultProbe::Diagnostic)){
        VkDebugUtilsMessengerCallbackDataEXT probe{VK_STRUCTURE_TYPE_DEBUG_UTILS_MESSENGER_CALLBACK_DATA_EXT};
        probe.pMessage="Ncma probe message";
        proc<PFN_vkSubmitDebugUtilsMessageEXT>(instance,"vkSubmitDebugUtilsMessageEXT")(instance,
            VK_DEBUG_UTILS_MESSAGE_SEVERITY_ERROR_BIT_EXT,VK_DEBUG_UTILS_MESSAGE_TYPE_GENERAL_BIT_EXT,&probe);
    }
#endif
    surface=createWindowSurface(window,instance);
    auto devices=enumerate<VkPhysicalDevice>([&](u32* n,VkPhysicalDevice* values){return vkEnumeratePhysicalDevices(instance,n,values);});
    Admission last=Admission::Hardware;
    for(auto candidate:devices) {
        u64 supported{};u32 index{},bits{};
        if(!eligible(candidate,surface,uiOnly,index,bits,supported,last))continue;
        physical=candidate;family=index;timestampBits=bits;id.features=supported;
        vkGetPhysicalDeviceProperties(physical,&props);
        if(props.deviceType==VK_PHYSICAL_DEVICE_TYPE_DISCRETE_GPU)break;
    }
#ifdef NCMA_GRAPHICS_PROBE
    if(Ncma::FaultProbe::take(Ncma::FaultProbe::NoQueue)){physical=nullptr;last=Admission::Queue;}
#endif
    require(physical!=nullptr,problem(last));
    memory.limit=props.limits.maxMemoryAllocationCount;
    if(messenger)id.features|=NCMA_FEATURE_VALIDATION|NCMA_FEATURE_SYNC_VALIDATION;
#ifdef VK_API_VERSION_MAJOR
    id.api_major=VK_API_VERSION_MAJOR(props.apiVersion);id.api_minor=VK_API_VERSION_MINOR(props.apiVersion);
    id.api_patch=VK_API_VERSION_PATCH(props.apiVersion);
#else
    id.api_major=VK_VERSION_MAJOR(props.apiVersion);id.api_minor=VK_VERSION_MINOR(props.apiVersion);
    id.api_patch=VK_VERSION_PATCH(props.apiVersion);
#endif
    id.vendor_id=props.vendorID;id.device_id=props.deviceID;
    std::snprintf(id.adapter,sizeof(id.adapter),"%s",props.deviceName);
    std::snprintf(id.driver,sizeof(id.driver),"%u",props.driverVersion);
    float priority=1;
    VkDeviceQueueCreateInfo request{VK_STRUCTURE_TYPE_DEVICE_QUEUE_CREATE_INFO};
    request.queueFamilyIndex=family;request.queueCount=1;request.pQueuePriorities=&priority;
    const char* swap=VK_KHR_SWAPCHAIN_EXTENSION_NAME;
    VkPhysicalDeviceHostQueryResetFeatures reset{VK_STRUCTURE_TYPE_PHYSICAL_DEVICE_HOST_QUERY_RESET_FEATURES};
    VkPhysicalDeviceFeatures2 supported{VK_STRUCTURE_TYPE_PHYSICAL_DEVICE_FEATURES_2};supported.pNext=&reset;
    vkGetPhysicalDeviceFeatures2(physical,&supported);
    VkDeviceCreateInfo create{VK_STRUCTURE_TYPE_DEVICE_CREATE_INFO};
    create.queueCreateInfoCount=1;create.pQueueCreateInfos=&request;create.pNext=&reset;
    create.enabledExtensionCount=1;create.ppEnabledExtensionNames=&swap;
    check(vkCreateDevice(physical,&create,nullptr,&device),"vkCreateDevice");vkGetDeviceQueue(device,family,0,&queue);
    if(reset.hostQueryReset && timestampBits && props.limits.timestampComputeAndGraphics) {
        VkQueryPoolCreateInfo queries{VK_STRUCTURE_TYPE_QUERY_POOL_CREATE_INFO};
        queries.queryType=VK_QUERY_TYPE_TIMESTAMP;queries.queryCount=8;
        check(vkCreateQueryPool(device,&queries,nullptr,&timers),"vkCreateQueryPool");id.features|=NCMA_FEATURE_TIMESTAMPS;
    }
    for(auto& f:frames) {
        VkCommandPoolCreateInfo pool{VK_STRUCTURE_TYPE_COMMAND_POOL_CREATE_INFO};
        pool.flags=VK_COMMAND_POOL_CREATE_TRANSIENT_BIT;pool.queueFamilyIndex=family;
        check(vkCreateCommandPool(device,&pool,nullptr,&f.pool),"vkCreateCommandPool");
        VkCommandBufferAllocateInfo allocate{VK_STRUCTURE_TYPE_COMMAND_BUFFER_ALLOCATE_INFO};
        allocate.commandPool=f.pool;allocate.commandBufferCount=1;allocate.level=VK_COMMAND_BUFFER_LEVEL_PRIMARY;
        check(vkAllocateCommandBuffers(device,&allocate,&f.commands),"vkAllocateCommandBuffers");
        VkSemaphoreCreateInfo semaphore{VK_STRUCTURE_TYPE_SEMAPHORE_CREATE_INFO};
        check(vkCreateSemaphore(device,&semaphore,nullptr,&f.acquired),"Vulkan acquisition semaphore");
        VkFenceCreateInfo fence{VK_STRUCTURE_TYPE_FENCE_CREATE_INFO};
        check(vkCreateFence(device,&fence,nullptr,&f.done),"vkCreateFence");
        f.retained.reserve(512);f.framebuffers.reserve(36);
    }
    createPasses();
    require(recreate(),"Vulkan window has no drawable pixels.");
}
Device::Device(PresentationWindow* window,const NcmaRendererDescriptionV1& desc,NcmaRendererDeviceV1& id,Messages& messages):state(std::make_unique<State>()) {
    state->window=window;state->init(desc,id,messages);
}
Device::~Device()=default;
void State::waitFrame(Frame& f) {
    if(!f.submitted)return;
    check(vkWaitForFences(device,1,&f.done,VK_TRUE,2000000000ull),"Vulkan frame completion timeout.");
    completed=std::max(completed,f.serial);
    check(vkResetFences(device,1,&f.done),"vkResetFences");
    f.submitted=false;
}
void State::recycle(Frame& f) {
    for(auto fb:f.framebuffers)vkDestroyFramebuffer(device,fb,nullptr);
    f.framebuffers.clear();f.retained.clear();f.offset=0;f.sets=0;
}
VkCommandBuffer State::cmd() {
    auto& f=frame();
    if(!recording) {
        waitFrame(f);
        check(vkResetCommandPool(device,f.pool,0),"vkResetCommandPool");
        for(auto pool:f.pools)check(vkResetDescriptorPool(device,pool,0),"vkResetDescriptorPool");
        recycle(f);
        VkCommandBufferBeginInfo begin{VK_STRUCTURE_TYPE_COMMAND_BUFFER_BEGIN_INFO};
        begin.flags=VK_COMMAND_BUFFER_USAGE_ONE_TIME_SUBMIT_BIT;
        check(vkBeginCommandBuffer(f.commands,&begin),"vkBeginCommandBuffer");recording=true;
    }
    return f.commands;
}
void State::submit(VkSemaphore signal) {
    auto& f=frame();
    check(vkEndCommandBuffer(f.commands),"vkEndCommandBuffer");
    VkSubmitInfo info{VK_STRUCTURE_TYPE_SUBMIT_INFO};
    info.commandBufferCount=1;info.pCommandBuffers=&f.commands;
    VkPipelineStageFlags waitStage=VK_PIPELINE_STAGE_TRANSFER_BIT;
    if(signal) {
        info.waitSemaphoreCount=1;info.pWaitSemaphores=&f.acquired;info.pWaitDstStageMask=&waitStage;
        info.signalSemaphoreCount=1;info.pSignalSemaphores=&signal;
    }
    check(vkQueueSubmit(queue,1,&info,f.done),"vkQueueSubmit");
    f.submitted=true;f.serial=++serial;recording=false;slot=1-slot;
}
void State::drain() {
    if(recording)submit();
    for(auto& f:frames){waitFrame(f);recycle(f);}
}
void State::destroySwapchain() noexcept {
    for(auto signal:presented)vkDestroySemaphore(device,signal,nullptr);
    presented.clear();images.clear();
    if(swapchain)vkDestroySwapchainKHR(device,swapchain,nullptr);
    swapchain={};
}
bool State::recreate() {
    VkSurfaceCapabilitiesKHR caps{};
    check(vkGetPhysicalDeviceSurfaceCapabilitiesKHR(physical,surface,&caps),"vkGetPhysicalDeviceSurfaceCapabilitiesKHR");
    auto size=caps.currentExtent;
    if(size.width==UINT32_MAX)size=surfacePixels(window);
    rebuild=true;
    if(!size.width||!size.height)return false;
    if(swapchain) {
        // Only replacement/shutdown retires the presentation queue. Regular frames use fences.
        drain();memory.trim(device);check(vkQueueWaitIdle(queue),"Vulkan presentation retirement");
    }
    extent.width=std::clamp(size.width,caps.minImageExtent.width,caps.maxImageExtent.width);
    extent.height=std::clamp(size.height,caps.minImageExtent.height,caps.maxImageExtent.height);
    auto format=surfaceFormat(physical,surface);
    require(format.format!=VK_FORMAT_UNDEFINED,"Vulkan window no longer supports SDR presentation.");
    auto modes=enumerate<VkPresentModeKHR>([&](u32* n,VkPresentModeKHR* list){return vkGetPhysicalDeviceSurfacePresentModesKHR(physical,surface,n,list);});
    auto has=[&](VkPresentModeKHR mode){return std::find(modes.begin(),modes.end(),mode)!=modes.end();};
    VkSwapchainCreateInfoKHR create{VK_STRUCTURE_TYPE_SWAPCHAIN_CREATE_INFO_KHR};
    create.surface=surface;create.minImageCount=std::max(caps.minImageCount,3u);
    if(caps.maxImageCount)create.minImageCount=std::min(create.minImageCount,caps.maxImageCount);
    create.imageFormat=format.format;create.imageColorSpace=format.colorSpace;create.imageExtent=extent;
    // Presentation blits directly. Desktop overlay layers can also attach a view to an acquired image.
    create.imageArrayLayers=1;create.imageUsage=VK_IMAGE_USAGE_TRANSFER_DST_BIT | VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT;
    require((caps.supportedUsageFlags&create.imageUsage)==create.imageUsage,"Missing transfer or color surface usage.");
    create.imageSharingMode=VK_SHARING_MODE_EXCLUSIVE;
    create.preTransform=caps.currentTransform;create.compositeAlpha=VK_COMPOSITE_ALPHA_OPAQUE_BIT_KHR;
#if defined(__ANDROID__)
    // The final blit is in window coordinates, with no display pre-rotation applied.
    // Let the compositor rotate the image into the physical display orientation.
    require((caps.supportedTransforms&VK_SURFACE_TRANSFORM_IDENTITY_BIT_KHR)!=0,
            "Android surface needs a pre-rotated renderer.");
    create.preTransform=VK_SURFACE_TRANSFORM_IDENTITY_BIT_KHR;
    compositorRotates=caps.currentTransform!=create.preTransform;
    // Some Android producers delegate composition to the native window.
    if (!(caps.supportedCompositeAlpha & create.compositeAlpha) &&
        (caps.supportedCompositeAlpha & VK_COMPOSITE_ALPHA_INHERIT_BIT_KHR))
        create.compositeAlpha=VK_COMPOSITE_ALPHA_INHERIT_BIT_KHR;
#endif
    require((caps.supportedCompositeAlpha&create.compositeAlpha)!=0,"Opaque surface required.");
    create.presentMode=vsync?VK_PRESENT_MODE_FIFO_KHR:has(VK_PRESENT_MODE_IMMEDIATE_KHR)?VK_PRESENT_MODE_IMMEDIATE_KHR:
        has(VK_PRESENT_MODE_MAILBOX_KHR)?VK_PRESENT_MODE_MAILBOX_KHR:VK_PRESENT_MODE_FIFO_KHR;
    create.clipped=VK_TRUE;create.oldSwapchain=swapchain;
    VkSwapchainKHR fresh{};
    const auto status=vkCreateSwapchainKHR(device,&create,nullptr,&fresh);
    if(status==VK_ERROR_OUT_OF_DATE_KHR){destroySwapchain();return false;}
    check(status,"vkCreateSwapchainKHR");destroySwapchain();swapchain=fresh;
    images=enumerate<VkImage>([&](u32* n,VkImage* list){return vkGetSwapchainImagesKHR(device,swapchain,n,list);});
    presented.resize(images.size());
    VkSemaphoreCreateInfo semaphore{VK_STRUCTURE_TYPE_SEMAPHORE_CREATE_INFO};
    for(auto& signal:presented)check(vkCreateSemaphore(device,&semaphore,nullptr,&signal),"Vulkan present semaphore");
    rebuild=false;return true;
}
void Device::resize(u32 width,u32 height) {
    if(width!=state->extent.width||height!=state->extent.height)state->rebuild=true;
}
void State::onSuboptimal() {
#if defined(__ANDROID__)
    // A compositor rotation can report SUBOPTIMAL on every successful present.
    // The host also handles SurfaceChanged. OUT_OF_DATE still forces replacement.
    if(compositorRotates) {
        const auto size=surfacePixels(window);
        if(size.width==extent.width && size.height==extent.height)return;
    }
#endif
    rebuild=true;
}
bool Device::present(const ImageRef& color) {
    auto& s=*state;
    if(s.rebuild&&!s.recreate()){if(s.recording)s.submit();return false;}
    u32 index=0;
    for(int retry=0;;++retry) {
        s.cmd();
        auto result=
#ifdef NCMA_GRAPHICS_PROBE
            Ncma::FaultProbe::take(Ncma::FaultProbe::StaleAcquire)?VK_ERROR_OUT_OF_DATE_KHR:
#endif
            vkAcquireNextImageKHR(s.device,s.swapchain,2000000000ull,s.frame().acquired,VK_NULL_HANDLE,&index);
        if(result==VK_ERROR_OUT_OF_DATE_KHR){
            s.rebuild=true;
            if(retry||!s.recreate()){if(s.recording)s.submit();return false;}
            continue;
        }
        if(result==VK_SUBOPTIMAL_KHR)s.onSuboptimal();else check(result,"vkAcquireNextImageKHR");
        break;
    }
    VkCommandBuffer command=s.cmd();s.frame().retained.push_back(color);
    s.transition(*color,VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL);
    VkImageMemoryBarrier barrier{VK_STRUCTURE_TYPE_IMAGE_MEMORY_BARRIER};
    barrier.srcQueueFamilyIndex=barrier.dstQueueFamilyIndex=VK_QUEUE_FAMILY_IGNORED;
    barrier.image=s.images[index];barrier.subresourceRange={VK_IMAGE_ASPECT_COLOR_BIT,0,1,0,1};
    barrier.oldLayout=VK_IMAGE_LAYOUT_UNDEFINED;barrier.newLayout=VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL;
    barrier.dstAccessMask=VK_ACCESS_TRANSFER_WRITE_BIT;
    vkCmdPipelineBarrier(command,VK_PIPELINE_STAGE_TRANSFER_BIT,VK_PIPELINE_STAGE_TRANSFER_BIT,0,0,nullptr,0,nullptr,1,&barrier);
    VkImageBlit region{};
    region.srcSubresource=region.dstSubresource={VK_IMAGE_ASPECT_COLOR_BIT,0,0,1};
    region.srcOffsets[1]={static_cast<int32_t>(color->desc.width),static_cast<int32_t>(color->desc.height),1};
    region.dstOffsets[1]={static_cast<int32_t>(s.extent.width),static_cast<int32_t>(s.extent.height),1};
    vkCmdBlitImage(command,color->handle,color->layout,barrier.image,barrier.newLayout,1,&region,VK_FILTER_NEAREST);
    barrier.oldLayout=barrier.newLayout;barrier.newLayout=VK_IMAGE_LAYOUT_PRESENT_SRC_KHR;
    barrier.srcAccessMask=VK_ACCESS_TRANSFER_WRITE_BIT;barrier.dstAccessMask=0;
    vkCmdPipelineBarrier(command,VK_PIPELINE_STAGE_TRANSFER_BIT,VK_PIPELINE_STAGE_BOTTOM_OF_PIPE_BIT,0,0,nullptr,0,nullptr,1,&barrier);
    s.submit(s.presented[index]);
    VkPresentInfoKHR info{VK_STRUCTURE_TYPE_PRESENT_INFO_KHR};
    info.waitSemaphoreCount=1;info.pWaitSemaphores=&s.presented[index];info.swapchainCount=1;info.pSwapchains=&s.swapchain;info.pImageIndices=&index;
    auto result=vkQueuePresentKHR(s.queue,&info);
#ifdef NCMA_GRAPHICS_PROBE
    if(result==VK_SUCCESS && Ncma::FaultProbe::take(Ncma::FaultProbe::StalePresent))result=VK_ERROR_OUT_OF_DATE_KHR;
    if(result==VK_SUCCESS && Ncma::FaultProbe::take(Ncma::FaultProbe::Suboptimal))result=VK_SUBOPTIMAL_KHR;
#endif
    if(result==VK_ERROR_OUT_OF_DATE_KHR){s.rebuild=true;return false;}
    if(result==VK_SUBOPTIMAL_KHR){s.onSuboptimal();return true;}
    check(result,"vkQueuePresentKHR");return true;
}
void Device::wait(){
    if(!state->lost)state->drain();
    state->memory.trim(state->device);
}
void Device::abandon() noexcept {state->recording=false;}
void Device::stamp(u32 domain,bool start) {
    auto& s=*state;auto command=s.cmd();
    const auto base=(domain-1)*2;
    if(start)vkResetQueryPool(s.device,s.timers,base,2);
    else s.querySerial[domain-1]=s.serial+1;
    vkCmdWriteTimestamp(command,start?VK_PIPELINE_STAGE_TOP_OF_PIPE_BIT:VK_PIPELINE_STAGE_BOTTOM_OF_PIPE_BIT,
        s.timers,base+(start?0:1));
}
bool Device::poll(u32 domain,double& ms) {
    auto& s=*state;const auto expected=s.querySerial[domain-1];
    if(expected>s.serial)return false;
    if(expected>s.completed)for(auto& f:s.frames)if(f.submitted && f.serial>=expected) {
        auto code=vkGetFenceStatus(s.device,f.done);
        if(code==VK_NOT_READY)continue;
        check(code,"vkGetFenceStatus");s.completed=std::max(s.completed,f.serial);
    }
    if(expected>s.completed)return false;
    u64 values[2]{};
    auto code=vkGetQueryPoolResults(s.device,s.timers,(domain-1)*2,2,sizeof(values),values,sizeof(u64),VK_QUERY_RESULT_64_BIT);
    if(code==VK_NOT_READY)return false;
    check(code,"vkGetQueryPoolResults");
    const u64 mask=UINT64_MAX>>(64-s.timestampBits);
    ms=static_cast<double>((values[1]-values[0])&mask)*s.props.limits.timestampPeriod/1000000.;
    return true;
}
State::~State() {
    if(device){
        (void)vkDeviceWaitIdle(device);
        activeColor.reset();activeDepth.reset();
        for(auto& f:frames) {
            recycle(f);f.constants.reset();f.bones.reset();
            for(auto pool:f.pools)vkDestroyDescriptorPool(device,pool,nullptr);
            vkDestroySemaphore(device,f.acquired,nullptr);vkDestroyFence(device,f.done,nullptr);
            vkDestroyCommandPool(device,f.pool,nullptr);
        }
        memory.trim(device);
        destroySwapchain();
        for(auto sampler:samplers)vkDestroySampler(device,sampler,nullptr);
        for(auto pass:passes)vkDestroyRenderPass(device,pass,nullptr);
        vkDestroyQueryPool(device,timers,nullptr);
        vkDestroyDevice(device,nullptr);
    }
    if(surface)vkDestroySurfaceKHR(instance,surface,nullptr);
    if(messenger) {
        if(auto destroy=lookup<PFN_vkDestroyDebugUtilsMessengerEXT>(instance,"vkDestroyDebugUtilsMessengerEXT"))
            destroy(instance,messenger,nullptr);
    }
    if(instance)vkDestroyInstance(instance,nullptr);
}
}
