#pragma once
#include "../Device.h"
#include <vulkan/vulkan.h>
#include <cstring>

namespace Ncma::Portable {
inline void check(VkResult code,const char* where) {
    if(code==VK_SUCCESS)return;
    throw Failure(code==VK_ERROR_DEVICE_LOST?NCMA_DEVICE_LOST:code==VK_TIMEOUT?NCMA_SHUTDOWN_TIMEOUT:NCMA_INTERNAL_ERROR,where,code);
}
inline void require(bool ok,const char* message) {
    if(!ok)throw Failure(NCMA_UNSUPPORTED_FEATURE,message);
}
const char* windowExtension();
VkSurfaceKHR createWindowSurface(PresentationWindow*,VkInstance);
VkExtent2D surfacePixels(PresentationWindow*);

// A memory block becomes reusable only when the last view and the last in-flight
// command buffer have released it. No image, view, descriptor or handle is recycled.
struct MemoryBlock {
    VkDeviceMemory handle{};
    VkDeviceSize bytes{};
    u32 type{};
    bool image{},dedicated{};
};
struct DeviceMemory {
    std::array<MemoryBlock,128> idle{};
    size_t count{};
    u64 reserved{},peak{},spare{},allocations{},releases{},hits{};
    u32 limit{};
    MemoryBlock acquire(VkDevice,const VkMemoryAllocateInfo&,bool image);
    void retire(VkDevice,MemoryBlock) noexcept;
    void trim(VkDevice) noexcept;
};
struct Image {
    VkDevice device{};
    ImageDesc desc;
    VkImage handle{};
    VkImageView view{};
    DeviceMemory* owner{};
    MemoryBlock memory{};
    VkImageLayout layout=VK_IMAGE_LAYOUT_UNDEFINED;
    VkImageAspectFlags aspect() const {return desc.format==Format::Depth?VK_IMAGE_ASPECT_DEPTH_BIT:VK_IMAGE_ASPECT_COLOR_BIT;}
    ~Image();
};
struct Buffer {
    VkDevice device{};
    VkBuffer handle{};
    DeviceMemory* owner{};
    MemoryBlock memory{};
    uint8_t* mapped{};
    u32 size{};
    ~Buffer();
};
struct Program {
    VkDevice device{};
    VkPipeline handle{};
    VkPipelineLayout layout{};
    VkDescriptorSetLayout descriptors{};
    Kind kind{};
    u32 imageMask{},samplerMask{};
    ~Program();
};
enum PassId:u32 { Display, Overlay, Depth, Scene, Post, PassCount };
struct Frame {
    VkCommandPool pool{};
    VkCommandBuffer commands{};
    VkSemaphore acquired{};
    VkFence done{};
    std::vector<VkDescriptorPool> pools;
    std::vector<VkFramebuffer> framebuffers;
    std::vector<std::shared_ptr<void>> retained;
    BufferRef constants,bones;
    u32 offset{},sets{};
    bool submitted{};
    u64 serial{};
};
struct State {
    VkInstance instance{};
    VkDebugUtilsMessengerEXT messenger{};
    VkSurfaceKHR surface{};
    VkPhysicalDevice physical{};
    VkPhysicalDeviceProperties props{};
    VkDevice device{};
    VkQueue queue{};
    u32 family{},timestampBits{};
    PresentationWindow* window{};
    bool vsync{},uiOnly{},rebuild{},recording{},lost{};
#if defined(__ANDROID__)
    bool compositorRotates{};
#endif
    VkExtent2D extent{};
    VkSwapchainKHR swapchain{};
    std::vector<VkImage> images;
    // Present can outlive the submit fence. Reuse only after reacquiring this image.
    std::vector<VkSemaphore> presented;
    std::array<VkSampler,4> samplers{};
    std::array<VkRenderPass,PassCount> passes{};
    VkQueryPool timers{};
    u64 serial{},completed{};
    std::array<u64,4> querySerial{};
    DeviceMemory memory;
    std::array<Frame,2> frames{};
    u32 slot{};
    ImageRef activeColor,activeDepth;
    Rect area{};
    PassId passId{};
    Frame& frame(){return frames[slot];}
    void init(const NcmaRendererDescriptionV1&,NcmaRendererDeviceV1&,Messages&);
    bool recreate();
    void onSuboptimal();
    void destroySwapchain() noexcept;
    void createPasses();
    void recycle(Frame& f);
    void waitFrame(Frame& f);
    VkCommandBuffer cmd();
    void submit(VkSemaphore signal=VK_NULL_HANDLE);
    void drain();
    void transition(Image& image,VkImageLayout layout);
    u32 memoryIndex(u32 bits,VkMemoryPropertyFlags flags) const;
    BufferRef makeBuffer(VkBufferUsageFlags,u32 bytes,bool host);
    VkDescriptorSet bind(const Program&,const void* constants,u32 size);
    ~State();
};
}
