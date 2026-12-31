// Android-only device test. No desktop window toolkit and no platform permission required.
#include "Context.h"
#include <android/hardware_buffer.h>
#include <media/NdkImageReader.h>
#include <cstdio>
#include <chrono>
#include <thread>
#include <android/log.h>
#include <android/native_activity.h>
#include <cstdarg>

using namespace Ncma::Portable;

static void report(const char* format, ...) {
    va_list args;
    va_start(args,format);
    __android_log_vprint(ANDROID_LOG_INFO,"NcmaVulkan",format,args);
    va_end(args);
}

static void present(int w, int h) {
    AImageReader* raw = nullptr;
    const auto usage = AHARDWAREBUFFER_USAGE_GPU_COLOR_OUTPUT | AHARDWAREBUFFER_USAGE_CPU_READ_OFTEN;
    require(AImageReader_newWithUsage(w,h,AIMAGE_FORMAT_RGBA_8888,usage,3,&raw)==AMEDIA_OK,"AImageReader");
    std::unique_ptr<AImageReader,decltype(&AImageReader_delete)> reader(raw,AImageReader_delete);
    ANativeWindow* window = nullptr;
    require(AImageReader_getWindow(reader.get(),&window)==AMEDIA_OK,"native window");
    const auto extent = surfacePixels(window);
    require(extent.width==u32(w) && extent.height==u32(h),"native window dimensions");
    NcmaRendererDescriptionV1 desc{};
    desc.struct_size=sizeof(desc);
    desc.backend=NCMA_DEVICE_VULKAN;
    desc.vsync=1;
    NcmaRendererDeviceV1 info{};
    Messages messages;
    report("creating device and Android surface");
    Device device(window,desc,info,messages);
    report("adapter=%s api=%u.%u.%u driver=%s extent=%dx%d",info.adapter,info.api_major,
        info.api_minor,info.api_patch,info.driver,w,h);
    auto image=device.texture({u32(w),u32(h),Format::Rgba});
    for (int frame=0; frame<3; ++frame) {
        const float clear[]{(frame+1)/4.0f,.5f,.875f,1};
        device.pass(image,{},clear);
        device.endPass();
        report("submitting");
        require(device.present(image),"present");
        device.wait();
        report("acquiring");
        AImage* next=nullptr;
        const auto timeout=std::chrono::steady_clock::now()+std::chrono::seconds(3);
        while (AImageReader_acquireNextImage(reader.get(),&next)==AMEDIA_IMGREADER_NO_BUFFER_AVAILABLE &&
               std::chrono::steady_clock::now()<timeout)
            std::this_thread::sleep_for(std::chrono::milliseconds(3));
        require(next!=nullptr,"image timeout");
        std::unique_ptr<AImage,decltype(&AImage_delete)> captured(next,AImage_delete);
        uint8_t* pixels=nullptr;
        int length=0,row=0,stride=0;
        require(AImage_getPlaneData(next,0,&pixels,&length)==AMEDIA_OK &&
                AImage_getPlaneRowStride(next,0,&row)==AMEDIA_OK &&
                AImage_getPlanePixelStride(next,0,&stride)==AMEDIA_OK && stride==4,"RGBA plane");
        for (int y : {0,h/2,h-1}) for (int x : {0,w/2,w-1}) {
            const int offset=y*row+x*stride;
            require(offset>=0 && offset+4<=length,"pixel range");
            for (int c=0;c<4;++c)
                require(std::abs(float(pixels[offset+c])-255.0f*clear[c])<=1.0f,"unexpected presented pixel");
        }
        report("frame=%d rgba=%u,%u,%u,%u",frame,pixels[0],pixels[1],pixels[2],pixels[3]);
    }
    require(messages.errors==0,"Vulkan errors");
}

static void checkSurface() {
    try {
        present(192,108);
        present(256,144);
        report("PASS Android Vulkan surface recreation and six presented frames");
    } catch (const Failure& e) {
        report("FAIL %s (status=%u native=%d)",e.what(),e.result,e.native);
    } catch (const std::exception& e) {
        report("FAIL %s",e.what());
    }
}

extern "C" void ANativeActivity_onCreate(ANativeActivity*, void*, size_t) {
    // Use the Android application process and its initialized graphics environment.
    // Readback uses independent, finite-lived ImageReader surfaces, never the activity window.
    std::thread(checkSurface).detach();
}
