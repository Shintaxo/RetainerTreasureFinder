using System.Numerics;
using Dalamud.Bindings.ImGui;
namespace RetainerTreasureFinder;
public sealed partial class Plugin {
 static float UiScale=>Math.Max(1f,ImGui.GetFontSize()/17f);
 static void PushProductStyle(){
 float s=UiScale;
 ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,new Vector2(16,14)*s);
 ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new Vector2(10,7)*s);
 ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,new Vector2(10,8)*s);
 ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding,4*s);
 ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding,6*s);
 ImGui.PushStyleColor(ImGuiCol.WindowBg,new Vector4(.055f,.072f,.09f,.98f));
 ImGui.PushStyleColor(ImGuiCol.ChildBg,new Vector4(.075f,.10f,.13f,1));
 ImGui.PushStyleColor(ImGuiCol.FrameBg,new Vector4(.13f,.16f,.19f,1));
 ImGui.PushStyleColor(ImGuiCol.FrameBgHovered,new Vector4(.18f,.23f,.28f,1));
 ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(.16f,.20f,.24f,1));
 ImGui.PushStyleColor(ImGuiCol.ButtonHovered,new Vector4(.22f,.29f,.35f,1));
 ImGui.PushStyleColor(ImGuiCol.ButtonActive,new Vector4(.13f,.30f,.44f,1));
 ImGui.PushStyleColor(ImGuiCol.Border,new Vector4(.25f,.31f,.37f,.65f));
 ImGui.PushStyleColor(ImGuiCol.Header,new Vector4(.12f,.29f,.43f,1));
 ImGui.PushStyleColor(ImGuiCol.Tab,new Vector4(.075f,.10f,.13f,1));
 ImGui.PushStyleColor(ImGuiCol.TabHovered,new Vector4(.14f,.31f,.44f,1));
 ImGui.PushStyleColor(ImGuiCol.TabActive,new Vector4(.12f,.27f,.39f,1));
 ImGui.PushStyleColor(ImGuiCol.CheckMark,new Vector4(.25f,.66f,.94f,1));
 }
 static void PopProductStyle(){ImGui.PopStyleColor(13);ImGui.PopStyleVar(5);}
 static bool ToolbarAction(string label,bool scan){
 float s=UiScale;var size=new Vector2(ImGui.CalcTextSize(label).X+52*s,38*s);
 if(scan){ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(.10f,.34f,.53f,1));ImGui.PushStyleColor(ImGuiCol.ButtonHovered,new Vector4(.14f,.45f,.68f,1));}
 bool clicked=ImGui.Button("##"+label,size);var p=ImGui.GetItemRectMin();var d=ImGui.GetWindowDrawList();uint c=ImGui.GetColorU32(ImGuiCol.Text);var a=p+new Vector2(13,11)*s;
 if(scan){d.AddRect(a,a+new Vector2(16,16)*s,c,1,0,1.4f*s);d.AddLine(a,a+new Vector2(8,4)*s,c,1.4f*s);d.AddLine(a+new Vector2(16,0)*s,a+new Vector2(8,4)*s,c,1.4f*s);d.AddLine(a+new Vector2(8,4)*s,a+new Vector2(8,16)*s,c,1.4f*s);}
 else {var center=a+new Vector2(8,8)*s;d.PathArcTo(center,7*s,.7f,5.7f,18);d.PathStroke(c,0,1.5f*s);d.AddLine(a+new Vector2(14,1)*s,a+new Vector2(14,7)*s,c,1.5f*s);d.AddLine(a+new Vector2(14,7)*s,a+new Vector2(8,5)*s,c,1.5f*s);}
 d.AddText(p+new Vector2(38*s,(size.Y-ImGui.GetFontSize())/2),c,label);
 if(scan)ImGui.PopStyleColor(2);return clicked;
 }
 void DrawToolbar(){
 float s=UiScale;ImGui.BeginChild("toolbar",new Vector2(0,62*s),false,ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoScrollWithMouse);
 ImGui.BeginDisabled(Busy);if(ToolbarAction("Scan retainers",true)){scanConfirm=true;basketConfirm=false;}
 ImGui.SameLine();ImGui.BeginDisabled(fetching);if(ToolbarAction(fetching?"Updating…":"Update prices",false))FetchMarket();ImGui.EndDisabled();ImGui.EndDisabled();
 ImGui.SameLine(0,18*s);var statusPos=ImGui.GetCursorScreenPos();
 var coverage=InventoryCoverage.Assess(config.Snapshots,player.IsLoaded?player.ContentId:0,config,DateTimeOffset.UtcNow);
 var dot=coverage.Ready?new Vector4(.34f,.78f,.48f,1):new Vector4(.86f,.65f,.29f,1);
 ImGui.GetWindowDrawList().AddCircleFilled(statusPos+new Vector2(5,19)*s,4*s,ImGui.GetColorU32(dot));
 ImGui.SetCursorScreenPos(statusPos+new Vector2(17,10)*s);ImGui.TextDisabled($"{coverage.FreshRetainers}/{coverage.KnownRetainers} retainers current");
 ImGui.SameLine();ImGui.SetCursorPosX(ImGui.GetCursorPosX()+Math.Max(0,ImGui.GetContentRegionAvail().X-72*s));ImGui.SetCursorPosY(14*s);
 ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(.22f,.10f,.12f,1));ImGui.PushStyleColor(ImGuiCol.Border,new Vector4(.80f,.29f,.31f,1));ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize,1f);
 if(ImGui.Button("STOP",new Vector2(72,38)*s))StopRun();ImGui.PopStyleVar();ImGui.PopStyleColor(2);
 ImGui.EndChild();
 if(!coverage.Ready)ImGui.TextWrapped(coverage.BlockingReason);
 }
}
