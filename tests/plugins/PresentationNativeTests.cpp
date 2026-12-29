// White-box native adapter test; no test callback/function is exported in production.
#include <imgui.h>
#include <imgui_internal.h>
#include <iostream>
// Compile the same backend with a compile-time-only failure seam. The production
// static library evaluates the real HRESULT expressions without these globals.
#include <d3d11.h>
#include <d3dcompiler.h>
static int preparationFailStep = 0;
static unsigned preparationStepCalls[16]{};
// The old shader pair is a test-only oracle, never a product compatibility path.
static ID3D11PixelShader* referenceGuiImage = nullptr;
static ID3D11PixelShader* referenceGuiFont = nullptr;
static void DrawGuiReferenceOrCurrent(ID3D11DeviceContext* dc, UINT count, UINT index, INT vertex, bool alpha)
{
    if (referenceGuiImage) {
        dc->PSSetShader(alpha ? referenceGuiFont : referenceGuiImage, nullptr, 0);
        dc->DrawIndexed(count, index, vertex);
    } else {
        dc->DrawIndexedInstanced(count, 1, index, vertex, alpha ? 1 : 0);
    }
}
#define NCMA_IMGUI_DX11_RESULT(step, expression) (++preparationStepCalls[step], preparationFailStep == (step) ? E_FAIL : (expression))
#define NCMA_IMGUI_DX11_DRAW_INDEXED(context, count, index, vertex, alpha) DrawGuiReferenceOrCurrent(context, count, index, vertex, alpha)
#include "../../engine/sdk/imgui/backends/imgui_impl_dx11.cpp"
#undef NCMA_IMGUI_DX11_RESULT
#undef NCMA_IMGUI_DX11_DRAW_INDEXED
ImVec2 recordedButtonMin, recordedButtonMax;
namespace ImGui {
bool RecordedButton(const char* label, const ImVec2& size = {}) {
    bool clicked = Button(label,size); recordedButtonMin = GetItemRectMin(); recordedButtonMax = GetItemRectMax(); return clicked;
}
bool RecordedDragScalar(const char* label,ImGuiDataType type,void* data,float speed,const void* low,const void* high,
    const char* format,ImGuiSliderFlags flags) {
    bool changed=DragScalar(label,type,data,speed,low,high,format,flags);
    recordedButtonMin=GetItemRectMin();recordedButtonMax=GetItemRectMax();
    return changed;
}
bool RecordedInputText(const char* label, char* text, size_t length, ImGuiInputTextFlags flags=0) {
    bool changed = InputText(label, text, length, flags); recordedButtonMin = GetItemRectMin(); recordedButtonMax = GetItemRectMax(); return changed;
}
bool RecordedInputTextWithHint(const char* label,const char* hint,char* text,size_t length,ImGuiInputTextFlags flags,ImGuiInputTextCallback callback) {
    bool changed=InputTextWithHint(label,hint,text,length,flags,callback);
    recordedButtonMin=GetItemRectMin();recordedButtonMax=GetItemRectMax();return changed;
}
}
#define Button RecordedButton
#define DragScalar RecordedDragScalar
#define InputText RecordedInputText
#define InputTextWithHint RecordedInputTextWithHint
#include "../../engine/source/plugins/gui/GuiPlugin.cpp"
#undef Button
#undef DragScalar
#undef InputText
#undef InputTextWithHint
#define GLFW_INCLUDE_NONE
#define GLFW_EXPOSE_NATIVE_WIN32
#include <GLFW/glfw3.h>
#include <GLFW/glfw3native.h>
#include <windows.h>
#include <cassert>
#include <stdexcept>
#undef assert
#define assert(expression) do { if (!(expression)) throw std::runtime_error(#expression); } while (false)
#include <iostream>
#include "PlatformPrecisionWaitTests.inl"
#include "GuiDevicePreparationTests.inl"
#include "GuiSecretInputTests.inl"
int main(int argc, char** argv)
{
    try {
    assert(argc == 3);
    HMODULE platformLibrary = LoadLibraryExA(argv[1], nullptr, LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32);
    assert(platformLibrary);
    auto getPlatform = reinterpret_cast<NcmaGetApiV1>(GetProcAddress(platformLibrary, "ncma_plugin_get_api"));
    assert(getPlatform);
    NcmaErrorV1 error{}; NcmaPlatformApiV1 api{};
    NcmaGuiApiV1 guiApi{};
    assert(ncma_plugin_get_api(1, 0, &guiApi, sizeof(guiApi), &error) == NCMA_OK && guiApi.module.minor == 3);
    assert(ncma_plugin_get_api(1, 1, &guiApi, sizeof(guiApi), &error) == NCMA_OK);
    assert(ncma_plugin_get_api(1, 2, &guiApi, sizeof(guiApi), &error) == NCMA_OK);
    assert(ncma_plugin_get_api(1, 3, &guiApi, sizeof(guiApi), &error) == NCMA_OK);
    NcmaGuiApiV1_4 toolbarApi{};
    assert(ncma_plugin_get_api(1,4,&toolbarApi,sizeof(toolbarApi),&error)==NCMA_OK&&toolbarApi.base.module.minor==4);
    assert(ncma_plugin_get_api(1,4,&guiApi,sizeof(guiApi),&error)==NCMA_BUFFER_TOO_SMALL);
    assert(ncma_plugin_get_api(1,5,&toolbarApi,sizeof(toolbarApi),&error)==NCMA_OK&&toolbarApi.base.module.minor==5);
    assert(ncma_plugin_get_api(1,6,&toolbarApi,sizeof(toolbarApi),&error)==NCMA_OK&&toolbarApi.base.module.minor==6);
    assert(ncma_plugin_get_api(1,7,&toolbarApi,sizeof(toolbarApi),&error)==NCMA_OK&&toolbarApi.base.module.minor==7);
    assert(ncma_plugin_get_api(1,8,&toolbarApi,sizeof(toolbarApi),&error)==NCMA_BUFFER_TOO_SMALL);
    NcmaGuiApiV1_8 secretApi{};
    assert(ncma_plugin_get_api(1,8,&secretApi,sizeof(secretApi),&error)==NCMA_OK&&secretApi.base.base.module.minor==8&&secretApi.take_secret&&secretApi.clear_secret);
    assert(ncma_plugin_get_api(1,9,&secretApi,sizeof(secretApi),&error)==NCMA_BUFFER_TOO_SMALL);
    NcmaGuiApiV1_9 gridApi{};
    assert(ncma_plugin_get_api(1,9,&gridApi,sizeof(gridApi),&error)==NCMA_OK);
    assert(gridApi.base.base.base.module.minor==9 && gridApi.base.take_secret && gridApi.base.clear_secret && gridApi.render_scene_grid);
    assert(ncma_plugin_get_api(1,10,&gridApi,sizeof(gridApi),&error)==NCMA_ABI_MISMATCH);
    assert(getPlatform(1, 0, &api, sizeof(api), &error) == NCMA_OK);
    uint64_t platform = 0, w = 0;
    assert(api.module.initialize(nullptr, 0, &platform, &error) == NCMA_OK);
    TestPrecisionWait(getPlatform,api,platform);
    const std::string title = "Native adapter fixture";
    NcmaWindowDescriptionV1 description{sizeof(description), 640, 480, 0,
        reinterpret_cast<const uint8_t*>(title.data()), static_cast<uint32_t>(title.size()), 0};
    assert(api.create_window(platform, &description, &w, &error) == NCMA_OK);
    GLFWwindow* pointer = nullptr;
    assert(ncma_platform_borrow_window_v1(platform, w, &pointer, &error) == NCMA_OK);
    assert(api.destroy_window(platform, w, &error) == NCMA_BUSY);
    std::array<NcmaInputEventV1, 4096> events{}; uint32_t count = 0; NcmaWindowStateV1 state{};
    assert(api.poll_events(platform, w, events.data(), 4096, &count, &state, &error) == NCMA_OK);
    auto key = glfwSetKeyCallback(pointer, nullptr); glfwSetKeyCallback(pointer, key);
    auto text = glfwSetCharCallback(pointer, nullptr); glfwSetCharCallback(pointer, text);
    auto focus = glfwSetWindowFocusCallback(pointer, nullptr); glfwSetWindowFocusCallback(pointer, focus);
    assert(key && text && focus);
    key(pointer, GLFW_KEY_A, 0, GLFW_PRESS, 0); key(pointer, GLFW_KEY_A, 0, GLFW_RELEASE, 0); text(pointer, 0x4E2D);
    assert(api.poll_events(platform, w, events.data(), 1, &count, &state, &error) == NCMA_BUFFER_TOO_SMALL);
    assert(api.poll_events(platform, w, events.data(), 4096, &count, &state, &error) == NCMA_OK);
    assert(count >= 3 && events[0].kind == NCMA_KEY && events[0].action == GLFW_PRESS &&
        events[1].action == GLFW_RELEASE && events[2].codepoint == 0x4E2D);
    for (uint32_t i = 1; i < count; i++) assert(events[i].sequence > events[i - 1].sequence);
    for (int i = 0; i < 10000; i++) key(pointer, GLFW_KEY_B, 0, GLFW_PRESS, 0);
    assert(api.poll_events(platform, w, events.data(), 4096, &count, &state, &error) == NCMA_OK && !count && state.overflow == 1);
    focus(pointer, 0); focus(pointer, 1);
    assert(api.poll_events(platform, w, events.data(), 4096, &count, &state, &error) == NCMA_OK && state.input_reset == 1);
    assert(api.poll_events(platform, w, events.data(), 4096, &count, &state, &error) == NCMA_OK && state.input_reset == 0 && state.overflow == 0);
    assert(api.set_icon(platform, w, reinterpret_cast<const uint8_t*>(argv[2]), static_cast<uint32_t>(std::strlen(argv[2])), &error) == NCMA_OK);
    HWND hwnd = glfwGetWin32Window(pointer);
    assert(SendMessageW(hwnd, WM_GETICON, ICON_SMALL, 0) && SendMessageW(hwnd, WM_GETICON, ICON_BIG, 0));
    assert(ncma_platform_release_window_v1(platform, w, &error) == NCMA_OK);
    std::cout << "PASS native callback queue: 10000 events, bounded overflow/refocus, icon resources\n";

    uint64_t gm = 0, g = 0; assert(Initialize(nullptr, 0, &gm, &error) == NCMA_OK);
    NcmaGuiDescriptionV1 gd{sizeof(gd), 0, platform, w, nullptr, 0, 18, nullptr, 0, 0};
    assert(Create(gm, &gd, &g, &error) == NCMA_OK);
    state.struct_size = sizeof(state); state.focused = 1; state.input_reset = 0; state.overflow = 0;
    const std::string labels = "PanelExecute";
    std::array<NcmaGuiItemV1, 3> items{};
    items[0].kind = NCMA_GUI_PANEL_BEGIN; items[0].enabled = 1; items[0].widget_high = 1; items[0].widget_low = 1;
    items[0].label_length = 5; items[0].rect[2] = 300; items[0].rect[3] = 200;
    items[1].kind = NCMA_GUI_BUTTON; items[1].enabled = 1; items[1].widget_high = 1; items[1].widget_low = 2;
    items[1].label_offset = 5; items[1].label_length = 7; items[2].kind = NCMA_GUI_PANEL_END;
    NcmaGuiFrameV1 frame{sizeof(frame), 3, static_cast<uint32_t>(labels.size()), 0, 1, 1, 1, 0};
    NcmaGuiCaptureV1 capture{}; NcmaGuiStatsV1 stats{};
    std::array<NcmaGuiEventV1, 256> guiEvents{}; std::array<uint8_t, 65536> outputText{};
    auto draw = [&]() {
        assert(Draw(gm, g, &frame, items.data(), reinterpret_cast<const uint8_t*>(labels.data()),
            guiEvents.data(), 256, &count, outputText.data(), 65536, &stats, &error) == NCMA_OK);
        assert(stats.vertices && stats.indices);
        frame.frame++;
    };
    assert(Begin(gm, g, &state, 0, &capture, &error) == NCMA_OK && capture.keyboard && capture.mouse);
    assert(Draw(gm, g, &frame, items.data(), reinterpret_cast<const uint8_t*>(labels.data()), guiEvents.data(), 1, &count,
        outputText.data(), 65536, &stats, &error) == NCMA_BUFFER_TOO_SMALL);
    draw();
    auto& io = ImGui::GetIO();
    io.AddMousePosEvent((recordedButtonMin.x + recordedButtonMax.x) / 2, (recordedButtonMin.y + recordedButtonMax.y) / 2);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    io.AddMouseButtonEvent(0, true);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK && capture.mouse);
    draw();
    io.AddMouseButtonEvent(0, false);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK);
    draw();
    assert(count == 1 && guiEvents[0].phase == 3 && guiEvents[0].widget_low == 2 &&
        guiEvents[0].document_generation == 1 && guiEvents[0].view_generation == 1);
    std::cout << "PASS GUI synthetic button intent + current-frame mouse capture\n";
    items[1].kind = NCMA_GUI_TEXT; frame.view_generation = 2;
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    io.AddMousePosEvent((recordedButtonMin.x + recordedButtonMax.x) / 2, (recordedButtonMin.y + recordedButtonMax.y) / 2);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    io.AddMouseButtonEvent(0, true);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    io.AddMouseButtonEvent(0, false);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    io.AddInputCharacter(0x4E2D);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK && capture.keyboard); draw();
    bool changedText = false;
    for (uint32_t i = 0; i < count; i++) if (guiEvents[i].phase == 2 && guiEvents[i].text_length == 3)
        changedText = std::memcmp(outputText.data() + guiEvents[i].text_offset, "\xE4\xB8\xAD", 3) == 0;
    assert(changedText);
    io.AddMousePosEvent(270, 170); io.AddMouseButtonEvent(0, true);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    bool committedText = false;
    for (uint32_t i = 0; i < count; i++) if (guiEvents[i].phase == 3 && guiEvents[i].text_length == 3)
        committedText = std::memcmp(outputText.data() + guiEvents[i].text_offset, "\xE4\xB8\xAD", 3) == 0;
    assert(committedText);
    io.AddMouseButtonEvent(0, false);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK); draw();
    io.AddKeyEvent(ImGuiKey_Escape, true);
    assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK && capture.cancel_interaction); draw();
    assert(count == 0);
    io.AddKeyEvent(ImGuiKey_Escape, false);
    std::cout << "PASS GUI synthetic UTF-8 change/commit retains draft, Escape cancels without intents\n";
    for (float scale : {1.0f, 1.5f, 2.0f}) {
        state.scale_x = scale; state.scale_y = scale;
        state.framebuffer_width = static_cast<uint32_t>(state.width * scale);
        state.framebuffer_height = static_cast<uint32_t>(state.height * scale);
        assert(Begin(gm, g, &state, 1.0 / 60, &capture, &error) == NCMA_OK);
        assert(std::abs(io.FontGlobalScale - 1 / scale) < 0.001f);
        draw();
    }
    // At 2x framebuffer scale the pointer remains in logical pixels. Exercise
    // the rendered bounds of the last field, not a synthetic presenter event.
    {
        std::array<NcmaGuiItemV1,6> fields{};
        const std::string names="PanelXYZPosition";
        fields[0]=items[0];fields[1].kind=NCMA_GUI_THEME;fields[1].value=3;
        fields[1].widget_high=2;fields[1].widget_low=1;fields[1].enabled=1;
        for (uint32_t i=0;i<3;++i) {
            auto& field=fields[2+i];field.kind=NCMA_GUI_NUMBER;field.enabled=1;
            field.widget_high=2;field.widget_low=100+i;field.minimum=-100;field.maximum=100;
            field.label_offset=5+i;field.label_length=1;field.text_offset=8;field.text_length=8;
        }
        fields[5].kind=NCMA_GUI_PANEL_END;
        frame.item_count=6;frame.text_bytes=static_cast<uint32_t>(names.size());frame.view_generation++;
        auto drawFields=[&]{
            assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
            assert(Draw(gm,g,&frame,fields.data(),reinterpret_cast<const uint8_t*>(names.data()),guiEvents.data(),256,
                &count,outputText.data(),65536,&stats,&error)==NCMA_OK);
            frame.frame++;
            for (uint32_t k=0;k<count;++k) assert(guiEvents[k].widget_low==102 && guiEvents[k].kind==NCMA_GUI_NUMBER);
        };
        drawFields();drawFields();
        const float x=(recordedButtonMin.x+recordedButtonMax.x)*.5f, y=(recordedButtonMin.y+recordedButtonMax.y)*.5f;
        assert(x>180 && x<300 && y<160);
        io.AddMousePosEvent(x,y);drawFields();
        io.AddMouseButtonEvent(0,true);drawFields();
        assert(count==1 && guiEvents[0].phase==1);
        io.AddMousePosEvent(x+16,y);drawFields();
        assert(count==1 && guiEvents[0].phase==2 && guiEvents[0].value>0);
        const double edited=guiEvents[0].value;
        io.AddMouseButtonEvent(0,false);drawFields();
        assert(count==1 && guiEvents[0].phase==3 && guiEvents[0].value==edited);
        drawFields();assert(count==0);
        std::cout<<"PASS workspace vector drag at 2x: one active axis, one commit\n";
    }
    // Use the actual title-bar hit area at 2x, including the narrow icon-only form.
    // A click on the title next to it must not toggle the scene grid.
    {
        const auto original=items;
        items[0].minimum=items[0].maximum=static_cast<int>(NcmaWorkspace::Visual::Viewport);
        items[1].kind=NCMA_GUI_BUTTON;
        items[1].widget_high=15;items[1].widget_low=6;
        frame.item_count=3;frame.text_bytes=static_cast<uint32_t>(labels.size());frame.view_generation++;
        auto tick=[&]{assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);draw();};
        for (float width : {300.f,170.f}) {
            items[0].rect[2]=width;
            items[1].minimum=items[1].maximum=static_cast<int>(width>=224?NcmaWorkspace::Visual::GridOn:NcmaWorkspace::Visual::GridOff);
            tick();tick();
            io.AddMousePosEvent(width-22,16);tick();
            io.AddMouseButtonEvent(0,true);tick();assert(count==0);
            io.AddMouseButtonEvent(0,false);tick();
            assert(count==1 && guiEvents[0].widget_high==15 && guiEvents[0].widget_low==6 && guiEvents[0].phase==3);
            io.AddMousePosEvent(40,16);tick();
            io.AddMouseButtonEvent(0,true);tick();io.AddMouseButtonEvent(0,false);tick();assert(count==0);
        }
        items=original;
        std::cout<<"PASS scene grid button in full and compact headers at 2x\n";
    }
    // Hold the mouse across frames. A floating window must not steal the
    // toolbar's active ID between mouse-down and the release that commits it.
    {
        std::array<NcmaGuiItemV1,6> menu{};
        auto& bar=menu[0];bar.kind=NCMA_GUI_TOOLBAR_BEGIN;bar.widget_high=23;bar.widget_low=1;
        bar.enabled=1;bar.rect[2]=300;bar.rect[3]=48;
        for (int i=1;i<=2;++i) {
            auto& button=menu[i];button.kind=NCMA_GUI_MENU_BUTTON;button.enabled=1;
            button.widget_high=24;button.widget_low=9+i;button.label_length=5;
            button.rect[0]=8.f+52.f*(i-1);button.rect[1]=7;button.rect[2]=48;button.rect[3]=34;
            button.minimum=i==1?2:0;button.maximum=2;
        }
        menu[3].kind=NCMA_GUI_TOOLBAR_END;
        auto& popup=menu[4];popup=items[0];popup.widget_low=91;popup.value=2;
        popup.rect[1]=48;popup.rect[3]=140;
        menu[5].kind=NCMA_GUI_PANEL_END;
        frame.item_count=static_cast<uint32_t>(menu.size());frame.view_generation++;
        auto tick=[&]{
            assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
            assert(Draw(gm,g,&frame,menu.data(),reinterpret_cast<const uint8_t*>(labels.data()),
                guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK);
            frame.frame++;
        };
        auto click=[&](float x,uint64_t expected) {
            io.AddMousePosEvent(x,22);tick();tick();
            io.AddMouseButtonEvent(0,true);tick();tick();assert(count==0);
            io.AddMouseButtonEvent(0,false);tick();
            if (expected) assert(count==1 && guiEvents[0].widget_high==24 && guiEvents[0].widget_low==expected && guiEvents[0].phase==3);
            else assert(count==0);
        };
        popup.minimum=popup.maximum=static_cast<int>(NcmaWorkspace::Visual::Popover);
        click(32,10);click(84,11);
        io.AddMousePosEvent(32,22);tick();io.AddMouseButtonEvent(0,true);tick();
        io.AddMousePosEvent(84,22);tick();io.AddMouseButtonEvent(0,false);tick();assert(count==0);
        std::cout<<"PASS held clicks to close and switch a floating menu at 2x\n";
        popup.minimum=popup.maximum=static_cast<int>(NcmaWorkspace::Visual::Dialog);
        click(32,0);
        bar.value=1;
        click(32,10);click(84,0);
        std::cout<<"PASS menu bar isolation with protected and dismissible dialogs at 2x\n";
    }
    // One-shot focus must work without clicking, replace the old UTF-8 field,
    // and relinquish the keyboard on Enter. Run at the actual 2x DPI.
    for (auto hint : {NcmaWorkspace::Visual::FocusText,NcmaWorkspace::Visual::FocusSearch}) {
        frame.item_count=3;frame.text_bytes=static_cast<uint32_t>(labels.size());frame.view_generation++;
        items[1].text_offset=0;items[1].text_length=5;
        auto tick=[&]{assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);draw();};
        tick();
        items[1].minimum=items[1].maximum=static_cast<int>(hint);
        tick();
        uint32_t activations=count==1 && guiEvents[0].phase==1 ? 1u : 0u;
        items[1].minimum=items[1].maximum=hint==NcmaWorkspace::Visual::FocusSearch?10:0;
        tick();if(count==1 && guiEvents[0].phase==1) activations++;
        assert(activations==1);
        io.AddInputCharacter(0x4E2D);tick();
        assert(capture.keyboard && count==1 && guiEvents[0].phase==2 && guiEvents[0].text_length==3);
        assert(std::memcmp(outputText.data()+guiEvents[0].text_offset,"\xE4\xB8\xAD",3)==0);
        io.AddKeyEvent(ImGuiKey_Enter,true);tick();
        assert(count==1 && guiEvents[0].phase==3 && guiEvents[0].text_length==3);
        io.AddKeyEvent(ImGuiKey_Enter,false);tick();tick();
        assert(!capture.keyboard && count==0);
    }
    std::cout<<"PASS workspace keyboard focus, select all, UTF-8 replacement and Enter at 2x\n";
    // Copying a displayed review UUID must not populate an approval field,
    // publish a GUI command or touch the user's OS clipboard.
    {
        auto& platformIO=ImGui::GetPlatformIO();
        const auto oldSet=platformIO.Platform_SetClipboardTextFn;
        auto* oldClipboard=platformIO.Platform_ClipboardUserData;
        std::string copied;
        platformIO.Platform_ClipboardUserData=&copied;
        platformIO.Platform_SetClipboardTextFn=[](ImGuiContext* context,const char* value){
            *static_cast<std::string*>(context->PlatformIO.Platform_ClipboardUserData)=value;
        };
        const std::string uuid="61766476-d120-4a30-9855-9ec49a85acc9", packet="Panel"+uuid;
        auto fields=items;
        fields[1].kind=NCMA_GUI_LABEL;fields[1].widget_low=3;
        fields[1].label_length=static_cast<uint32_t>(uuid.size());
        fields[1].text_length=0;fields[1].minimum=fields[1].maximum=static_cast<int>(NcmaWorkspace::Visual::Identifier);
        frame.text_bytes=static_cast<uint32_t>(packet.size());frame.view_generation++;
        auto tick=[&]{
            assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
            assert(Draw(gm,g,&frame,fields.data(),reinterpret_cast<const uint8_t*>(packet.data()),guiEvents.data(),256,
                &count,outputText.data(),65536,&stats,&error)==NCMA_OK && count==0);
            frame.frame++;
        };
        tick();tick();
        io.AddMousePosEvent((recordedButtonMin.x+recordedButtonMax.x)*.5f,(recordedButtonMin.y+recordedButtonMax.y)*.5f);tick();
        io.AddMouseButtonEvent(0,true);tick();io.AddMouseButtonEvent(0,false);tick();
        io.AddKeyEvent(ImGuiMod_Ctrl,true);io.AddKeyEvent(ImGuiKey_C,true);tick();
        assert(copied==uuid);
        io.AddKeyEvent(ImGuiKey_C,false);io.AddKeyEvent(ImGuiMod_Ctrl,false);tick();
        io.AddKeyEvent(ImGuiKey_Escape,true);tick();io.AddKeyEvent(ImGuiKey_Escape,false);tick();
        platformIO.Platform_SetClipboardTextFn=oldSet;platformIO.Platform_ClipboardUserData=oldClipboard;
        std::cout<<"PASS read-only workspace UUID copies in full through isolated clipboard with no GUI events\n";
    }
    // ABI 1.2 display-only copied canvas: validate complete batch BEFORE touching ImGui.
    std::array<NcmaGuiItemV1,6> canvas{};
    canvas[0]=items[0];canvas[1].kind=NCMA_GUI_THEME;canvas[1].value=1;
    canvas[2].kind=NCMA_GUI_CANVAS_BEGIN;canvas[2].rect[3]=100;
    canvas[3].kind=NCMA_GUI_CANVAS_LINES;canvas[3].value=4294967295.0;canvas[3].minimum=canvas[3].maximum=1;
    canvas[3].text_offset=5;
    canvas[4].kind=NCMA_GUI_CANVAS_END;canvas[5].kind=NCMA_GUI_PANEL_END;
    for(std::size_t i=1;i<5;i++) {canvas[i].widget_high=2;canvas[i].widget_low=i;canvas[i].enabled=1;}
    frame.item_count=6;frame.view_generation++;
    assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
    std::string payload="Panelnan 0 1 1 ";frame.text_bytes=static_cast<uint32_t>(payload.size());canvas[3].text_length=frame.text_bytes-5;
    assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_INVALID_ARGUMENT);
    payload="Panel0.1 0.2 0.8 0.9 ";frame.text_bytes=static_cast<uint32_t>(payload.size());canvas[3].text_length=frame.text_bytes-5;
    assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK);
    assert(count==0 && stats.vertices>0 && ImGui::GetStyle().Colors[ImGuiCol_WindowBg].x>.5f);
    const LONG_PTR originalStyle=GetWindowLongPtrW(hwnd,GWL_STYLE);
    canvas[1].value=3;frame.frame++;
    assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
    assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK);
    HIGHCONTRASTW contrast{};contrast.cbSize=sizeof(contrast);
    assert(SystemParametersInfoW(SPI_GETHIGHCONTRAST,sizeof(contrast),&contrast,0));
    const bool highContrast=(contrast.dwFlags&HCF_HIGHCONTRASTON)!=0;
    if(gui->chromeMask&1){BOOL dark=FALSE;assert(SUCCEEDED(DwmGetWindowAttribute(hwnd,DWMWA_USE_IMMERSIVE_DARK_MODE,&dark,sizeof(dark)))&&dark==(highContrast?FALSE:TRUE));}
    for(const auto check:std::array<std::pair<uint32_t,COLORREF>,3>{{{2,RGB(9,19,31)},{4,RGB(223,233,243)},{8,RGB(43,67,90)}}}) {
        if(!(gui->chromeMask&check.first))continue;
        const DWORD attribute=check.first==2?DWMWA_CAPTION_COLOR:check.first==4?DWMWA_TEXT_COLOR:DWMWA_BORDER_COLOR;
        COLORREF actual=0;assert(SUCCEEDED(DwmGetWindowAttribute(hwnd,attribute,&actual,sizeof(actual))));
        assert(actual==(highContrast?DWMWA_COLOR_DEFAULT:check.second));
    }
    assert(GetWindowLongPtrW(hwnd,GWL_STYLE)==originalStyle);
    wchar_t windowTitle[64]{};assert(GetWindowTextW(hwnd,windowTitle,64)>0&&std::wstring(windowTitle)==L"Native adapter fixture");
    assert(SendMessageW(hwnd,WM_GETICON,ICON_SMALL,0)&&SendMessageW(hwnd,WM_GETICON,ICON_BIG,0));
    std::cout<<"PASS native chrome DWM readback mask="<<gui->chromeMask<<"; native decorations/icon retained; highContrast="<<highContrast<<"\n";
    canvas[1].value=1;frame.frame++;
    assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
    assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK);
    if(gui->chromeMask&2){COLORREF reset=0;assert(SUCCEEDED(DwmGetWindowAttribute(hwnd,DWMWA_CAPTION_COLOR,&reset,sizeof(reset)))&&reset==DWMWA_COLOR_DEFAULT);}
    if(gui->chromeMask&1){BOOL dark=TRUE;assert(SUCCEEDED(DwmGetWindowAttribute(hwnd,DWMWA_USE_IMMERSIVE_DARK_MODE,&dark,sizeof(dark)))&&dark==FALSE);}
    assert(NcmaChrome::Apply(nullptr,true)==0);
    std::cout<<"PASS bounded copied canvas and theme; invalid batch leaves frame recoverable, no mutation intents\\n";
    // Additive1.7 uses the unchanged item/table layout and preflights primitives before ImGui.
    canvas[3].kind=NCMA_GUI_CANVAS_RECT;canvas[3].text_length=0;canvas[3].minimum=canvas[3].maximum=4;
    canvas[3].rect[0]=.1f;canvas[3].rect[1]=.1f;canvas[3].rect[2]=.4f;canvas[3].rect[3]=.4f;frame.frame++;
    assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);
    canvas[3].rect[2]=0;assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_INVALID_ARGUMENT);
    canvas[3].rect[2]=.4f;canvas[3].minimum=canvas[3].maximum=17;assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_INVALID_ARGUMENT);
    canvas[3].minimum=canvas[3].maximum=4;assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK);
    frame.frame++;assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);canvas[3].kind=NCMA_GUI_CANVAS_TEXT;canvas[3].minimum=canvas[3].maximum=14;canvas[3].label_length=5;canvas[3].label_offset=0;
    assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK);
    frame.frame++;assert(Begin(gm,g,&state,1.0/60,&capture,&error)==NCMA_OK);canvas[3].kind=NCMA_GUI_CANVAS_INPUT;canvas[3].rect[0]=10;canvas[3].rect[1]=10;canvas[3].rect[2]=100;canvas[3].rect[3]=100;canvas[3].enabled=0;
    assert(Draw(gm,g,&frame,canvas.data(),reinterpret_cast<const uint8_t*>(payload.data()),guiEvents.data(),256,&count,outputText.data(),65536,&stats,&error)==NCMA_OK&&count==0);
    std::cout<<"PASS GUI1.7 copied text/rect/pointer presentation;1.0..1.6 queries retained\n";
    TestGuiSecretInput(gm,g,state,frame.frame+1);
    assert(Destroy(gm, g, &error) == NCMA_OK);
    TestGuiDevicePreparation(api, platform, w, gm, state);
    assert(Shutdown(gm, &error) == NCMA_OK);
    assert(api.destroy_window(platform, w, &error) == NCMA_OK && api.module.shutdown(platform, &error) == NCMA_OK);
    FreeLibrary(platformLibrary);
    std::cout << "PASS CPU font atlas 100/150/200% and complete native cleanup; not manual/GPU acceptance\n";
    } catch (const std::exception& exception) { std::cerr << exception.what() << "\n"; return 1; }
}
