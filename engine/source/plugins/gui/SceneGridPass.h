#pragma once
#include <NcmaGuiDx11Shaders.h>
#include <algorithm>

// Scoped to a single editor Image command. No scene allocation, draw call,
// renderer readback, or application-owned device pointer crosses the GUI ABI.
class SceneGridPass {
    struct Constants {
        float projection[16];
        float eye[3], hasDepth;
        float viewport[4];
    };
    static_assert(sizeof(Constants)==96);
    Microsoft::WRL::ComPtr<ID3D11PixelShader> shader;
    Microsoft::WRL::ComPtr<ID3D11Buffer> constants;
    Microsoft::WRL::ComPtr<ID3D11Buffer> previousConstants;
    Microsoft::WRL::ComPtr<ID3D11ShaderResourceView> previousDepth;
    ID3D11ShaderResourceView* sceneDepth=nullptr;
    bool active=false;
public:
    // The existing GUI renderer borrow owns the immediate context.
    ID3D11DeviceContext* context=nullptr;
    bool Prepare(const NcmaGuiSceneGridV1& grid,const float* rect,ID3D11ShaderResourceView* depth) {
        if(!context)return false;
        if(!constants) {
            Microsoft::WRL::ComPtr<ID3D11Device> device;
            context->GetDevice(&device);
            D3D11_BUFFER_DESC desc{};
            desc.ByteWidth=sizeof(Constants);
            desc.BindFlags=D3D11_BIND_CONSTANT_BUFFER;
            if(FAILED(device->CreatePixelShader(NcmaGuiSceneGridBytecode,sizeof(NcmaGuiSceneGridBytecode),nullptr,&shader)) ||
               FAILED(device->CreateBuffer(&desc,nullptr,&constants)))return false;
        }
        Constants data{};
        std::copy_n(grid.view_projection,16,data.projection);
        std::copy_n(grid.camera_position,3,data.eye);
        std::copy_n(rect,4,data.viewport);
        data.hasDepth=depth?1.f:0.f;
        context->UpdateSubresource(constants.Get(),0,nullptr,&data,0,0);
        sceneDepth=depth;
        active=true;
        return true;
    }
    static void Bind(const ImDrawList*,const ImDrawCmd* cmd) {
        auto& grid=*static_cast<SceneGridPass*>(cmd->UserCallbackData);
        if(!grid.active)return;
        // ImGui's DX11 backend only backs up t0 and the vertex constant buffer.
        auto* dc=grid.context;
        dc->PSGetConstantBuffers(0,1,&grid.previousConstants);
        dc->PSGetShaderResources(1,1,&grid.previousDepth);
        auto* state=static_cast<ImGui_ImplDX11_RenderState*>(ImGui::GetPlatformIO().Renderer_RenderState);
        state->NextImageShader=grid.shader.Get();
        dc->PSSetConstantBuffers(0,1,grid.constants.GetAddressOf());
        dc->PSSetShaderResources(1,1,&grid.sceneDepth);
    }
    static void Unbind(const ImDrawList*,const ImDrawCmd* cmd) {
        auto& grid=*static_cast<SceneGridPass*>(cmd->UserCallbackData);
        if(!grid.active)return;
        grid.context->PSSetConstantBuffers(0,1,grid.previousConstants.GetAddressOf());
        grid.context->PSSetShaderResources(1,1,grid.previousDepth.GetAddressOf());
        grid.previousConstants.Reset();
        grid.previousDepth.Reset();
        // ImDrawCallback_ResetRenderState immediately restores the regular shader.
    }
    void EndFrame() { sceneDepth=nullptr;active=false; }
};
