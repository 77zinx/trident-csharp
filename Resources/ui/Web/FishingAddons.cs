/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// SPDX-License-Identifier: AGPL-3.0-only
// Adapted from Trident TideAddon.ahk and OpenMacro XTernal Totem.ahk.
// Copyright (c) 2026 (@anorexc). See Resources/NOTICE.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Collections.Generic;

internal sealed partial class ReadonlySession
{
    long PathOf(long obj,params string[] path){
        foreach(string name in path){
            if(obj==0) break;
            obj=Child(obj,name);
        }
        return obj;
    }
    internal string Equipped(){return Name(ChildClass(character,"Tool"));}
    internal ushort HotbarKey(string item){return FindSlot(gui,item,item==Rod);}
    internal ushort Slot(string item){
        ushort key=HotbarKey(item);
        if(key==0)throw new InvalidOperationException("Missing numbered hotbar slot for "+item);
        return key;
    }
    string WorldString(long obj){
        Require(obj!=0 && Field("Misc.Value")>0,"World state unavailable.");
        long field=MemberAddress(obj,"Misc.Value");
        string value=ReadString(field);
        if(value=="") value=ReadString(Pointer(field));
        return value.Trim().ToLowerInvariant();
    }
    internal static bool ProtectedEvent(string all,int index,int startedEvent){
        bool catchEffect=index==10 || index==11 || index==13;
        return (all.Contains("rainbow") && !(catchEffect && startedEvent==9)) ||
               (all.Contains("starfall") && !(catchEffect && startedEvent==8));
    }
    internal bool Needed(int i,bool night,bool protect,int startedEvent=-1){
        long config=Child(ChildClass(root,"ReplicatedStorage"),"world");
        long weather=Child(config,"weather");
        string cycle=WorldString(Child(config,"cycle")), sky=WorldString(weather);
        string eventName=WorldString(Child(weather,"meteorological"));
        string all=Regex.Replace(sky+eventName+cycle,"[^a-z0-9]","");
        if(protect && ProtectedEvent(all,i,startedEvent)) return false;
        if(!Regex.IsMatch(cycle,"^(day|night)(time)?$")) return false;
        if(i>=5){
            string effect=Regex.Replace(FishingRun.Items[i].ToLowerInvariant().Replace(" totem",""),"[^a-z0-9]","");
            return !all.Contains(effect) && !(i==5 && sky.StartsWith("wind"));
        }
        bool dark=cycle.StartsWith("night");
        if(i==0) return night!=dark && !Regex.IsMatch(all,"aurora|starshower|starfall");
        if(i==4) return dark && !all.Contains("aurora");
        int current=Regex.IsMatch(sky,"^(fog|foggy|smokescreen)$")?1:
            Regex.IsMatch(sky,"^(rain|rainy|tempest|storm|stormy|thunderstorm)$")?2:
            Regex.IsMatch(sky,"^(clear|clearcast|clear sky|sunny)$")?3:
            Regex.IsMatch(sky,"^windy?$")?4:0;
        return current!=0 && current!=i;
    }
    internal long Aquarium(){
        long panel=PathOf(gui,"hud","safezone","PersonalAquarium");
        return panel!=0 && Flag(panel,"Visible")?panel:0;
    }
    internal PointF MenuPoint(bool close){
        long button=close?Child(Aquarium(),"Close"):PathOf(gui,"hud","safezone","topbar","PersonalAquarium");
        Bounds b;
        Require(VisibleBounds(button,out b),"Aquarium menu button unavailable.");
        return new PointF((float)b.Center,(float)(b.Y+b.Height/2));
    }
    internal long FoodList(){return PathOf(Aquarium(),"More","FishFood","FoodList","ScrollingFrame");}
    static bool Inside(Bounds b,PointF p){
        return p.X>b.X+2 && p.X<b.X+b.Width-2 && p.Y>b.Y+2 && p.Y<b.Y+b.Height-2;
    }
    internal static bool FoodAllowed(string label,bool restock){
        return label=="Use" || (restock && Regex.IsMatch(label,@"^Buy\s*:?\s*[1-9][0-9]*(?:,[0-9]{3})*\s*C\$$"));
    }
    internal PointF FoodScrollPoint(long list,out bool atStart){
        Require(list!=0 && FoodList()==list,"Aquarium food list changed.");
        Bounds area;
        atStart=false;
        if(!VisibleBounds(list,out area))return PointF.Empty;
        double first=double.PositiveInfinity;
        foreach(long card in Children(list)){
            Bounds b;
            if(String.Equals(Name(card),"Food",StringComparison.OrdinalIgnoreCase) && VisibleBounds(card,out b))
                first=Math.Min(first,b.X);
        }
        atStart=first>=area.X-2 && first<area.X+area.Width;
        return new PointF((float)area.Center,(float)(area.Y+area.Height/2));
    }
    internal string RowStatus;
    internal PointF FoodAnchor(long list,bool backward){
        Require(list!=0 && FoodList()==list,"Aquarium food list changed.");
        Bounds area;
        if(!VisibleBounds(list,out area)){RowStatus="waiting for list bounds";return PointF.Empty;}
        PointF best=PointF.Empty;
        int cards=0,buttons=0;
        foreach(long food in Children(list)){
            if(!String.Equals(Name(food),"Food",StringComparison.OrdinalIgnoreCase)) continue;
            cards++;
            Bounds b;
            if(!VisibleBounds(Child(food,"Buy"),out b)) continue;
            buttons++;
            double left=Math.Max(area.X,b.X),right=Math.Min(area.X+area.Width,b.X+b.Width);
            double top=Math.Max(area.Y,b.Y),bottom=Math.Min(area.Y+area.Height,b.Y+b.Height);
            if(right-left<12 || bottom-top<6) continue;
            var p=new PointF((float)((left+right)/2),(float)((top+bottom)/2));
            if(best.IsEmpty || (backward?p.X>best.X:p.X<best.X))best=p;
        }
        RowStatus=cards+" cards, "+buttons+" visible buttons, anchor "+best;
        return best;
    }
    // Short inline text such as "Use" is not a pointer. Check the MSVC
    // string header before dereferencing the alternate pointer layout.
    string FoodLabel(long label){
        long field=MemberAddress(label,"GuiObject.Text");
        if(field==0)return "";
        long offset=Field("Misc.StringLength");
        if(offset==0)offset=16;
        Require(offset>=8 && offset<=256,"Invalid text layout.");
        byte[] header=Read(field,(int)offset+16);
        if(header==null)return "";
        long length=BitConverter.ToInt64(header,(int)offset);
        long capacity=BitConverter.ToInt64(header,(int)offset+8);
        string value;
        if(length>=0 && length<=1000 && capacity>=length && capacity>=15 && capacity<=1048576)
            value=ReadString(field);
        else{
            long address=BitConverter.ToInt64(header,0);
            if(!Valid(address) || (address&7)!=0)return "";
            value=ReadString(address);
        }
        return Regex.Replace(value,"<[^>]+>","").Replace((char)160,' ').Trim();
    }
    internal string FoodAt(long list,PointF anchor,bool restock){
        Bounds area;
        Require(list!=0 && FoodList()==list,"Aquarium food list changed.");
        Require(VisibleBounds(list,out area) && Inside(area,anchor),"Aquarium moved.");
        foreach(long food in Children(list)){
            if(!String.Equals(Name(food),"Food",StringComparison.OrdinalIgnoreCase)) continue;
            long button=Child(food,"Buy");
            Bounds b;
            if(!VisibleBounds(button,out b) || !Inside(b,anchor))continue;
            long label=Child(button,"Label");
            string text=FoodLabel(label);
            if(!FoodAllowed(text,restock))return text.StartsWith("Buy")?"buy blocked":"unknown label";
            if(FoodList()!=list || !VisibleBounds(button,out b) || !Inside(b,anchor) ||
                Child(button,"Label")!=label || FoodLabel(label)!=text)return "";
            return text=="Use"?"use":"buy";
        }
        return "";
    }
    internal PointF Viewport(){
        long ve=ModulePointer("VisualEngine.Pointer");
        Require(ve!=0 && Field("VisualEngine.Dimensions")>0,"Missing viewport offsets.");
        byte[] data=Read(MemberAddress(ve,"VisualEngine.Dimensions"),8);
        PointF size=new PointF(BitConverter.ToSingle(data,0),BitConverter.ToSingle(data,4));
        Require(size.X>=320 && size.Y>=200 && size.X<32000 && size.Y<32000,"Invalid viewport.");
        return size;
    }
}

internal sealed partial class FishingRun
{
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref Point p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);

    long nextTotem;
    internal static readonly string[] Items={"Sundial Totem","Smokescreen Totem","Tempest Totem","Clearcast Totem","Aurora Totem","Windset Totem","Stormbringer Totem","Eclipse Totem","Starfall Totem","Rainbow Totem","Shiny Totem","Sparkling Totem","Northstar Borealis Totem","Mutation Totem"};
    internal static readonly int[] TotemIds={0,1,2,3,4,5,6,7,8,9,19,20,33,34};
    void Pause(int ms){cancel.WaitOne(ms);Guard();}
    Point ScreenTarget(ReadonlySession s,PointF p){
        Rect rect;
        if(!GetClientRect(window,out rect)) throw new InvalidOperationException("Roblox client area unavailable.");
        PointF size=s.Viewport();
        Point pos=p.IsEmpty?new Point(rect.right/2,rect.bottom/2):
            new Point((int)Math.Round(p.X*rect.right/size.X),(int)Math.Round(p.Y*rect.bottom/size.Y));
        if(pos.X<=0 || pos.Y<=0 || pos.X>=rect.right || pos.Y>=rect.bottom ||
            !ClientToScreen(window,ref pos) || GetAncestor(WindowFromPoint(pos),2)!=window)
            throw new InvalidOperationException("Roblox target obscured.");
        return pos;
    }
    void PointAt(ReadonlySession s,PointF p){
        MovePointer(ScreenTarget(s,p));
    }
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    internal static int AbsolutePixel(int pixel,int origin,int span){
        long offset=(long)pixel-origin;
        if(span<=0 || span>65536 || offset<0 || offset>=span)
            throw new InvalidOperationException("Aquarium target outside the desktop.");
        return (int)((offset*65536+32768)/span);
    }
    void MovePointer(Point pos,bool inputEvent=false){
        Point client=pos; Rect rect;
        if(!GetClientRect(window,out rect) || !ScreenToClient(window,ref client) ||
           client.X<=0 || client.Y<=0 || client.X>=rect.right || client.Y>=rect.bottom ||
           GetAncestor(WindowFromPoint(pos),2)!=window)
            throw new InvalidOperationException("Roblox target obscured.");
        Guard();
        if(inputEvent){
            // Absolute, virtual desktop, no coalescing, mouse move.
            int dx=AbsolutePixel(pos.X,GetSystemMetrics(76),GetSystemMetrics(78));
            int dy=AbsolutePixel(pos.Y,GetSystemMetrics(77),GetSystemMetrics(79));
            Guard();
            Emit(new Input{mouseFlags=0xE001,dx=dx,dy=dy});
        }else if(!SetCursorPos(pos.X,pos.Y)) throw new InvalidOperationException("Pointer unavailable.");
        targetPoint=pos;
    }
    Point targetPoint;
    void VerifyPointer(){
        Guard();
        Point pos;
        if(!GetCursorPos(out pos) || pos!=targetPoint || GetAncestor(WindowFromPoint(pos),2)!=window)
            throw new InvalidOperationException("Pointer moved during add-on.");
    }
    void Click(){
        VerifyPointer();Mouse(true);if(!held)throw new InvalidOperationException("Release the mouse during add-ons.");Pause(25);Mouse(false);
    }
    internal static ushort DigitScan(ushort key){
        if(key<48 || key>57)throw new ArgumentException("Expected a numbered slot.");
        return (ushort)(key==48?11:key-47);
    }
    void PressSlot(ushort key){
        PressGameKey(key,DigitScan(key));
    }
    void PressGameKey(ushort key,ushort scan){
        if(GetAsyncKeyState(key)<0 || GetAsyncKeyState(17)<0 || GetAsyncKeyState(18)<0 || GetAsyncKeyState(16)<0)
            throw new InvalidOperationException("Release the selected key and modifiers before equipping.");
        Input down=new Input{type=1,key=key,scan=scan},up=down;
        up.keyFlags=2;
        Guard();
        Emit(down);
        try{Pause(85);}
        finally{Emit(up);}
    }
    bool EquipSlot(ReadonlySession s,string name,ushort key){
        for(int attempt=0;attempt<2;attempt++){
            s.ValidateFrame(false);s.CheckTyping();
            if(s.Equipped()==name)return true;
            if(key==0 || s.HotbarKey(name)!=key)return false;
            TraceStage("Selecting "+name+" in slot "+(char)key+" attempt "+(attempt+1));
            PressSlot(key);
            long until=clock.ElapsedMilliseconds+1800;
            do{
                Pause(60);s.ValidateFrame(false);
                if(s.Equipped()==name)return true;
            }while(clock.ElapsedMilliseconds<until);
            string equipped=s.Equipped();
            TraceStage("Equip timeout. Equipped: "+(equipped==""?"none":equipped));
            if(name!=s.Rod && equipped!="" && equipped!=s.Rod)return false;
        }
        return false;
    }
    void SelectItem(ReadonlySession s,string name,ushort key){
        if(!EquipSlot(s,name,key))throw new InvalidOperationException("Could not equip "+name);
    }
    readonly long[] retryTotemAt=new long[Items.Length];
    void DeferTotem(ReadonlySession s,int index,string reason){
        s.ValidateFrame();
        retryTotemAt[index]=clock.ElapsedMilliseconds+60000;
        TotemFailure=true;
        Report(reason+". Deferred for 60s",s.Rod,-1,-1,true);
        TotemFailure=false;
    }
    void RestoreRod(ReadonlySession s,ushort rod,string item){
        string current=s.Equipped();
        if(current!=s.Rod){
            if(current!="" && current!=item)throw new InvalidOperationException("Unexpected equipped tool: "+current);
            SelectItem(s,s.Rod,rod);
        }
        if(!s.RodEquipped()){
            string expected=s.Rod;
            if(!s.RefreshRod() || s.Rod!=expected)throw new InvalidOperationException("Rod return not confirmed.");
        }
        s.ValidateFrame();
    }
    readonly HashSet<int> attemptedTotems=new HashSet<int>();
    internal static bool ValidWeather(Dictionary<string,double> options){
        foreach(var group in new[]{new[]{1,2,3,5,6,7},new[]{4,8,12,9},new[]{13,11,10}}){
            int selected=0;
            foreach(int i in group){
                double enabled;
                if(options.TryGetValue("totem-"+TotemIds[i],out enabled) && enabled==1 && ++selected>1)return false;
            }
        }
        return true;
    }
    // Snapshot selected slots, then check live effects immediately before each use.
    // UI order: time, weather, server events, catch effects. Values are Items indices.
    static readonly int[] TotemOrder={0, 1,2,3,5,6,7, 4,8,12,9, 13,11,10};
    internal static Queue<int> TotemQueue(Dictionary<string,double> options,HashSet<int> attempted,long[] retryAt,long now){
        var pending=new Queue<int>();
        foreach(int i in TotemOrder){
            double enabled;
            if(options.TryGetValue("totem-"+TotemIds[i],out enabled) && enabled==1 &&
               !attempted.Contains(i) && now>=retryAt[i])pending.Enqueue(i);
        }
        return pending;
    }
    internal static int TotemSettleMs(long elapsedSinceClick){
        return (int)Math.Max(0L,2000L-elapsedSinceClick);
    }
    void SettleTotem(ReadonlySession s,string item,long clickedAt){
        int wait=TotemSettleMs(clock.ElapsedMilliseconds-clickedAt);
        if(wait==0){s.ValidateFrame();return;}
        TraceStage("Waiting "+wait+" ms after "+item);
        Report("Waiting after "+item,s.Rod,-1,-1,true);
        Pause(wait);
        s.ValidateFrame();
    }
    void RunTotems(ReadonlySession s){
        if(!ValidWeather(cfg))throw new InvalidOperationException("Choose one totem per category.");
        bool night=cfg["night"]==1,protect=cfg["totem-protect"]==1;
        var pending=TotemQueue(cfg,attemptedTotems,retryTotemAt,clock.ElapsedMilliseconds);
        bool clicked=false;
        int startedEvent=-1;
        while(pending.Count>0){
            Guard();
            int i=pending.Dequeue();
            if(!s.Needed(i,night,protect,startedEvent))continue;
            string item=Items[i];
            Report("Using "+item,s.Rod,-1,-1,true);
            ushort rod=s.HotbarKey(s.Rod),slot=s.HotbarKey(item);
            if(rod==0 || slot==0 || rod==slot){
                DeferTotem(s,i,"Check hotbar slot for "+(rod==0?s.Rod:item));continue;
            }
            if(!EquipSlot(s,item,slot)){
                RestoreRod(s,rod,item);
                DeferTotem(s,i,"Could not equip "+item);continue;
            }
            TraceStage("Equipped "+item);
            PointAt(s,PointF.Empty);Pause(80);s.ValidateFrame(false);
            bool used=false;
            long clickedAt=0;
            if(s.Needed(i,night,protect,startedEvent) && s.Equipped()==item){
                s.CheckTyping();
                if(i>=5){
                    attemptedTotems.Add(i);clicked=true;
                    Click();
                    clickedAt=clock.ElapsedMilliseconds;
                    if(i==8 || i==9)startedEvent=i;
                    Pause(2000);
                    s.ValidateFrame(false);
                    RestoreRod(s,rod,item);
                    SettleTotem(s,item,clickedAt);
                    if(!s.Needed(i,night,protect,startedEvent)){
                        Stats.Totems++;TraceStage("Confirmed "+item);
                    }else TraceStage("Attempted "+item+" once. Effect unverified.");
                    continue;
                }
                Click();clickedAt=clock.ElapsedMilliseconds;used=true;clicked=true;
                long until=clock.ElapsedMilliseconds+(long)cfg["totem-timeout"]*1000;
                do{
                    Pause(150);s.ValidateFrame(false);
                    if(!s.Needed(i,night,protect,startedEvent)) break;
                }while(clock.ElapsedMilliseconds<until);
            }
            RestoreRod(s,rod,item);
            if(used)SettleTotem(s,item,clickedAt);
            if(s.Needed(i,night,protect,startedEvent)){
                DeferTotem(s,i,item+" effect not confirmed");continue;
            }
            if(used){Stats.Totems++;TraceStage("Confirmed "+item);}
        }
        if(clicked){
            s.ValidateFrame();
            TraceStage("Totem queue complete. Rod restored.");
        }
        nextTotem=clock.ElapsedMilliseconds+5000;
    }
    // AHK ReliableScreenClick is shared by aquarium controls and Stellarwave signs.
    // The feeding sweeps keep the pointer fixed.
    static readonly Point[] ButtonSteps={
        Point.Empty,new Point(3,0),new Point(-3,0),new Point(0,3),new Point(0,-3),Point.Empty
    };
    void ApproachButton(Point center,bool inputEvent=false){
        foreach(Point step in ButtonSteps){
            MovePointer(new Point(center.X+step.X,center.Y+step.Y),inputEvent);
            Pause(15);
            VerifyPointer();
        }
    }
    void AquariumMenuClick(ReadonlySession s,long list){
        // The virtual desktop and the input event must both use physical pixels.
        IntPtr prior=SetThreadDpiAwarenessContext(new IntPtr(-4));
        if(prior==IntPtr.Zero) throw new InvalidOperationException("Could not verify aquarium screen scaling.");
        try{ AquariumMenuInput(s,list); }
        finally{ SetThreadDpiAwarenessContext(prior); }
    }
    void AquariumMenuInput(ReadonlySession s,long list){
        bool close=list!=0;
        string action=close?"close":"open";
        s.ValidateFrame(true,close);
        s.CheckTyping();
        PointF button=s.MenuPoint(close);
        Point center=ScreenTarget(s,button);
        TraceStage("Aquarium "+action+" button. GUI "+button+" screen "+center);
        ApproachButton(center,true);
        Pause(60);
        VerifyPointer();
        s.ValidateFrame(true,true);
        s.CheckTyping();
        if(!close && s.Aquarium()!=0) return;
        if(close && s.FoodList()!=list) throw new InvalidOperationException("Aquarium changed before closing.");
        Point current=ScreenTarget(s,s.MenuPoint(close));
        if(Math.Abs(current.X-center.X)>2 || Math.Abs(current.Y-center.Y)>2)
            throw new InvalidOperationException("Aquarium button moved before click.");
        VerifyPointer();
        Mouse(true);
        if(!held) throw new InvalidOperationException("Release the mouse before the aquarium click.");
        try{ Pause(75); VerifyPointer(); }
        finally{ Mouse(false); }
        TraceStage("Aquarium "+action+" click sent (absolute movement, 75 ms hold)");
    }
    void ResetFoodScroll(ReadonlySession s,long list,int deficit){
        Report("Returning to first food",s.Rod,-1,-1,true);
        bool start;
        s.ValidateFrame(true,true);s.CheckTyping();
        PointF p=s.FoodScrollPoint(list,out start);
        if(p.IsEmpty){TraceStage("Food list bounds unavailable for reset");return;}
        Point center=ScreenTarget(s,p);
        MovePointer(center,true);
        Pause(65);
        int stable=0,steps=0;
        // Scroll without clicking. A previous interrupted pass can leave every button clipped.
        while(steps<40){
            s.ValidateFrame(true,true);s.CheckTyping();
            p=s.FoodScrollPoint(list,out start);
            if(p.IsEmpty || ScreenTarget(s,p)!=center)throw new InvalidOperationException("Aquarium position changed.");
            VerifyPointer();
            stable=start?stable+1:0;
            if(stable>=2 && steps>=Math.Max(2,deficit+2))break;
            Emit(new Input{mouseFlags=0x800,wheelDelta=120});
            steps++;
            Pause(85);
        }
        Pause(180);
        s.ValidateFrame(true,true);
        s.FoodScrollPoint(list,out start);
        TraceStage("Aquarium reset: "+steps+" left, first card "+(start?"visible":"unconfirmed"));
    }
    void Feed(ReadonlySession s){
        Report("Opening aquarium",s.Rod,-1,-1,true);
        AquariumMenuClick(s,0);
        long until=clock.ElapsedMilliseconds+4000,list=0,visibleSince=-1,panel=0;
        while(clock.ElapsedMilliseconds<until){
            Pause(65);s.ValidateFrame(true,true);
            long current=s.Aquarium();
            if(current==0){panel=0;visibleSince=-1;continue;}
            if(current!=panel){
                panel=current;visibleSince=clock.ElapsedMilliseconds;
                Stats.CheckedAquarium(DateTime.UtcNow);
                TraceStage("Aquarium panel visible");
            }
            if(clock.ElapsedMilliseconds-visibleSince<500) continue;
            list=s.FoodList();
            if(list!=0) break;
        }
        if(list==0) throw new InvalidOperationException(panel==0?
            "Aquarium panel did not open.":"Aquarium opened but the food list was not ready.");
        TraceStage("Aquarium food list ready");
        IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));
        if(previous==IntPtr.Zero)throw new InvalidOperationException("Cannot verify aquarium scaling.");
        try{
            bool restock=cfg["aquarium-restock"]==1;
            TraceStage(restock?"C$ restocking enabled":"C$ restocking disabled");
            ResetFoodScroll(s,list,0);
            int deficit=0;
            PointF anchor=PointF.Empty;
            long deadline=clock.ElapsedMilliseconds+3000;
            do{
                Pause(65);s.ValidateFrame(true,true);s.CheckTyping();
                anchor=s.FoodAnchor(list,false);
            }while(anchor.IsEmpty && clock.ElapsedMilliseconds<deadline);
            TraceStage("Food row: "+s.RowStatus);
            if(!anchor.IsEmpty) ApproachButton(ScreenTarget(s,anchor),true);
            else TraceStage("No button available. Closing aquarium and resuming fishing.");
            // Reverse only the wheel. Cards can be completely outside the row at the turn.
            for(int direction=0;!anchor.IsEmpty && direction<2;direction++){
                Report(direction==0?"Feeding right":"Feeding left",s.Rod,-1,-1,true);
                long end=clock.ElapsedMilliseconds+3000,wheel=clock.ElapsedMilliseconds;
                int wheels=0,uses=0,buys=0,blocked=0,unknown=0;
                while(clock.ElapsedMilliseconds<end){
                    s.ValidateFrame(true,true);s.CheckTyping();
                    if(s.FoodList()!=list || ScreenTarget(s,anchor)!=targetPoint)
                        throw new InvalidOperationException("Aquarium position changed.");
                    if(clock.ElapsedMilliseconds>=wheel){
                        VerifyPointer();
                        Emit(new Input{mouseFlags=0x800,wheelDelta=direction==0?-120:120});
                        wheels++;
                        deficit+=direction==0?1:-1;
                        wheel=clock.ElapsedMilliseconds+(direction==0?120:160);
                        Pause(20);
                        continue;
                    }
                    string action=s.FoodAt(list,anchor,restock);
                    if(action=="use" || action=="buy"){
                        Click();
                        if(action=="use")uses++;else buys++;
                    }else if(action=="buy blocked")blocked++;
                    else if(action=="unknown label")unknown++;
                    Pause(35);
                }
                TraceStage("Wheel events "+wheels+", Use clicks "+uses+", C$ clicks "+buys+
                    ", blocked Buy labels "+blocked+", unrecognized labels "+unknown);
            }
            ResetFoodScroll(s,list,deficit);
        }finally{SetThreadDpiAwarenessContext(previous);}
        AquariumMenuClick(s,list);
        long closeDeadline=clock.ElapsedMilliseconds+4000,closedSince=-1;
        do{
            Pause(65);s.ValidateFrame(true,true);
            if(s.Aquarium()!=0)closedSince=-1;
            else if(closedSince<0)closedSince=clock.ElapsedMilliseconds;
            else if(clock.ElapsedMilliseconds-closedSince>=500)break;
        }while(clock.ElapsedMilliseconds<closeDeadline);
        if(closedSince<0 || clock.ElapsedMilliseconds-closedSince<500)
            throw new InvalidOperationException("Aquarium closure not confirmed.");
        s.ValidateFrame();PointAt(s,PointF.Empty);
        TraceStage("Aquarium closed. Resuming fishing.");
        Stats.CheckedAquarium(DateTime.UtcNow);
    }
}

// Keeperbound recharge. Only a visible, exact relic and an already-owned pass qualify.
internal sealed partial class ReadonlySession
{
    internal long Inventory(){long inv=PathOf(gui,"backpack","inventory");return inv!=0 && Flag(inv,"Visible")?inv:0;}
    internal bool HasPass(){
        string name=Name(player);
        return name.Length>0 && PathOf(world,"PlayerStats",name,"T",name,"Gamepasses","1359918468")!=0;
    }
    internal double KeeperPower(){
        long meter=PathOf(gui,"backpack","hotbar","Folder","Frame","powerbar");
        if(meter==0 || !Flag(meter,"Visible"))return -1;
        string label=GuiText(PathOf(meter,"bar","powerLabel"));
        Match m=Regex.Match(label,@"^\s*(\d+(?:\.\d+)?)%\s*Power\s*$",RegexOptions.IgnoreCase);
        Require(m.Success,"Keeperbound power unavailable.");
        double value=Double.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture);
        Require(value>=0 && value<=100,"Invalid Keeperbound power.");
        return value;
    }
    internal PointF RechargePoint(int step,string relic){
        long inv=Inventory(),button=0;
        Require(HasPass(),"Enchant Anywhere ownership not verified.");
        Bounds b;
        if(step==0){
            long grid=Child(inv,"itemContainer");
            Bounds area;
            Require(VisibleBounds(grid,out area),"Inventory grid unavailable.");
            foreach(long tile in Children(grid)){
                if(Name(tile)!="ItemTemplate" || !VisibleBounds(tile,out b))continue;
                string name=Regex.Replace(GuiText(Child(tile,"ItemName")),"<[^>]+>","").Trim();
                if(name!=relic || !Inside(area,new PointF((float)b.Center,(float)(b.Y+b.Height/2))))continue;
                button=tile;break;
            }
        }else if(step==1){
            Require(Equipped()==relic,"Selected relic not equipped.");
            button=PathOf(inv,"TopButtons","Enchant");
        }else if(step==2){
            long dialog=Child(inv,"Confirmation");
            Require(Equipped()==relic && dialog!=0 && Flag(dialog,"Visible") &&
                GuiText(Child(dialog,"Title")).Trim().Equals("Enchant your Rod",StringComparison.OrdinalIgnoreCase),
                "Enchant confirmation not verified.");
            button=Child(dialog,"Confirm");
        }else{
            long prompt=PathOf(gui,"PromptConfirmation","Frame");
            if(prompt==0 || !Flag(prompt,"Visible")) return PointF.Empty;
            Require(GuiText(Child(prompt,"Header")).Trim()=="The Keepers Await","Unexpected prompt.");
            foreach(long option in Children(Child(prompt,"Options")))
                if(GuiText(Child(option,"Label")).Trim()=="[Enchant Fishing Rod]"){button=option;break;}
        }
        Require(VisibleBounds(button,out b),step==0?"No visible exact "+relic+" tile.":"Missing recharge control.");
        return new PointF((float)b.Center,(float)(b.Y+b.Height/2));
    }
}
internal sealed partial class FishingRun
{
    static readonly string[] Relics={"Enchant Relic","Exalted Relic","Crested Relic","Dune Relic",
        "Invincible Relic","Song of the Deep","Cosmic Relic","Empyrean Relic"};
    long nextRecharge;
    void Recharge(ReadonlySession s){
        double power=s.KeeperPower();
        nextRecharge=clock.ElapsedMilliseconds+1000;
        if(power<0 || power>cfg["recharge-low"] || power>=cfg["recharge-high"]) return;
        if(!s.HasPass())throw new InvalidOperationException("Enchant Anywhere ownership not verified.");
        ushort slot=s.Slot(s.Rod);
        string relic=Relics[(int)cfg["recharge-relic"]];
        while(power<cfg["recharge-high"]){
            Report("Recharging "+power+"%",s.Rod,-1,-1,true);
            s.ValidateFrame();s.CheckTyping();Tap(71,34);Pause(600);
            SearchRelic(s,relic);
            for(int i=0;i<4;i++){
                s.ValidateFrame(false,false,true);s.CheckTyping();
                PointF pos=s.RechargePoint(i,relic);
                if(pos.IsEmpty)break;
                PointAt(s,pos);Pause(80);s.ValidateFrame(false,false,true);
                if(s.RechargePoint(i,relic)!=pos)throw new InvalidOperationException("Recharge control moved.");
                Click();Pause(i>=2?1000:550);
            }
            if(s.Inventory()!=0){s.CheckTyping();Tap(71,34);Pause(500);}
            s.ValidateFrame(false);
            if(s.Equipped()!=s.Rod)SelectItem(s,s.Rod,slot);
            s.ValidateFrame();PointAt(s,PointF.Empty);
            double previous=power;
            long end=clock.ElapsedMilliseconds+4000;
            do{Pause(150);s.ValidateFrame();power=s.KeeperPower();}while(power<=previous && clock.ElapsedMilliseconds<end);
            if(power<=previous)throw new InvalidOperationException("Recharge gain not confirmed. No further relics used.");
        }
        nextRecharge=clock.ElapsedMilliseconds+1000;
    }
}









internal sealed partial class ReadonlySession
{
    internal static string AltarText(string value){
        return Regex.Replace(Regex.Replace(value??"","<[^>]+>",""),@"\s+"," ").Trim();
    }
    internal static string ParseAltar(string header,string body,string relic,out string current){
        var h=Regex.Match(AltarText(header),@"^Would you like to enchant your (.+?) using "+Regex.Escape(relic)+@" \u00d71\?$");
        var b=Regex.Match(AltarText(body),"^Your current "+(relic=="Cosmic Relic"?"secondary":"primary")+@" enchantment, ([A-Za-z ]+), will be replaced\. This action cannot be undone\.$");
        if(!h.Success || !b.Success)throw new InvalidOperationException("Cannot verify rod, relic or current enchant.");
        current=b.Groups[1].Value;
        return h.Groups[1].Value;
    }
    internal long AltarDialog(){
        long panel=PathOf(gui,"hud","safezone","EnchantConfirm");
        return panel!=0 && Flag(panel,"Visible")?panel:0;
    }
    internal PointF AltarButton(string relic,out string rod,out string current){
        ValidateFrame(false);CheckTyping();
        Require(Equipped()==relic,"Equip "+relic+" at the altar.");
        long panel=AltarDialog();
        Require(panel!=0,"Enchant confirmation closed.");
        rod=ParseAltar(GuiText(Child(panel,"header")),GuiText(Child(panel,"body")),relic,out current);
        long button=Child(panel,"enchantButton");
        Bounds b;
        Require(VisibleBounds(button,out b) && AltarText(GuiText(Child(button,"Label")))=="Enchant","Enchant button unavailable.");
        return new PointF((float)b.Center,(float)(b.Y+b.Height/2));
    }
    internal string AltarResult(){
        long label=PathOf(gui,"hud","NewEnchantNotify");
        if(label==0 || !Flag(label,"Visible"))return "";
        string name=AltarText(GuiText(label));
        foreach(string key in new[]{"exalted1","exalted2"}){
            long child=Child(label,key);
            if(child!=0 && Flag(child,"Visible")){
                string other=AltarText(GuiText(child));
                if(other=="")continue;
                Require(name=="" || String.Equals(name,other,StringComparison.OrdinalIgnoreCase),"Conflicting enchant results.");
                name=other;
            }
        }
        return name;
    }
}
internal sealed partial class FishingRun
{
    internal string AltarRelic,AltarTarget;
    internal bool Enchanting {get{return AltarRelic!=null;}}
    void RunAltar(ReadonlySession s){
        if(cfg["passive"]!=0 || String.IsNullOrWhiteSpace(AltarTarget) ||
           Array.IndexOf(new[]{"Enchant Relic","Exalted Relic","Cosmic Relic"},AltarRelic)<0)
            throw new InvalidOperationException("Check Auto Enchant settings.");
        string locked=null,last="";
        for(long i=0;;i++){
            Guard();s.ValidateFrame(false);s.CheckTyping();
            if(s.Equipped()!=AltarRelic)throw new InvalidOperationException("Equip "+AltarRelic+" at the altar.");
            Report("Enchant attempt "+(i+1),locked??AltarRelic,-1,-1,true);
            // The last result may overlap the next altar prompt.
            long end,nextTap=0;
            while(s.AltarDialog()==0){
                
                if(clock.ElapsedMilliseconds>=nextTap){
                    s.CheckTyping();
                    if(s.Equipped()!=AltarRelic || GetAsyncKeyState(69)<0)throw new InvalidOperationException("Check relic and release E.");
                    Tap(69,18);
                    TraceStage("Altar E tap, roll "+(i+1));
                    nextTap=clock.ElapsedMilliseconds+80;
                }
                Pause(20);s.ValidateFrame(false);
            }
            Pause(65);
            string rod,current;
            PointF point=s.AltarButton(AltarRelic,out rod,out current);
            if(locked==null)locked=rod;
            if(rod!=locked)throw new InvalidOperationException("Rod changed.");
            if(String.Equals(current,AltarTarget,StringComparison.OrdinalIgnoreCase)){finalStatus="Already enchanted: "+current;return;}
            if(last!="" && !String.Equals(current,last,StringComparison.OrdinalIgnoreCase))TraceStage("Updated menu enchant: "+current);
            long dialog=s.AltarDialog();
            string stale="";
            for(long click=1;;click++){
                if(s.AltarDialog()==0)break;
                if(s.AltarDialog()!=dialog)throw new InvalidOperationException("Altar dialog replaced.");
                bool closed=false;
                for(int attempt=0;;attempt++){
                    MovePointer(ScreenTarget(s,point),true);Pause(20);
                    s.ValidateFrame(false);
                    if(s.AltarDialog()==0){closed=true;break;}
                    string check,prior;
                    PointF next=s.AltarButton(AltarRelic,out check,out prior);
                    if(check!=locked || dialog==0 || s.AltarDialog()!=dialog)throw new InvalidOperationException("Altar or rod changed before enchant.");
                    if(String.Equals(prior,AltarTarget,StringComparison.OrdinalIgnoreCase)){finalStatus="Found "+prior;return;}
                    if(prior!=current){current=prior;point=next;Pause(75);continue;}
                    stale=s.AltarResult();
                    if(stale!="" && !String.Equals(stale,current,StringComparison.OrdinalIgnoreCase))
                        {
                        if(String.Equals(stale,AltarTarget,StringComparison.OrdinalIgnoreCase)){finalStatus="Found "+stale;return;}
                        Pause(100);continue;
                    }
                    if(GetAsyncKeyState(1)<0)throw new InvalidOperationException("Release left mouse before enchanting.");
                    Point center=ScreenTarget(s,next);
                    if(Math.Abs(center.X-targetPoint.X)<=3 && Math.Abs(center.Y-targetPoint.Y)<=3)break;
                    TraceStage("Enchant button moved from "+targetPoint+" to "+center);
                    if(attempt%12==11)Pause(80);
                    point=next;
                }
                if(closed || s.AltarDialog()==0)break;
                if(s.AltarDialog()!=dialog)throw new InvalidOperationException("Altar dialog replaced.");
                VerifyPointer();Mouse(true);
                if(!held)throw new InvalidOperationException("Release left mouse before enchanting.");
                try{Pause(45);VerifyPointer();}finally{Mouse(false);}
                TraceStage("Altar "+locked+" "+AltarRelic+" roll "+(i+1)+" click "+click+" at "+targetPoint);
                end=clock.ElapsedMilliseconds+25;
                while(s.AltarDialog()==dialog && clock.ElapsedMilliseconds<end){
                    Pause(12);s.ValidateFrame(false);
                }
                if(s.AltarDialog()==0)break;
                if(s.AltarDialog()!=dialog)throw new InvalidOperationException("Enchant click not confirmed. Check altar dialog.");
                if(click%10==0)TraceStage("Altar dialog still open; verifying before retry");
            }
            TraceStage("Altar dialog closed; checking result and reopening");
            nextTap=0;
            
            long menuSince=-1,menuId=0,nextLog=0;
            string candidate="",menuValue="";
            while(true){
                Pause(25);s.ValidateFrame(false);
                long now=clock.ElapsedMilliseconds;
                
                string result=s.AltarResult();

                // A delayed banner can belong to an earlier roll. Only use it to stop.
                if(result!="" && candidate==result && String.Equals(result,AltarTarget,StringComparison.OrdinalIgnoreCase)){
                    last=result;break;
                }
                candidate=result;
                long visibleMenu=s.AltarDialog();
                if(now>=nextLog){
                    TraceStage("Altar wait: menu="+(visibleMenu!=0)+" held="+s.Equipped()+" banner="+result+" previous="+current);
                    nextLog=now+1500;
                }
                if(visibleMenu==0){
                    menuId=0;menuValue="";
                    if(now>=nextTap && s.Equipped()==AltarRelic){
                        s.CheckTyping();
                        if(GetAsyncKeyState(69)>=0 && s.AltarDialog()==0)Tap(69,18);
                        nextTap=now+80;
                    }
                    continue;
                }
                if(menuId!=visibleMenu){
                    menuId=visibleMenu;menuSince=now;menuValue="";continue;
                }
                if(now-menuSince<65)continue;
                string nextRod,observed;
                s.AltarButton(AltarRelic,out nextRod,out observed);
                if(nextRod!=locked)throw new InvalidOperationException("Rod changed after roll.");
                if(String.Equals(observed,AltarTarget,StringComparison.OrdinalIgnoreCase)){last=observed;break;}
                if(menuValue!=observed){menuValue=observed;menuSince=now;continue;}
                bool repeated=String.Equals(observed,current,StringComparison.OrdinalIgnoreCase);
                if(repeated && now-menuSince<150)continue;
                if(result!="" && !String.Equals(result,observed,StringComparison.OrdinalIgnoreCase))continue;
                last=observed;
                TraceStage(repeated?"Reopened menu confirmed same enchant":"New enchant confirmed by altar menu");
                break;
            }
            TraceStage("Altar result: "+last);
            if(String.Equals(last,AltarTarget,StringComparison.OrdinalIgnoreCase)){
                finalStatus="Found "+last+" after "+(i+1)+" attempts";return;
            }
        }
    }
}
