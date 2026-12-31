#include "Context.h"
#include <android/log.h>
#include <cmath>
#include "Shaders.h"

using namespace Ncma::Portable;

// Count actual Vulkan calls without adding instrumentation to production builds.
static thread_local unsigned creations,suboptimal;
extern "C" VkResult __real_vkCreateSwapchainKHR(VkDevice,const VkSwapchainCreateInfoKHR*,
                                               const VkAllocationCallbacks*,VkSwapchainKHR*);
extern "C" VkResult __wrap_vkCreateSwapchainKHR(VkDevice d,const VkSwapchainCreateInfoKHR* info,
                                               const VkAllocationCallbacks* alloc,VkSwapchainKHR* out) {
    ++creations;
    return __real_vkCreateSwapchainKHR(d,info,alloc,out);
}
extern "C" VkResult __real_vkQueuePresentKHR(VkQueue,const VkPresentInfoKHR*);
extern "C" VkResult __wrap_vkQueuePresentKHR(VkQueue queue,const VkPresentInfoKHR* info) {
    auto status=__real_vkQueuePresentKHR(queue,info);
    if(status==VK_SUBOPTIMAL_KHR) ++suboptimal;
    return status;
}

namespace {
struct MeshVertex { float x,y,z, nx,ny,nz, u,v, r,g,b,lit; };
struct OverlayVertex { float x,y,u,v,padding[9]{}; };
static_assert(sizeof(MeshVertex)==48 && sizeof(OverlayVertex)==52);
constexpr u32 HudWidth=1280, HudHeight=720;

struct WindowScene {
    Messages messages;
    NcmaRendererDeviceV1 info{};
    Device device;
    ProgramRef mesh,sky,ui;
    ImageRef white,hud,hdr,depth,display;
    BufferRef island,quad;
    u32 count{},width{},height{},frames{};
    Rect hudArea{};

    static NcmaRendererDescriptionV1 description() {
        NcmaRendererDescriptionV1 d{};
        d.struct_size=sizeof(d);
        d.backend=NCMA_DEVICE_VULKAN;
        d.vsync=1;
        return d;
    }

    WindowScene(ANativeWindow* window,const MeshVertex* vertices,u32 n,const u32* pixels)
        : device(window,description(),info,messages),count(n) {
        const auto size=surfacePixels(window);
        require(size.width && size.height,"empty window");
        const float scale=std::min({1.f,1600.f/size.width,900.f/size.height});
        width=std::max(1u,u32(size.width*scale));
        height=std::max(1u,u32(size.height*scale));
        const float fit=std::min(float(width)/HudWidth,float(height)/HudHeight);
        const u32 w=u32(HudWidth*fit),h=u32(HudHeight*fit);
        require(w>=64 && h>=36,"window too small");
        hudArea={(width-w)/2,(height-h)/2,w,h};
        mesh=device.program(Kind::Geometry,Mesh_vert,Mesh_frag);
        sky=device.program(Kind::Tone,Sky_vert,Sky_frag);
        ui=device.program(Kind::Ui,Overlay_vert,Overlay_frag);
        const u32 pixel=0xffffffffu;
        white=device.texture({1,1,Format::Rgba},&pixel);
        hud=device.texture({HudWidth,HudHeight,Format::Rgba},pixels);
        island=device.buffer(Usage::Vertex,n*sizeof(MeshVertex),vertices);
        const OverlayVertex corners[]={{-1,-1,0,0},{1,-1,1,0},{1,1,1,1},{1,1,1,1},{-1,1,0,1},{-1,-1,0,0}};
        quad=device.buffer(Usage::Vertex,sizeof(corners),corners);
        targets(64,64);
        verifyDepth();
        targets(width,height);
        __android_log_print(ANDROID_LOG_INFO,"NcmaWindow",
            "BOUND adapter=%s surface=%ux%u target=%ux%u vertices=%u",info.adapter,size.width,size.height,width,height,n);
    }

    void targets(u32 w,u32 h) {
        hdr=device.texture({w,h,Format::Hdr});
        depth=device.texture({w,h,Format::Depth});
        display=device.texture({w,h,Format::Rgba});
    }

    void draw(const BufferRef& vertices,u32 total,const float (&view)[8],bool showHud) {
        const float clear[4]{};
        Call geometry{};
        geometry.program=mesh;
        geometry.vertices=vertices;
        geometry.count=total;
        geometry.constants=view;
        geometry.byteCount=sizeof(view);
        geometry.images.fill(white);
        device.pass(hdr,depth,clear);
        device.draw(geometry);
        device.endPass();
        Call resolve{};
        resolve.program=sky;
        resolve.constants=view;
        resolve.byteCount=sizeof(view);
        resolve.images[0]=hdr;
        device.pass(display,{},clear);
        device.draw(resolve);
        device.endPass();
        if (showHud) {
            Call overlay{};
            overlay.program=ui;
            overlay.constants=view;
            overlay.byteCount=sizeof(view);
            overlay.vertices=quad;
            overlay.count=6;
            overlay.images[0]=hud;
            overlay.viewport=hudArea;
            device.pass(display,{},nullptr,true);
            device.draw(overlay);
            device.endPass();
        }
    }

    void verifyDepth() {
        // Draw the occluder first. Without depth writes the blue triangle would win.
        MeshVertex triangles[6]{};
        for (int i=0;i<6;++i) {
            const bool near=i<3;
            triangles[i]={i%3==0?-3.f:i%3==1?3.f:0.f,i%3==2?5.f:0.f,near?1.f:-1.f,
                          0,0,1,0,0,near?1.f:0.f,0,near?0.f:1.f,1};
        }
        const auto buffer=device.buffer(Usage::Vertex,sizeof(triangles),triangles);
        const float view[8]={0,14,1,.34f,0,0,0,0};
        draw(buffer,6,view,false);
        std::array<u32,64*64> rgba{};
        std::array<float,64*64> z{};
        device.read(display,rgba.data(),sizeof(rgba));
        device.read(depth,z.data(),sizeof(z));
        constexpr u32 center=32*64+32;
        const float expected=1.005f*(1-.2f/(14.f-1.f/std::cos(.15f)));
        require((rgba[center]&255)>250 && ((rgba[center]>>16)&255)<2 &&
                std::abs(z[center]-expected)<.0001f && z[0]==1.f,"depth occlusion check");
        __android_log_print(ANDROID_LOG_INFO,"NcmaWindow","DEPTH red-first z=%.6f clear=%.1f",z[center],z[0]);
    }

    bool render(float yaw,float distance,float seconds) {
        const float view[8]={yaw,distance,float(width)/height,.34f,seconds,0,0,0};
        draw(island,count,view,true);
        if (!frames) {
            std::vector<u32> rgba(width*height);
            device.read(display,rgba.data(),u32(rgba.size()*4));
            // Opaque amber center of the HUD beacon, after composition with the scene.
            const u32 x=hudArea.x+hudArea.width*54/HudWidth;
            const u32 y=hudArea.y+hudArea.height*54/HudHeight;
            require((rgba[y*width+x]&0xffffff)==0x75cfff,"HUD not composited");
            std::vector<float> depths(width*height);
            device.read(depth,depths.data(),u32(depths.size()*4));
            auto covered=std::count_if(depths.begin(),depths.end(),[](float d){return d>0 && d<1;});
            require(covered>width*height/100 && covered<width*height*9/10,"empty or clipped geometry");
            __android_log_print(ANDROID_LOG_INFO,"NcmaWindow","HUD amber covered=%u",u32(covered));
        }
        if(!device.present(display)) return false;
        ++frames;
        if(frames==1 || frames==60 || frames%300==0)
            __android_log_print(ANDROID_LOG_INFO,"NcmaWindow",
                "PRESENT frame=%u yaw=%.3f distance=%.2f active=%.3f swaps=%u suboptimal=%u",
                frames,yaw,distance,seconds,creations,suboptimal);
        return true;
    }
};

void failure(const char* reason) {
    __android_log_print(ANDROID_LOG_ERROR,"NcmaWindow","FAIL %s",reason);
}
}

// This fixture ABI is linked only into the independently signed development test.
extern "C" __attribute__((visibility("default"))) void* ncma_scene_create_v1(
    ANativeWindow* window,const MeshVertex* vertices,u32 total,const u32* hud,u32 pixelCount) {
    try {
        require(window && vertices && total && total<=200000 && total%3==0 &&
                hud && pixelCount==HudWidth*HudHeight,"scene arguments");
        return new WindowScene(window,vertices,total,hud);
    } catch (const std::exception& e) { failure(e.what()); return nullptr; }
}

extern "C" __attribute__((visibility("default"))) int ncma_scene_render_v1(
    WindowScene* scene,float yaw,float distance,float seconds) {
    try {
        require(scene && std::isfinite(yaw) && distance>=10 && distance<=20 && std::isfinite(seconds),"camera");
        return scene->render(yaw,distance,seconds)?1:0;
    } catch (const std::exception& e) { failure(e.what()); return -1; }
}

extern "C" __attribute__((visibility("default"))) void ncma_scene_destroy_v1(WindowScene* scene) {
    delete scene;
    __android_log_print(ANDROID_LOG_INFO,"NcmaWindow","RELEASE");
}
