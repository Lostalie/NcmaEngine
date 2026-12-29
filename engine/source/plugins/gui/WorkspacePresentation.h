#pragma once
#include "ToolbarPresentation.h"

// Optional Theme 3 presentation hints. The presenter owns every command, object,
// selection and expansion state. Other themes and unstyled packets keep their IDs.
namespace NcmaWorkspace {
enum class Visual {
    Default = 0, Muted = 1, Heading = 2, Warning = 3, Error = 4, Status = 5,
    Full = 6, Primary = 7, Danger = 8, Command = 9, Search = 10,
    ObjectRow = 11, ObjectSelected = 12, AssetRow = 13, AssetSelected = 14,
    LayerRow = 15, LayerSelected = 16, Closed = 17, Open = 18,
    Objects = 20, Inspector = 21, Viewport = 22, Folder = 23, Console = 24, Tools = 25,
    Tab = 26, ActiveTab = 27, BranchClosed = 28, BranchOpen = 29, EmptyView = 30,
    FocusText = 31, FocusSearch = 32, Dialog = 33, Success = 34, Problem = 35, Keys = 36, Identifier = 37, Popover = 38,
    GridOff = 39, GridOn = 40,
    AxisUnlocked = 41, AxisLocked = 42, PositionReset = 43, RotationReset = 44, ScaleReset = 45,
    ComponentClosed = 46, ComponentOpen = 47, GridHint = 48
};
inline Visual Hint(const NcmaGuiItemV1& item) {
    // Equal range endpoints are unused on panels, labels, buttons and text inputs.
    // Never reinterpret a scalar/choice range, action value, rectangle or token.
    if (item.minimum != item.maximum || item.minimum < 1 || item.minimum > static_cast<int>(Visual::GridHint) ||
        std::floor(item.minimum) != item.minimum) return Visual::Default;
    return static_cast<Visual>(static_cast<int>(item.minimum));
}

constexpr ImU32 Accent = IM_COL32(97,182,255,255);
constexpr ImU32 MutedInk = IM_COL32(163,186,209,255);
constexpr ImU32 Rule = IM_COL32(48,71,94,255);
constexpr ImU32 Focus = IM_COL32(62,155,248,255);

inline void Icon(ImDrawList* d, Visual role, ImVec2 p, ImU32 ink) {
    const auto line = [&](float x, float y, float u, float v) {
        d->AddLine({p.x+x,p.y+y},{p.x+u,p.y+v},ink,1.5f);
    };
    switch (role) {
    case Visual::Objects:
    case Visual::ObjectRow:
    case Visual::ObjectSelected: NcmaToolbar::Icon(d,p,14,2,ink);break;
    case Visual::Folder:
    case Visual::AssetRow:
    case Visual::AssetSelected: NcmaToolbar::Icon(d,p,15,1,ink);break;
    case Visual::Inspector:
        for (int i=0;i<3;i++) {
            const float y=(i-1)*5.f,x=i==1?-2.f:3.f;
            line(-7,y,x-2,y);line(x+2,y,7,y);d->AddCircleFilled({p.x+x,p.y+y},2,ink);
        }
        break;
    case Visual::Viewport:
        d->AddRect({p.x-7,p.y-6},{p.x+7,p.y+4},ink,1,0,1.5f);
        line(0,4,0,7);line(-4,7,4,7);break;
    case Visual::Console:
        line(-6,-5,-1,0);line(-1,0,-6,5);line(0,5,7,5);break;
    case Visual::Tools: NcmaToolbar::Icon(d,p,15,5,ink);break;
    case Visual::LayerRow:
    case Visual::LayerSelected:
        line(-6,0,0,-4);line(0,-4,6,0);line(6,0,0,4);line(0,4,-6,0);
        line(-6,3,0,7);line(0,7,6,3);break;
    case Visual::Closed: line(-2,-4,2,0);line(2,0,-2,4);break;
    case Visual::Open: NcmaToolbar::Icon(d,p,14,14,ink);break;
    case Visual::Search:
        d->AddCircle({p.x-1,p.y-1},5,ink,20,1.5f);line(3,3,7,7);break;
    default:break;
    }
}

inline float Width(const std::string& text, float size) {
    return ImGui::GetFont()->CalcTextSizeA(size,FLT_MAX,0,text.c_str()).x;
}

// Draw an unformatted UTF-8 label (including literal ##) in a fixed text slot.
// The atlas can have a different raster scale from the logical font size.
inline bool SingleLine(ImDrawList* d, const std::string& text, float x, float right,
                       float middle, float size, ImU32 ink) {
    if (text.empty() || right<=x) return false;
    const char* start = text.c_str();
    const char* end = start + std::min(text.size(),text.find_first_of("\r\n"));
    auto* font=ImGui::GetFont();
    const float y=std::floor(middle-size*.5f);
    const bool clipped=end!=start+text.size() || font->CalcTextSizeA(size,FLT_MAX,0,start,end).x>right-x+.5f;
    if (clipped) {
        const char* dots=reinterpret_cast<const char*>(u8"…");
        const float ellipsis=font->CalcTextSizeA(size,FLT_MAX,0,dots).x;
        const float room=std::max(0.f,right-x-ellipsis);
        const char* stop=start;
        const float measured=font->CalcTextSizeA(size,room,0,start,end,&stop).x;
        if (right-x>=ellipsis) d->AddText(font,size,{x+measured,y},ink,dots);
        end=stop;
    }
    if (end>start) d->AddText(font,size,{x,y},ink,start,end);
    return clipped;
}

inline bool IsGridToggle(const NcmaGuiItemV1& item) {
    return item.kind==NCMA_GUI_BUTTON && (Hint(item)==Visual::GridOn || Hint(item)==Visual::GridOff);
}
inline float GridWidth(const ImRect& bar) { return bar.GetWidth()>=224.f ? 70.f : 30.f; }

// A regular ImGui hit target in the title bar. No floating window over the
// scene, no cursor/layout movement, and no intersection with the pick region.
inline bool GridToggle(const NcmaGuiItemV1& item,const std::string& caption,const std::string& tooltip) {
    auto* window=ImGui::GetCurrentWindow();
    const ImRect bar=window->TitleBarRect();
    if(bar.GetWidth()<48)return false;
    const float width=GridWidth(bar), cy=std::floor(bar.GetCenter().y);
    const ImRect hit({bar.Max.x-7-width,cy-12},{bar.Max.x-7,cy+12});
    const ImGuiID id=window->GetID("##grid");
    ImGui::PushClipRect(bar.Min,bar.Max,false);
    bool hovered=false,held=false;
    const bool pressed=ImGui::ItemAdd(hit,id) && ImGui::ButtonBehavior(hit,id,&hovered,&held);
    const bool on=Hint(item)==Visual::GridOn;
    auto* d=window->DrawList;
    const ImU32 ink=on?IM_COL32(160,215,255,255):hovered?IM_COL32(229,238,247,255):MutedInk;
    d->AddRectFilled(hit.Min,hit.Max,held?IM_COL32(29,67,99,255):
        hovered?IM_COL32(48,85,118,255):on?IM_COL32(30,68,102,255):IM_COL32(20,36,52,255),4);
    d->AddRect(hit.Min,hit.Max,on?IM_COL32(68,129,183,255):IM_COL32(62,83,104,255),4);
    const float x=hit.Min.x+(width>30?9:8), y=cy-7;
    d->AddRect({x,y},{x+14,y+14},ink,1.5f);
    for(float offset:{5.f,9.f}) {
        d->AddLine({x+offset,y+1},{x+offset,y+13},ink);
        d->AddLine({x+1,y+offset},{x+13,y+offset},ink);
    }
    if(width>30)SingleLine(d,caption,x+21,hit.Max.x-4,cy,15,ink);
    ImGui::RenderNavCursor(hit,id);
    ImGui::PopClipRect();
    if(hovered&&!tooltip.empty())ImGui::SetTooltip("%s",tooltip.c_str());
    return pressed;
}

inline void Header(const NcmaGuiItemV1& item, const std::string& title, const std::string& detail, bool grid=false) {
    auto* window=ImGui::GetCurrentWindow();
    auto* d=window->DrawList;
    const auto r=window->TitleBarRect();
    const float center=r.Min.y+r.GetHeight()*.5f, right=r.Max.x-8-(grid?GridWidth(r)+9:0);
    const auto hint=Hint(item);
    const bool focused=ImGui::IsWindowFocused();
    const float font=std::min(ImGui::GetFontSize(),19.f);
    float x=r.Min.x+(hint==Visual::Dialog?16:10);
    bool clipped=false;
    d->PushClipRect(r.Min,{r.Max.x,std::min(r.Max.y,window->Pos.y+window->Size.y)},false);
    if (hint>=Visual::Objects && hint<=Visual::Tools && r.GetWidth()>118) {
        Icon(d,hint,{x+6,center},focused?Accent:IM_COL32(153,191,225,255));
        x+=21;
    }
    const float titleRight=x+Width(title,font);
    clipped=SingleLine(d,title,x,right,center,font,ImGui::GetColorU32(ImGuiCol_Text));
    if (!detail.empty()) {
        const float detailSize=std::min(15.f,font);
        const float start=std::max(titleRight+10,right-Width(detail,detailSize));
        clipped=SingleLine(d,detail,start,right,center,detailSize,MutedInk) || start>=right || clipped;
    }
    d->AddLine({r.Min.x+1,r.Max.y-1},{r.Max.x-1,r.Max.y-1},Rule);
    if (focused && !title.empty())
        d->AddLine({r.Min.x+3,r.Max.y-1},{std::min(right,titleRight+8),r.Max.y-1},Focus,2);
    d->PopClipRect();
    if (clipped && ImGui::IsWindowHovered() && r.Contains(ImGui::GetMousePos()) && ImGui::GetMousePos().x<right)
        ImGui::SetTooltip("%s%s%s",title.c_str(),detail.empty()?"":"  ",detail.c_str());
}

// The dialog's own draw list is above the workspaces and below its controls.
// Clip the backdrop to the outside so the window itself retains full contrast.
inline void DialogBackdrop(float menuHeight) {
    auto* d=ImGui::GetWindowDrawList();
    const auto a=ImGui::GetWindowPos(), size=ImGui::GetWindowSize(), screen=ImGui::GetIO().DisplaySize;
    const ImVec2 b{a.x+size.x,a.y+size.y};
    constexpr ImU32 shade=IM_COL32(2,9,17,157);
    d->PushClipRectFullScreen();
    if (a.y>menuHeight) d->AddRectFilled({0,menuHeight},{screen.x,a.y},shade);
    if (a.x>0) d->AddRectFilled({0,a.y},{a.x,b.y},shade);
    if (b.y<screen.y) d->AddRectFilled({0,b.y},screen,shade);
    if (b.x<screen.x) d->AddRectFilled({b.x,a.y},{screen.x,b.y},shade);
    d->AddRect({a.x-1,a.y-1},{b.x+1,b.y+1},IM_COL32(85,129,173,255),4);
    d->PopClipRect();
}

inline void Status(Visual hint,const std::string& left,const std::string& right) {
    const auto p=ImGui::GetWindowPos(), size=ImGui::GetWindowSize();
    const float font=std::min(16.f,ImGui::GetFontSize()), y=p.y+size.y*.5f;
    auto* d=ImGui::GetWindowDrawList();
    d->AddLine({p.x,p.y},{p.x+size.x,p.y},Rule);
    const bool notice=hint!=Visual::Status;
    const float x=std::max(p.x+(notice?std::min(136.f,size.x*.32f):0.f),p.x+size.x-12-Width(right,font));
    const bool both=notice || x>p.x+156;
    bool clipped=SingleLine(d,left,p.x+12,both?x-18:p.x+size.x-8,y,font,IM_COL32(200,218,237,255));
    const ImU32 ink=hint==Visual::Problem ? IM_COL32(255,196,114,255) :
        hint==Visual::Success ? IM_COL32(127,218,191,255) : MutedInk;
    if (both) clipped=SingleLine(d,right,x,p.x+size.x-8,y,font,ink) || clipped;
    if ((clipped||!both) && ImGui::IsWindowHovered()) ImGui::SetTooltip("%s  %s",left.c_str(),right.c_str());
}

// Draw only. No item, focus, keyboard capture or additional scene content.
inline void EmptyView(const std::string& title,const std::string& detail,bool grid) {
    auto* window=ImGui::GetCurrentWindow();
    const ImRect r=window->InnerRect;
    const float width=r.GetWidth()-24, height=r.GetHeight();
    if (width<56 || height<45) return;
    auto* d=window->DrawList;
    const auto center=r.GetCenter();
    const float x=std::floor(center.x), y=std::floor(center.y);
    if (grid) {
        // Keep the origin and the guide axes unobstructed, even before the first object.
        const float font=std::min(16.f,ImGui::GetFontSize()), mid=r.Min.y+28;
        const float titleWidth=Width(title,font), detailWidth=Width(detail,font);
        const bool full=!detail.empty() && titleWidth+detailWidth+36<=width;
        const float span=titleWidth+(full?detailWidth+16:0), left=std::floor(x-span*.5f);
        d->AddRectFilled({left-10,mid-14},{left+span+10,mid+14},IM_COL32(16,30,44,205),4);
        SingleLine(d,title,left,left+titleWidth,mid,font,IM_COL32(212,229,245,255));
        if (full) SingleLine(d,detail,left+titleWidth+16,left+span,mid,font,MutedInk);
        return;
    }
    const bool emblem=width>=172 && height>=170;
    const float labelY=emblem?y+33:y-8;
    if (emblem) {
        // Isometric drafting marks repeat the small object icon in the sidebar.
        const auto point=[&](int u,int v){ return ImVec2{x+(u-v)*10.f,y-12+(u+v)*4.5f}; };
        for (int i=-4;i<=4;i++) {
            const ImU32 ink=IM_COL32(126,181,231,60-std::abs(i)*10);
            d->AddLine(point(-4,i),point(4,i),ink);
            d->AddLine(point(i,-4),point(i,4),ink);
        }
        const float top=y-57;
        const ImVec2 a{x,top},b{x+20,top+11},c{x,top+22},e{x-20,top+11};
        const ImVec2 f{x,top+45},g{x+20,top+34},h{x-20,top+34};
        d->AddQuadFilled(a,b,c,e,IM_COL32(43,80,115,255));
        d->AddQuadFilled(e,c,f,h,IM_COL32(31,59,88,255));
        d->AddQuadFilled(c,b,g,f,IM_COL32(27,47,68,255));
        const ImU32 edge=IM_COL32(139,195,245,235);
        d->AddQuad(a,b,c,e,edge,1.5f);
        const ImVec2 sides[]={e,h,f,g,b};
        d->AddPolyline(sides,5,edge,ImDrawFlags_None,1.5f);
        d->AddLine(c,f,edge,1.5f);
    }
    const auto centered=[&](const std::string& line,float font,float mid,ImU32 ink) {
        const float w=Width(line,font);
        if (w<=width) SingleLine(d,line,x-w*.5f,x+w*.5f,mid,font,ink);
    };
    centered(title,std::min(20.f,ImGui::GetFontSize()+1),labelY,IM_COL32(212,229,245,255));
    if (height>=80) centered(detail,std::min(16.f,ImGui::GetFontSize()),labelY+25,MutedInk);
}
inline void Label(const NcmaGuiItemV1& item,const std::string& text,const std::string& detail) {
    const auto hint=Hint(item);
    if (hint==Visual::Status || hint==Visual::Success || hint==Visual::Problem) { Status(hint,text,detail);return; }
    if (hint==Visual::EmptyView || hint==Visual::GridHint) { EmptyView(text,detail,hint==Visual::GridHint);return; }
    if (hint==Visual::Identifier) {
        auto copy=text;
        ImGui::SetNextItemWidth(-1);
        ImGui::InputText("###identifier",copy.data(),copy.size()+1,ImGuiInputTextFlags_ReadOnly|ImGuiInputTextFlags_AutoSelectAll);
        if (ImGui::IsItemHovered()) ImGui::SetTooltip("%s   Ctrl+C",text.c_str());
        return;
    }
    if (hint==Visual::Keys) {
        const float width=std::max(1.f,ImGui::GetContentRegionAvail().x);
        const float font=std::min(17.f,ImGui::GetFontSize()), keyFont=std::min(15.f,font);
        const float height=font+8, keyWidth=Width(detail,keyFont)+16;
        const auto a=ImGui::GetCursorScreenPos();
        const bool stack=keyWidth+Width(text,font)+16>width;
        ImGui::Dummy({width,stack?height*2:height});
        if (!ImGui::IsItemVisible()) return;
        auto* d=ImGui::GetWindowDrawList();
        const float right=a.x+width,x=stack?a.x:right-keyWidth,keyY=a.y+(stack?height:0);
        SingleLine(d,text,a.x,stack?right:x-10,a.y+height*.5f,font,ImGui::GetColorU32(ImGuiCol_Text));
        d->AddRectFilled({x,keyY},{x+keyWidth,keyY+height},IM_COL32(29,49,70,255),4);
        d->AddRect({x,keyY},{x+keyWidth,keyY+height},Rule,4);
        SingleLine(d,detail,x+8,right,keyY+height*.5f,keyFont,IM_COL32(185,217,250,255));
        return;
    }
    ImU32 ink=ImGui::GetColorU32(ImGuiCol_Text);
    if (hint==Visual::Muted) ink=MutedInk;
    if (hint==Visual::Warning) ink=IM_COL32(255,197,106,255);
    if (hint==Visual::Error) ink=IM_COL32(255,143,138,255);
    if (hint==Visual::Heading) {
        if (ImGui::GetCursorPosY()>ImGui::GetFrameHeight()+12) {
            ImGui::Spacing();
            ImGui::Separator();
            ImGui::Spacing();
        }
        ink=IM_COL32(173,211,247,255);
    }
    ImGui::PushStyleColor(ImGuiCol_Text,ink);
    ImGui::PushTextWrapPos(0);ImGui::TextUnformatted(text.c_str());ImGui::PopTextWrapPos();
    ImGui::PopStyleColor();
    if (!detail.empty() && ImGui::IsItemHovered()) ImGui::SetTooltip("%s",detail.c_str());
}

inline bool Row(Visual hint) { return hint>=Visual::ObjectRow && hint<=Visual::LayerSelected; }

// SameLine is a preference, not permission to push a second control off the side
// of a narrow inspector. Use the next item's measured width with the current font.
inline void ContinueLine(const NcmaGuiItemV1& next, const std::string& caption) {
    const auto& style=ImGui::GetStyle();
    const float remaining=ImGui::GetCurrentWindow()->WorkRect.Max.x-ImGui::GetItemRectMax().x-style.ItemSpacing.x;
    const bool button=next.kind==NCMA_GUI_BUTTON || next.kind==NCMA_GUI_SELECTION_BUTTON || next.kind==NCMA_GUI_ASSET_BUTTON;
    float required=ImGui::CalcTextSize(caption.c_str()).x;
    if (button && Row(Hint(next))) required=72;
    else if (button) required+=style.FramePadding.x*2;
    else if (next.kind==NCMA_GUI_TEXT && Hint(next)==Visual::Search) required=std::max(required+36,170.f);
    else if (next.kind==NCMA_GUI_CHECKBOX) required+=ImGui::GetFrameHeight()+style.ItemInnerSpacing.x;
    else if (next.kind!=NCMA_GUI_LABEL) return;
    if (remaining>=required) ImGui::SameLine();
}

inline bool DrawButton(const NcmaGuiItemV1& item, const std::string& caption,const std::string& detail) {
    if(IsGridToggle(item))return GridToggle(item,caption,detail);
    const auto hint=Hint(item);
    const bool row=Row(hint);
    const bool branch=hint==Visual::BranchOpen || hint==Visual::BranchClosed;
    const bool selected=hint==Visual::ObjectSelected || hint==Visual::AssetSelected || hint==Visual::LayerSelected;
    const bool command=hint==Visual::Command, expand=hint==Visual::Open || hint==Visual::Closed;
    const bool tab=hint==Visual::Tab || hint==Visual::ActiveTab;
    const float font=ImGui::GetFontSize(), available=std::max(ImGui::GetContentRegionAvail().x,1.f);
    const auto& style=ImGui::GetStyle();
    const float natural=ImGui::CalcTextSize(caption.c_str()).x+2*style.FramePadding.x;
    const float width=branch ? std::min(22.f,available) :
        hint==Visual::Default || tab ? std::min(natural,available) : available;
    const float keyWidth=command&&!detail.empty()?Width(detail,15)+12:0;
    const bool showKey=keyWidth>0 && width>=natural+keyWidth;
    const float padding=(row || expand) && width>74 ? 29.f : 8.f;
    const float wrap=std::max(1.f,width-padding-8-(showKey?keyWidth:0));
    const float lines=row || branch ? font : ImGui::CalcTextSize(caption.c_str(),nullptr,false,wrap).y;
    const float height=std::max(font,lines)+(row || branch ? 6.f : style.FramePadding.y*2);
    const bool keyboardCommand=command && (item.value==1 || item.value==2);
    const ImU32 bg=selected || keyboardCommand?ImGui::GetColorU32(ImGuiCol_Header):
        hint==Visual::Primary?IM_COL32(28,74,117,255):
        hint==Visual::Danger?IM_COL32(123,51,56,255):
        hint==Visual::ActiveTab?IM_COL32(30,65,98,255):
        row || branch || command || tab ? IM_COL32(0,0,0,0) : ImGui::GetColorU32(ImGuiCol_Button);
    ImGui::PushStyleColor(ImGuiCol_Button,bg);
    if (hint==Visual::Danger) {
        ImGui::PushStyleColor(ImGuiCol_ButtonHovered,IM_COL32(157,58,64,255));
        ImGui::PushStyleColor(ImGuiCol_ButtonActive,IM_COL32(106,40,44,255));
    }
    const bool pressed=ImGui::Button("###value",{width,height});
    ImGui::PopStyleColor(hint==Visual::Danger?3:1);
    // Scroll only on a navigation edge, leaving the wheel free afterwards.
    if (command && item.value==2 && !ImGui::IsItemVisible()) ImGui::SetScrollHereY(.5f);
    if (command && item.value==3) ImGui::SetScrollY(0.f);
    if (!ImGui::IsItemVisible()) return pressed;
    const ImVec2 a=ImGui::GetItemRectMin(),b=ImGui::GetItemRectMax();
    const float mid=(a.y+b.y)*.5f;
    auto* d=ImGui::GetWindowDrawList();
    const ImU32 ink=ImGui::GetColorU32(hint==Visual::Tab?ImGuiCol_TextDisabled:ImGuiCol_Text);
    d->PushClipRect(a,b,true);
    if (branch) {
        if (item.enabled) Icon(d,hint==Visual::BranchOpen?Visual::Open:Visual::Closed,{a.x+width*.5f,mid},MutedInk);
        d->PopClipRect();
        return pressed;
    }
    if (padding>8) Icon(d,hint,{a.x+14,mid},selected?IM_COL32(204,233,255,255):MutedInk);
    if (selected) {
        d->AddRect(a,b,Focus,3);
        if(width>96) ImGui::RenderCheckMark(d,{b.x-19,mid-6},Accent,12);
    }
    if (hint==Visual::ActiveTab) d->AddLine({a.x+2,b.y-1},{b.x-2,b.y-1},Focus,2);
    bool clipped=false;
    if (row) {
        clipped=SingleLine(d,caption,a.x+padding,b.x-(selected&&width>96?25:6),mid,font,ink);
    } else {
        const bool center=!command&&!expand;
        const float x=center?std::max(a.x+padding,a.x+(width-natural)*.5f+style.FramePadding.x):a.x+padding;
        d->AddText(ImGui::GetFont(),font,{std::floor(x),a.y+style.FramePadding.y},ink,caption.c_str(),nullptr,wrap);
        if (showKey) SingleLine(d,detail,b.x-keyWidth+4,b.x-6,mid,15,ImGui::GetColorU32(ImGuiCol_TextDisabled));
    }
    d->PopClipRect();
    if (clipped && ImGui::IsItemHovered(ImGuiHoveredFlags_AllowWhenDisabled)) {
        ImGui::BeginTooltip();ImGui::PushTextWrapPos(420);
        ImGui::TextUnformatted(caption.c_str());
        ImGui::PopTextWrapPos();ImGui::EndTooltip();
    }
    return pressed;
}

// A short run of scalar fields with a shared, nonempty caption is a vector.
// Do not merge their widgets: draft, focus, event and undo identity are per axis.
struct VectorFields {
    uint32_t first=0, count=0, columns=0;
    float cellWidth=0;

    bool Begin(uint32_t i, const NcmaGuiItemV1* items, const std::vector<std::string>& groups) {
        if (groups[i].empty()) return false;
        const auto& style=ImGui::GetStyle();
        if (i>=first+count) {
            first=i;
            count=1;
            while (count<4 && i+count<groups.size() && items[i+count].kind==NCMA_GUI_NUMBER &&
                   groups[i+count]==groups[i]) ++count;
            if (count<2) return false;
            const float width=std::max(1.f,ImGui::GetContentRegionAvail().x);
            const float unit=ImGui::CalcTextSize("X -0.00").x+style.ItemInnerSpacing.x+6;
            const auto fits=[&](uint32_t n){ return width+style.ItemSpacing.x>=n*(unit+style.ItemSpacing.x); };
            columns=fits(count)?count:count==4&&fits(2)?2u:1u;
            cellWidth=std::floor((width+style.ItemSpacing.x)/columns)-style.ItemSpacing.x;
            ImGui::PushStyleColor(ImGuiCol_Text,IM_COL32(184,204,224,255));
            ImGui::TextUnformatted(groups[i].c_str());
            ImGui::PopStyleColor();
        }
        const uint32_t axis=i-first;
        if (axis%columns) ImGui::SameLine();
        static constexpr ImU32 colors[]={IM_COL32(252,154,154,255),IM_COL32(116,216,175,255),
            IM_COL32(120,186,255,255),IM_COL32(208,187,255,255)};
        const float x=ImGui::GetCursorScreenPos().x;
        ImGui::AlignTextToFramePadding();
        ImGui::TextColored(ImGui::ColorConvertU32ToFloat4(colors[axis]),"%c","XYZW"[axis]);
        ImGui::SameLine(0,style.ItemInnerSpacing.x);
        ImGui::SetNextItemWidth(std::max(1.f,cellWidth-(ImGui::GetCursorScreenPos().x-x)));
        return true;
    }
};

inline void Field(const std::string& label, bool search) {
    const float width=ImGui::GetContentRegionAvail().x;
    if (!search && !label.empty()) {
        const float column=std::min(132.f,std::floor(width*.37f));
        const bool inlineLabel=width-column>=95 && ImGui::CalcTextSize(label.c_str()).x<=column-6;
        const float x=ImGui::GetCursorPosX();
        if (inlineLabel) ImGui::AlignTextToFramePadding();
        ImGui::PushStyleColor(ImGuiCol_Text,IM_COL32(184,204,224,255));
        ImGui::PushTextWrapPos(0);ImGui::TextUnformatted(label.c_str());ImGui::PopTextWrapPos();
        ImGui::PopStyleColor();
        if (inlineLabel) ImGui::SameLine(x+column);
    }
    ImGui::SetNextItemWidth(-1);
}

inline void FieldOutline(const std::string& placeholder) {
    if (!ImGui::IsItemVisible()) return;
    const ImVec2 a=ImGui::GetItemRectMin(),b=ImGui::GetItemRectMax();
    auto* d=ImGui::GetWindowDrawList();
    const bool focus=ImGui::IsItemActive() || ImGui::IsItemFocused();
    d->AddRect(a,b,focus?Focus:ImGui::IsItemHovered()?IM_COL32(84,128,171,255):Rule,3);
    if (!placeholder.empty() && !ImGui::IsItemActive()) {
        const float y=(a.y+b.y)*.5f;
        Icon(d,Visual::Search,{a.x+14,y},MutedInk);
        SingleLine(d,placeholder,a.x+28,b.x-4,y,std::min(16.f,ImGui::GetFontSize()),MutedInk);
    }
}

inline std::string CheckboxLabel(const std::string& text) {
    // ImGui's native checkbox keeps its full hit area and edit phases for multi-line labels.
    const float room=std::max(ImGui::GetFontSize(),ImGui::GetContentRegionAvail().x
        -ImGui::GetFrameHeight()-ImGui::GetStyle().ItemInnerSpacing.x-1);
    std::string wrapped;
    auto* font=ImGui::GetFont();
    const char* first=text.c_str();
    const char* end=first+text.size();
    while (first<end) {
        const char* stop=font->CalcWordWrapPositionA(ImGui::GetFontSize()/font->FontSize,first,end,room);
        // The one-byte fallback of CalcWordWrapPositionA can be inside a CJK glyph.
        while (stop<end && (static_cast<unsigned char>(*stop)&0xc0)==0x80) ++stop;
        wrapped.append(first,stop);
        first=stop;
        while (first<end && *first==' ') ++first;
        if (first<end) wrapped+='\n';
    }
    return wrapped+"###value";
}
}
