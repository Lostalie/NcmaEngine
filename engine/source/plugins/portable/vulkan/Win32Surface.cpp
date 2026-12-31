#define VK_USE_PLATFORM_WIN32_KHR
#define GLFW_EXPOSE_NATIVE_WIN32
#include "Context.h"
#include <GLFW/glfw3.h>
#include <GLFW/glfw3native.h>
namespace Ncma::Portable {
const char* windowExtension(){return VK_KHR_WIN32_SURFACE_EXTENSION_NAME;}
VkSurfaceKHR createWindowSurface(GLFWwindow* window,VkInstance instance) {
    require(glfwGetWindowAttrib(window,GLFW_CLIENT_API)==GLFW_NO_API,"Vulkan requires a no-API window.");
    VkWin32SurfaceCreateInfoKHR info{VK_STRUCTURE_TYPE_WIN32_SURFACE_CREATE_INFO_KHR};
    info.hinstance=GetModuleHandleW(nullptr);info.hwnd=glfwGetWin32Window(window);
    VkSurfaceKHR surface{};
    check(vkCreateWin32SurfaceKHR(instance,&info,nullptr,&surface),"vkCreateWin32SurfaceKHR");
    return surface;
}
VkExtent2D surfacePixels(GLFWwindow* window) {
    int w=0,h=0;glfwGetFramebufferSize(window,&w,&h);
    return {static_cast<u32>(std::max(0,w)),static_cast<u32>(std::max(0,h))};
}
}
