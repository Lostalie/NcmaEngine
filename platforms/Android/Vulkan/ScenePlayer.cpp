#include "Context.h"
#include "Shaders.h"
#include <android/log.h>
#include <cmath>
#include <cstring>

using namespace Ncma::Portable;

namespace {
// A window receives only mesh bytes, material constants, copied transforms
// and the committed bone palette. No engine handles or gameplay callbacks.
struct View {
    float camera[16], sun[16], eye[4], direction[4], light[4];
};
struct MaterialDraw {
    float model[16], normal[16], base[4], emissive[4];
};
struct Draw { MaterialDraw values; u32 mesh, flags; };
struct Uniform { View view; MaterialDraw draw; };
static_assert(sizeof(View)==176 && sizeof(Draw)==168 && sizeof(Uniform)==336);

struct Mesh {
    BufferRef vertices, indices, skin;
    u32 count, verticesCount, bindings;
};
struct MobileRenderer {
    Messages messages;
    NcmaRendererDeviceV1 info{};
    Device device;
    ProgramRef geometry, cast, display, skin;
    ImageRef white, hdr, z, shadows, output;
    std::vector<Mesh> meshes;
    u32 frames{}, uploaded{}, jointCount{};
    static constexpr u32 ShadowSize=1024;
    static NcmaRendererDescriptionV1 description() {
        NcmaRendererDescriptionV1 d{};
        d.struct_size=sizeof(d);
        d.backend=NCMA_DEVICE_VULKAN;
        d.vsync=1;
        return d;
    }
    explicit MobileRenderer(ANativeWindow* window) : device(window,description(),info,messages) {
        const auto pixels=surfacePixels(window);
        require(pixels.width && pixels.height,"empty surface");
        const float scale=std::min({1.f,1600.f/pixels.width,900.f/pixels.height});
        const u32 width=std::max(1u,u32(pixels.width*scale)), height=std::max(1u,u32(pixels.height*scale));
        geometry=device.program(Kind::Geometry,Scene_vert,Scene_frag,true);
        cast=device.program(Kind::Shadow,Cast_vert,Cast_frag);
        display=device.program(Kind::Tone,Display_vert,Display_frag);
        skin=device.program(Kind::Skin,Skin_comp);
        const u32 pixel=0xffffffff;
        white=device.texture({1,1,Format::Rgba},&pixel);
        hdr=device.texture({width,height,Format::Hdr});
        z=device.texture({width,height,Format::Depth});
        shadows=device.texture({ShadowSize,ShadowSize,Format::Depth});
        output=device.texture({width,height,Format::Rgba});
        __android_log_print(ANDROID_LOG_INFO,"NcmaScene","VULKAN adapter=%s surface=%ux%u render=%ux%u",
            info.adapter,pixels.width,pixels.height,width,height);
    }
    void upload(u32 slot,const uint8_t* source,u32 bytes,const u32* indices,u32 total,u32 bindings) {
        if(slot==0) {
            meshes.clear();
            uploaded=jointCount=0;
        }
        const u32 stride=bindings?80:48;
        require(slot==meshes.size() && slot<512 && source && bytes && bytes<=32*MiB && bytes%stride==0 &&
                indices && total && total%3==0 && total<=6*1024*1024 && bindings<=1024 &&
                (!bindings || !jointCount),"mesh contract");
        const u32 count=bytes/stride;
        const u32 size=bytes+total*4+(bindings?count*48:0);
        require(size<=64*MiB-uploaded,"mesh memory budget");
        for(u32 i=0;i<total;++i) require(indices[i]<count,"mesh index");
        Mesh mesh{};
        if(bindings) {
            for(u32 i=0;i<count;++i) {
                u32 ids[4];
                std::memcpy(ids,source+i*stride+48,16);
                for(auto id:ids) require(id<bindings,"skin joint index");
            }
            mesh.skin=device.buffer(Usage::SkinInput,bytes,source);
            mesh.vertices=device.buffer(Usage::SkinOutput,count*48);
            jointCount=bindings;
        } else mesh.vertices=device.buffer(Usage::Vertex,bytes,source);
        mesh.indices=device.buffer(Usage::Index,total*4,indices);
        mesh.count=total;
        mesh.verticesCount=count;
        mesh.bindings=bindings;
        meshes.push_back(std::move(mesh));
        uploaded+=size;
        __android_log_print(ANDROID_LOG_INFO,"NcmaScene","MESH slot=%u vertices=%u indices=%u bindings=%u",slot,count,total,bindings);
    }
    bool render(View view,std::span<const Draw> draws,std::span<const NcmaSkinPaletteV5> bones) {
        require(bones.size()==jointCount,"palette count");
        for(auto& draw:draws) require(draw.mesh<meshes.size() && (draw.flags&~7u)==0,"draw reference");
        if(jointCount) {
            device.palette(bones);
            for(auto& m:meshes) if(m.skin) device.dispatch(skin,m.skin,m.vertices,m.verticesCount,0);
        }
        const float clear[4]{};
        const bool shadowed=view.eye[3]!=0;
        view.eye[3]=shadowed ? 1.f/ShadowSize : 0;
        auto submit=[&](u32 flag) {
            const bool depth=flag==2;
            Uniform constants{view,{}};
            Call call{};
            call.program=depth?cast:geometry;
            call.constants=&constants;
            call.byteCount=sizeof(constants);
            call.images.fill(white);
            if(!depth) call.images[6]=shadows;
            for(auto& d:draws) if(d.flags&flag) {
                const auto& mesh=meshes[d.mesh];
                call.vertices=mesh.vertices;
                call.indices=mesh.indices;
                call.count=mesh.count;
                constants.draw=d.values;
                constants.view.direction[3]=(d.flags&4)?view.direction[3]:0.f;
                device.draw(call);
            }
        };
        device.pass({},shadows,clear);
        if(shadowed) submit(2);
        device.endPass();
        device.pass(hdr,z,clear);
        submit(1);
        device.endPass();
        Call resolve{};
        resolve.program=display;
        resolve.constants=clear;
        resolve.byteCount=sizeof(clear);
        resolve.images[0]=hdr;
        device.pass(output,{},clear);
        device.draw(resolve);
        device.endPass();
        if(!device.present(output)) return false;
        ++frames;
        if(frames==1 || frames==60 || frames%600==0)
            __android_log_print(ANDROID_LOG_INFO,"NcmaScene","PRESENT frame=%u meshes=%u draws=%u joints=%u shadow=%d",
                frames,u32(meshes.size()),u32(draws.size()),jointCount,int(shadowed));
        return true;
    }
};
void failure(const char* reason) {
    __android_log_print(ANDROID_LOG_ERROR,"NcmaScene","FAIL %s",reason);
}
}

#define NCMA_ANDROID_API extern "C" __attribute__((visibility("default")))
NCMA_ANDROID_API MobileRenderer* ncma_mobile_window_v1(ANativeWindow* window) {
    try {
        require(window!=nullptr,"window");
        return new MobileRenderer(window);
    } catch(const std::exception& e) { failure(e.what()); return nullptr; }
}
NCMA_ANDROID_API int ncma_mobile_mesh_v1(MobileRenderer* scene,u32 slot,const uint8_t* source,u32 bytes,
        const u32* indices,u32 total,u32 bindings) {
    try {
        require(scene!=nullptr,"scene");
        scene->upload(slot,source,bytes,indices,total,bindings);
        return 1;
    } catch(const std::exception& e) { failure(e.what()); return 0; }
}
NCMA_ANDROID_API int ncma_mobile_draw_v1(MobileRenderer* scene,const View* view,const Draw* items,u32 total,
        const NcmaSkinPaletteV5* bones,u32 joints) {
    try {
        // A valid camera may cull every object. Still clear, tone map and present
        // this frame so the previous image cannot remain underneath the HUD.
        require(scene && view && items && total<=1024 && joints<=1024 && (!joints||bones),"frame");
        return scene->render(*view,{items,total},{bones,joints})?1:0;
    } catch(const std::exception& e) { failure(e.what()); return -1; }
}
NCMA_ANDROID_API void ncma_mobile_close_v1(MobileRenderer* scene) {
    delete scene;
    __android_log_print(ANDROID_LOG_INFO,"NcmaScene","RELEASE");
}
