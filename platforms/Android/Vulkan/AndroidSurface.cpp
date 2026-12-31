#define VK_USE_PLATFORM_ANDROID_KHR
#include "Context.h"
#include <android/native_window.h>

namespace Ncma::Portable {
const char* windowExtension() { return VK_KHR_ANDROID_SURFACE_EXTENSION_NAME; }

// The host keeps its ANativeWindow reference alive until the device is retired.
VkSurfaceKHR createWindowSurface(PresentationWindow* window, VkInstance instance) {
    require(window != nullptr, "Missing Android native window.");
    VkAndroidSurfaceCreateInfoKHR info{VK_STRUCTURE_TYPE_ANDROID_SURFACE_CREATE_INFO_KHR};
    info.window = window;
    VkSurfaceKHR surface{};
    check(vkCreateAndroidSurfaceKHR(instance, &info, nullptr, &surface), "vkCreateAndroidSurfaceKHR");
    return surface;
}

VkExtent2D surfacePixels(PresentationWindow* window) {
    if (!window) return {};
    const int w = ANativeWindow_getWidth(window), h = ANativeWindow_getHeight(window);
    return { static_cast<u32>(std::max(0, w)), static_cast<u32>(std::max(0, h)) };
}
}
