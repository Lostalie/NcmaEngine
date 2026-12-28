#pragma once
#include "WorkspacePresentation.h"

// Inspector-specific presentation of the existing number, lock and reset commands.
// The presenter owns all mutations. Keep one native ID and one hit area per item.
namespace NcmaWorkspace {
inline bool ComponentTitle(const NcmaGuiItemV1& item, const std::string& name, const std::string& hint) {
    const float width=std::max(1.f,ImGui::GetContentRegionAvail().x);
    const float font=ImGui::GetFontSize();
    const bool open=Hint(item)==Visual::ComponentOpen;
    ImGui::PushStyleColor(ImGuiCol_Button,IM_COL32(25,44,64,255));
    const bool pressed=ImGui::Button("###value",{width,font+10});
    ImGui::PopStyleColor();
    if (!ImGui::IsItemVisible()) return pressed;
    const ImVec2 a=ImGui::GetItemRectMin(),b=ImGui::GetItemRectMax();
    const float y=std::floor((a.y+b.y)*.5f);
    auto* d=ImGui::GetWindowDrawList();
    d->PushClipRect(a,b,true);
    Icon(d,open?Visual::Open:Visual::Closed,{a.x+14,y},open?Accent:MutedInk);
    const bool clipped=SingleLine(d,name,a.x+28,b.x-6,y,font,ImGui::GetColorU32(ImGuiCol_Text));
    d->PopClipRect();
    if (ImGui::IsItemHovered(ImGuiHoveredFlags_DelayShort) && (clipped || !hint.empty())) {
        ImGui::BeginTooltip(); ImGui::PushTextWrapPos(380);
        if (clipped) ImGui::TextUnformatted(name.c_str());
        if (!hint.empty()) ImGui::TextUnformatted(hint.c_str());
        ImGui::PopTextWrapPos(); ImGui::EndTooltip();
    }
    return pressed;
}

struct InspectorRow {
    uint32_t next=0, axis=0;
    Visual group=Visual::Default;
    float buttonWidth=0, numberWidth=0;

    bool Begin(uint32_t i, const NcmaGuiItemV1* items, const std::vector<std::string>& values) {
        if (i+2>=values.size() || values[i].empty() || items[i+1].kind!=NCMA_GUI_BUTTON ||
            items[i+2].kind!=NCMA_GUI_BUTTON) return false;
        const auto lock=Hint(items[i+1]),reset=Hint(items[i+2]);
        if ((lock!=Visual::AxisLocked && lock!=Visual::AxisUnlocked) ||
            reset<Visual::PositionReset || reset>Visual::ScaleReset) return false;
        const bool adjacent=next!=0 && next+2==i;
        axis=adjacent && group==reset && axis<3 ? axis+1 : 0;
        group=reset; next=i+1;
        const float w=std::max(1.f,ImGui::GetContentRegionAvail().x);
        const float font=ImGui::GetFontSize();
        const float axisSpace=std::ceil(font*.95f)+4;
        buttonWidth=std::min(std::clamp(font+5,22.f,28.f),std::floor(w*.15f));
        const float suffix=2*(buttonWidth+2);
        const float labelRoom=std::clamp(std::floor(w*.32f),font*2+axisSpace,110.f);
        const bool stacked=w-labelRoom-suffix<std::max(76.f,font*4.5f);
        if (axis==0 && adjacent) ImGui::SetCursorPosY(ImGui::GetCursorPosY()+6);
        const float labelWidth=stacked ? axisSpace : labelRoom;
        const float start=ImGui::GetCursorPosX();
        if (axis==0 && stacked) {
            ImGui::TextColored(ImGui::ColorConvertU32ToFloat4(MutedInk),"%s",values[i].c_str());
        }
        const auto origin=ImGui::GetCursorScreenPos();
        const float mid=std::floor(origin.y+(font+6)*.5f);
        auto* d=ImGui::GetWindowDrawList();
        if (axis==0 && !stacked) {
            float right=origin.x+labelWidth-axisSpace-6;
            SingleLine(d,values[i],std::max(origin.x,right-std::ceil(Width(values[i],font))),right,mid,font,
                IM_COL32(192,210,229,255));
        }
        static constexpr ImU32 colors[]={IM_COL32(252,154,154,255),IM_COL32(116,216,175,255),
            IM_COL32(120,186,255,255),IM_COL32(208,187,255,255)};
        const char glyph[]={"XYZW"[axis],0};
        d->AddText({origin.x+labelWidth-std::floor((axisSpace+ImGui::CalcTextSize(glyph).x)*.5f),
            std::floor(mid-font*.5f)},ImGui::GetColorU32(colors[axis]),glyph);
        ImGui::SetCursorPosX(start+labelWidth);
        numberWidth=std::max(1.f,w-labelWidth-suffix);
        ImGui::SetNextItemWidth(numberWidth);
        return true;
    }

    const char* Format(double value) const {
        // Keep the unit out of text entry. Use a compact representation in a narrow
        // column, falling back to significant digits for tiny or very large values.
        const double magnitude=std::abs(value);
        const bool position=group==Visual::PositionReset;
        if (position && value==0) return "%.0f m";
        if (magnitude>=1000 || (magnitude>0 && magnitude<.001))
            return "%.4g";
        if (numberWidth<ImGui::CalcTextSize(position?"-100.000 m":"-100.000").x+8)
            return position && numberWidth>80 ? "%.4g m" : "%.4g";
        return position ? "%.3f m" : group==Visual::RotationReset ? "%.4f" : "%.3f";
    }

    bool Accessory(uint32_t i) const { return next!=0 && (next==i || next+1==i); }
    bool Button(const NcmaGuiItemV1& item, const std::string& caption, const std::string& detail) const {
        const auto hint=Hint(item);
        const bool locked=hint==Visual::AxisLocked;
        const bool lock=hint==Visual::AxisUnlocked || locked;
        ImGui::SameLine(0,2);
        ImGui::PushStyleColor(ImGuiCol_Button,locked?IM_COL32(29,73,113,255):IM_COL32(0,0,0,0));
        const bool pressed=ImGui::Button("###value",{std::max(buttonWidth,1.f),ImGui::GetFrameHeight()});
        ImGui::PopStyleColor();
        if (!ImGui::IsItemVisible()) return pressed;
        const auto a=ImGui::GetItemRectMin(),b=ImGui::GetItemRectMax();
        const float x=std::floor((a.x+b.x)*.5f),y=std::floor((a.y+b.y)*.5f);
        auto* d=ImGui::GetWindowDrawList();
        auto ink=ImGui::GetColorU32(locked||ImGui::IsItemHovered()?Accent:MutedInk);
        d->PushClipRect(a,b,true);
        if (lock) {
            const float center=locked?x:x-5;
            d->PathArcTo({center,y-3},3,IM_PI,2*IM_PI,12);
            d->PathStroke(ink,0,1.5f);
            d->AddLine({center+3,y-3},{center+3,y},ink,1.5f);
            d->AddLine({center-3,y-3},{center-3,locked?y:y-1.5f},ink,1.5f);
            d->AddRect({x-4.5f,y-.5f},{x+4.5f,y+6},ink,1,0,1.5f);
            d->AddCircleFilled({x,y+2.5f},1,ink);
        } else if (!item.enabled && !ImGui::IsItemHovered(ImGuiHoveredFlags_AllowWhenDisabled)) {
            d->AddCircleFilled({x,y},2.25f,ink);
        } else {
            d->PathArcTo({x,y},5,-IM_PI*.72f,IM_PI*.82f,22);
            d->PathStroke(ink,0,1.5f);
            d->AddPolyline(std::array<ImVec2,3>{{{x-3,y-7},{x-3,y-3},{x+1,y-3}}}.data(),3,ink,0,1.5f);
        }
        d->PopClipRect();
        if (ImGui::IsItemHovered(ImGuiHoveredFlags_AllowWhenDisabled|ImGuiHoveredFlags_DelayShort))
            ImGui::SetTooltip("%s%s%s",caption.c_str(),detail.empty()?"":"  ",detail.c_str());
        return pressed;
    }
};
}
