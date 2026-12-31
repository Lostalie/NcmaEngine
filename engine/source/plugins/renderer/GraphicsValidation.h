#pragma once
#include "../contracts/NcmaEnvironmentGpu.h"
#include "../contracts/NcmaPostProcess.h"
#include <array>
#include <cmath>
#include <numbers>
#include <vector>

namespace NcmaEngine::Rendering {
// Shared validation before GPU publication. All backends enforce the same float layout,
// linear color space, single-writer dependencies, and bounded target closure.
struct EnvironmentLayout {
    static bool Describe(const NcmaEnvironmentGpuDescriptionV1& d) noexcept {
        auto power=[](uint32_t n,uint32_t high){return n>=2&&n<=high&&(n&(n-1))==0;};
        if(d.struct_size!=40||d.version!=1||d.reserved||!power(d.cube_size,64)||
            !power(d.irradiance_size,16)||!power(d.lut_size,64))return false;
        uint32_t levels=0,count=6*d.irradiance_size*d.irradiance_size*4+d.lut_size*d.lut_size*2;
        for(uint32_t size=d.cube_size;size;size/=2){levels++;count+=6*size*size*4;}
        return d.levels==levels&&d.float_count==count;
    }
    static bool ValidValues(const NcmaEnvironmentGpuDescriptionV1& d,const std::vector<float>& values) noexcept {
        if(!Describe(d)||values.size()!=d.float_count)return false;
        const uint32_t diffuse=6*d.irradiance_size*d.irradiance_size*4,end=d.float_count-d.lut_size*d.lut_size*2;
        for(uint32_t i=0;i<d.float_count;i++){
            const float v=values[i],high=i<diffuse?65504*std::numbers::pi_v<float>:i<end?65504:2;
            if(!std::isfinite(v)||v<0||v>high||(v==0&&std::signbit(v))||(i<end&&i%4==3&&v!=1))return false;
        }
        return true;
    }
};
namespace Effects {
inline constexpr uint64_t Budget=128ull*1024*1024;
inline bool Graph(const NcmaPostDescriptionV1& d,uint64_t& bytes){
    if(!d.width||!d.height||d.width>4096||d.height>4096||!d.target_count||d.target_count>32||!d.pass_count||d.pass_count>32||!d.targets||!d.passes||!d.output||d.output>d.target_count)return false;
    bytes=16;for(uint32_t i=0;i<d.target_count;i++){const auto& t=d.targets[i];if(!t.width||!t.height||t.width>4096||t.height>4096||t.format!=1||t.color_space!=1)return false;bytes+=static_cast<uint64_t>(t.width)*t.height*8;}
    if(bytes>Budget||d.targets[d.output-1].width!=d.width||d.targets[d.output-1].height!=d.height)return false;
    std::array<bool,33> ready{},used{};ready[0]=true;
    for(uint32_t i=0;i<d.pass_count;i++){const auto& p=d.passes[i];
        if(p.program>=d.program_count||p.input0>d.target_count||!ready[p.input0]||!p.output||p.output>d.target_count||ready[p.output]||p.input0==p.output)return false;
        if(d.programs[p.program].inputs==1?p.input1!=UINT32_MAX:p.input1>d.target_count||!ready[p.input1]||p.input1==p.output)return false;
        for(float x:p.parameters)if(!std::isfinite(x)||std::abs(x)>65504)return false;ready[p.output]=true;
    }
    if(d.passes[d.pass_count-1].output!=d.output)return false;used[d.output]=true;
    for(uint32_t i=d.pass_count;i>0;i--){const auto& p=d.passes[i-1];if(!used[p.output])return false;used[p.input0]=true;if(p.input1!=UINT32_MAX)used[p.input1]=true;}
    for(uint32_t i=1;i<=d.target_count;i++)if(!ready[i]||!used[i])return false;return true;
}
}
}
