using System.Text;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Assets.Authoring;
using Ncma.Export;
using Ncma.Scene.Rendering;
using Ncma.Ui;
using Ncma.Ui.Rendering;

internal static partial class WindowsGameTests
{
    private sealed partial class Example
    {
        private UiPackageReference Menus(string repository)
        {
            Guid font = Guid.NewGuid();
            string source = Path.Combine(repository,"tests","M12");
            var data = File.ReadAllBytes(Path.Combine(source,"HarborSC.ttf"));
            string notice = File.ReadAllText(Path.Combine(source,"OFL.txt")).Trim();
            Write("Assets/HarborSC.ttf",data);
            Write("Assets/HarborSC.ttf.license",Encoding.UTF8.GetBytes(notice));
            Write("Assets/HarborSC.ttf.ncfont",JsonSerializer.SerializeToUtf8Bytes(new
                { schemaVersion=1,id=font,sha256=CookGraph.Hash(data),redistributable=true }));
            var ui = UiDefinition.Create(Guid.NewGuid(),"Harbor");
            var elements = new List<UiElement>{ui.Elements[0]};
            UiColor ink = new(.025f,.058f,.095f,1), panel = new(.053f,.108f,.148f,1),
                line = new(.13f,.22f,.27f,1), text = new(.95f,.96f,.9f,1), quiet = new(.64f,.76f,.77f,1),
                mint = new(.39f,.91f,.74f,1), gold = new(1,.68f,.29f,1), blue = new(.36f,.76f,1,1);
            Guid page = ui.Root;
            Guid Add(string name,UiKind kind,float x,float y,float w,float h,UiColor fill,
                string copy = "",float size = 16,UiColor? foreground = null,string action = "",float radius = 0,
                bool visible = true, bool center = false)
            {
                var element = UiElement.Create(Guid.NewGuid(),name,kind,page) with
                {
                    Order=elements.Count, Visible=visible, Text=copy, Action=action,
                    Layout=UiLayout.Fixed(x,y,w,h) with
                    {
                        AnchorX=center ? .5f : 0, AnchorY=center ? .5f : 0,
                        Padding=kind switch
                        {
                            UiKind.Button => new UiInsets(14,7,10,3),
                            UiKind.TextInput => new UiInsets(12,5,10,3),
                            _ => default
                        }
                    },
                    Font=kind is UiKind.Text or UiKind.Button or UiKind.TextInput ? font : Guid.Empty, FontSize=size,
                    Style=UiStyle.Default with { Fill=fill,Foreground=foreground ?? text,CornerRadius=radius }
                };
                elements.Add(element);
                return element.Id;
            }
            void Box(float x,float y,float w,float h,UiColor color,float radius = 0) =>
                Add("Detail " + elements.Count,UiKind.Rectangle,x,y,w,h,color,radius:radius);
            void Caption(string name,string copy,int x,int y,int width,int size,UiColor color) =>
                Add(name,UiKind.Text,x,y,width,(int)(size*1.65f+3),UiColor.Transparent,copy,size,color);
            void Button(string action,string copy,int x,int y,int width,UiColor? accent=null,string? name=null) =>
                Add(name ?? "Button " + elements.Count,UiKind.Button,x,y,width,40,accent ?? line,copy,
                    17,accent.HasValue ? ink : text,action,5);
            void Page(string name,UiColor color,bool active=false)
            {
                page=ui.Root;
                page=Add(name,UiKind.Group,0,0,960,540,color,visible:active,center:true);
            }
            // Title illustration uses only editable UI rectangles, never an external screenshot.
            Page("menu.title",Flat ? ink : UiColor.Transparent,true);
            if (Flat)
            {
                Box(436,35,486,410,panel,12);
                Box(547,68,256,256,gold,128);
                Box(436,286,486,159,new(.042f,.132f,.183f,1));
                for (int i=0;i<11;i++)
                {
                    Box(452+(i*21)%72,298+12*i,72+(13*i)%95,2,line);
                    if (i<8) Box(734+(i*23)%42,303+12*i,58+(11*i)%72,2,line);
                }
                Box(595,348,178,13,ink);
                Box(622,332,122,16,ink);
                Box(652,167,62,165,text);
                Box(652,209,62,29,new(.88f,.26f,.17f,1));
                Box(652,269,62,29,new(.88f,.26f,.17f,1));
                Box(640,158,86,13,ink);
                Box(657,116,52,43,ink);
                Box(665,123,36,29,text);
                Box(650,109,66,8,ink);
                Box(662,99,42,11,ink);
                Box(681,79,4,22,ink);
                Box(676,304,14,28,ink,5);
                for (int i=0;i<4;i++) Box(678,179+i*32,10,14,ink,3);
                Box(470,137,177,2,text);
                Box(720,137,164,2,text);
                Caption("Coordinate","N  31.2      E  122.5",706,401,210,15,quiet);
            }
            else Box(25,28,386,452,ink with { A=.94f },10);
            Caption("Series",Flat ? "01    /    海岸信号站" : "02    /    夜间巡逻",57,60,347,17,mint);
            Caption("Title",Label,52,96,370,49,text);
            Caption("Subtitle",Flat ? "依次接通信号，点亮返航的灯。" : "穿过警戒线前，先守住两盏灯。",57,178,354,18,quiet);
            Button("flow.new." + Level,"开始游戏",57,235,304,mint,"menu.new");
            Button("flow.continue","继续上次进度",57,287,304);
            Button("flow.options","操作与声音",57,339,304);
            Button("flow.recover","从备份恢复",57,391,304,gold);
            Caption("menu.profile","访客",59,445,334,16,quiet);

            Page("menu.play",Flat ? ink : UiColor.Transparent);
            if (Flat)
            {
                Caption("Station","航道信号    /    控制台",56,44,470,22,mint);
                Caption("progress","0  /  3",710,45,100,19,quiet);
                Box(56,92,848,2,line);
                Caption("mission","",54,117,860,30,text);
                int index=0;
                foreach (var item in new[] { ("amber","琥珀",gold), ("mint","薄荷绿",mint), ("blue","天蓝",blue) })
                {
                    int x=56+index*289;
                    Box(x,192,269,166,panel,9);
                    Box(x+20,214,46,46,item.Item3,23);
                    Caption(item.Item1+"-state","待命",x+155,224,94,17,quiet);
                    Button("relay."+item.Item1,"0"+(index+1)+"     "+item.Item2,x+20,290,229,item.Item3);
                    index++;
                }
                Caption("Signal order","信号顺序    琥珀  →  薄荷绿  →  天蓝",57,400,549,19,quiet);
                Button("relay.send","发送 / 重试保存",692,394,211,mint);
            }
            else
            {
                Box(26,24,626,91,ink with { A=.92f },8);
                Caption("health","生命    100 / 100",48,38,220,19,mint);
                Caption("hits","命中    0",291,38,162,19,gold);
                Caption("mission","",48,73,587,18,text);
                Box(26,395,623,70,ink with { A=.93f },6);
                Caption("controls","WASD  移动      J  攻击      K  闪避",45,402,596,17,text);
                Caption("hazard","红线外会持续扣血。倒下后可从琥珀灯重试。",45,433,599,15,quiet);
                Button("relay.send","完成 / 重试保存",690,415,215,mint);
            }
            Button("flow.pause","暂停",818,36,87);

            Page("menu.pause",ink with { A=.85f });
            Box(243,55,474,375,panel,12);
            Caption("menu.state","已暂停",288,83,414,29,text);
            Button("flow.resume","继续游戏",289,153,380,mint);
            Button("flow.retry","重试本关",289,209,380);
            Button("flow.options","操作与声音",289,265,380);
            Button("flow.title","返回标题",289,321,380);

            Page("menu.options",ink);
            Caption("Options","操作与声音",48,27,450,31,text);
            Button("flow.back","返回",789,32,119,mint);
            Box(48,89,860,1,line);
            Caption("Identity","显示名",50,111,300,17,quiet);
            Add("Name field",UiKind.TextInput,50,144,325,41,panel,"",20,text,"flow.name",5);
            int y=208;
            foreach (string group in new[]{"master","interface","effects"})
            {
                Caption("menu."+group,"",50,y,327,16,quiet);
                Add("Fader "+group,UiKind.Slider,50,y+31,325,13,line,"",16,group=="effects" ? gold : mint,"flow."+group,5);
                y+=64;
            }
            Button("flow.mute","静音",50,412,144);
            Button("flow.reset","恢复键位",210,412,165);
            Caption("Bindings","选择动作后按下新键或鼠标侧键",420,110,494,17,quiet);
            int position=0;
            foreach (var id in Enum.GetNames<Ncma.GameAction>())
            {
                Button("flow.key."+id,"",420+250*(position%2),150+51*(position/2),237);
                position++;
            }
            Page("menu.confirm",ink with { A=.97f });
            Box(134,145,692,213,panel,12);
            Caption("menu.question","",176,185,622,22,text);
            Button("flow.back","取消",176,269,280);
            Button("flow.accept","确认",492,269,280,mint);

            Page("menu.capture",ink);
            Caption("menu.wait","",180,188,690,32,mint);
            Caption("Escape","按 Esc 取消，主鼠标键和 Tab 保留给菜单。",180,257,692,19,quiet);

            Page("Status",UiColor.Transparent,true);
            Box(0,483,960,57,ink with { A=.96f });
            Box(42,483,872,1,line);
            Caption("menu.notice","",47,500,481,15,gold);
            Caption("menu.shortcuts","",549,500,401,15,quiet);
            ui = ui with { Elements=[.. elements] };
            Write("Assets/Harbor.ncmaui",UiCodec.Encode(ui));
            var package = RuntimeUiPackage.Encode(ProjectId,1,ui,[new(font,data,notice,true)],[]);
            var reference = UiPackageGenerationStore.Reference(ProjectId,ui.AssetId,1,CookGraph.Hash(package));
            Write("Assets/" + reference.Path["assets/".Length..],package);
            return reference;
        }
    }
}
