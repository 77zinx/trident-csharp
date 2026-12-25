/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// SPDX-License-Identifier: AGPL-3.0-only
// Adapted from OpenMacro XTernal Fish.ahk, Copyright (c) 2026 (@anorexc).
// See Resources/NOTICE.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

internal sealed partial class ReadonlySession
{
    bool fishing;
    long root, player, gui, character, part, tool, playersService, world;
    internal string Rod;
    internal bool RodEquipped(){
        return tool!=0 && Children(character).Contains(tool) && MemberPointer(tool,"Instance.Parent")==character
            && Class(tool)=="Tool" && Name(tool)==Rod;
    }
    internal void AttachFishing(long model, long players, long workspace,bool appraisal)
    {
        fishing = true;
        foreach (string key in new[]{"Player.LocalPlayer","GuiObject.Size","GuiObject.Position",
            "GuiObject.ScreenGui_Enabled","GuiObject.Visible"})
            Require(Field(key)>0 && Field(key)<65536, "Invalid fishing offset: "+key);
        root=model; playersService=players; world=workspace;
        Require(Field("Instance.Parent")>0,"Missing Instance.Parent.");
        player=MemberPointer(players,"Player.LocalPlayer");
        gui=ChildClass(player,"PlayerGui");
        string name=Name(player);
        Require(gui!=0 && name.Length>0,"Player GUI unavailable.");
        character=Child(workspace,name);
        part=Child(character,"HumanoidRootPart");
        tool=ChildClass(character,"Tool");
        Rod=Name(tool);
        Require(part!=0,"Character not ready. Wait for it to load, then Reattach.");
        if(appraisal)return;
        if(tool==0 || IsTotem(Rod) || (RodName(Rod)=="" && KnownRodInBar())){
            tool=0;Rod="";
            return;
        }
        ConfigureRod();
    }
    bool KnownRodInBar(){
        var snapshot=new ProbeResult();
        ScanHotbar(gui,"",snapshot);
        return !String.IsNullOrEmpty(snapshot.rod);
    }
    internal bool RefreshRod(){
        long candidate=ChildClass(character,"Tool");
        if(candidate==0)return false;
        string name=Name(candidate);
        if(name.Length==0 || IsTotem(name) || (RodName(name)=="" && KnownRodInBar()) || MemberPointer(candidate,"Instance.Parent")!=character)return false;
        tool=candidate;Rod=name;
        ConfigureRod();
        return true;
    }
    void ConfigureRod(){
        ResetSpecial();
        string kind=CleanItem(Rod).ToLowerInvariant();
        dream=kind.Contains("dreambreaker"); requiem=kind.Contains("requiem");
        pinion=kind.Contains("pinion"); fairy=kind.Contains("black fairy");
        halibut=kind.Contains("halibut harpoon");
        tranquility=kind.Contains("tranquility"); lullaby=kind.Contains("lullaby"); oppressor=kind.Contains("oppressor");
        bellona=kind.Contains("bellona") || kind.Contains("waraxe"); stellar=kind.Contains("stellarwave");
        if(bellona) return;
        if(stellar) Require(Field("GuiObject.Image")>0,"Missing zodiac image offset.");
        if(lullaby) Require(Field("GuiObject.Rotation")>0,"Missing ticker rotation offset.");
        if(tranquility || lullaby || dream || requiem || pinion) return;
        if(halibut || fairy || oppressor || stellar){
            foreach(string key in new[]{"GuiBase2D.AbsolutePosition","GuiBase2D.AbsoluteSize"})
                Require(Field(key)>0 && Field(key)<65536,"Invalid rod offset: "+key);

            return;
        }
        if(RodName(Rod).Length==0){
            string fallback=FindRod(playersService,world);
            Require(CleanItem(Rod).Length>0 && CleanItem(Rod).Equals(fallback,StringComparison.OrdinalIgnoreCase),
                "Equip the hotbar rod first. Current tool: "+Rod);
        }
    }
    static void Require(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException(reason);
    }
    internal void ValidateFrame(bool rodRequired=true,bool aquariumAllowed=false,bool inventoryAllowed=false)
    {
        timer.Restart();
        readsLeft=18000;
        Require(ResolveRoot()==root,"Roblox session changed. Press Reattach.");
        Require(BitConverter.ToInt64(Read(MemberAddress(root,"DataModel.GameId"),8),0)==FischUniverse,
            "Fisch session changed. Press Reattach.");
        Require(MemberPointer(playersService,"Player.LocalPlayer")==player,"Local player changed. Press Reattach.");
        Require(MemberPointer(character,"Instance.Parent")==world,"Character left the workspace. Press Reattach.");
        Require(MemberPointer(gui,"Instance.Parent")==player && Class(gui)=="PlayerGui",
            "Player interface changed. Press Reattach.");
        Require(MemberPointer(part,"Instance.Parent")==character && Name(part)=="HumanoidRootPart",
            "Character root changed. Press Reattach.");
        // A transient tool inserted before the equipped rod must not change the binding.
        if(rodRequired){
            Require(MemberPointer(tool,"Instance.Parent")==character,
                "Attached rod is no longer equipped. Equip a rod and start again.");
            Require(Class(tool)=="Tool" && Name(tool)==Rod,"Rod changed during an add-on. Start again with your rod equipped.");
        }
        Require(aquariumAllowed || Aquarium()==0,"Close the aquarium before fishing.");
        long inventory=Child(Child(gui,"backpack"),"inventory");
        Require(inventoryAllowed || inventory==0 || !Flag(inventory,"Visible"),"Inventory open.");
    }
    bool Flag(long obj,string key)
    {
        byte b=Read(MemberAddress(obj,"GuiObject."+key),1)[0];
        Require(b<=1,"Invalid GUI flag: "+key);
        return b==1;
    }
    double Scale(long obj,string key,int axis=0)
    {
        double x=BitConverter.ToSingle(Read(MemberAddress(obj,"GuiObject."+key)+axis,4),0);
        Require(x>=(key=="Size"?0:-0.2) && x<=1.2,"Invalid GUI "+key);
        return x;
    }
    long PowerFrame(long parent)
    {
        if(parent==0) return 0;
        var pending=new Queue<long>();
        pending.Enqueue(parent);
        while(pending.Count>0){
            long current=pending.Dequeue();
            if(Name(current)=="bar" && Class(current)=="Frame") return current;
            foreach(long child in Children(current)) pending.Enqueue(child);
        }
        return 0;
    }
    internal double Power()
    {
        long bar=PowerFrame(Child(part,"power"));
        return bar==0 ? -1 : Math.Min(100,Scale(bar,"Size",8)*100);
    }
    internal bool Reel(out double fish,out double bar,out double progress)
    {
        Marker=0;
        fish=bar=progress=-1;
        if(bellona) return DualReel(out progress);
        if(tranquility) return Rhythm(out progress);
        long reel=Child(gui,"reel");
        if(reel==0 || !Flag(reel,"ScreenGui_Enabled")) return false;
        long track=Child(reel,"bar"), target=Child(track,"fish"), slider=Child(track,"playerbar");
        long fill=Child(Child(track,"progress"),"bar");
        if(lullaby){
            long ticker=Child(Child(Child(track,"Details"),"Metronome"),"Ticker");
            if(ticker==0 || !Flag(ticker,"Visible")) return false;
            rotation=BitConverter.ToSingle(Read(MemberAddress(ticker,"GuiObject.Rotation"),4),0);
            if(fill!=0) progress=Scale(fill,"Size")*100;
            return true;
        }
        if(target==0 || slider==0 || fill==0) return true; // UI still assembling
        fish=Scale(target,"Position")+Scale(target,"Size")/2;
        if(oppressor) fish=OppressorTarget(track,target,slider,fish);
        if(halibut) fish=HalibutTarget(track,target,slider,fish);
        bar=Scale(slider,"Position");
        trackNow=track;
        if(pinion) fish=NoteTarget(track,slider,fish,bar);
        progress=Math.Min(100,Scale(fill,"Size")*100);
        return true;
    }
}

internal sealed class StandardController
{
    readonly Dictionary<string,double> cfg;
    double lastFish,lastBar,accumulator;
    bool initialized;
    internal StandardController(Dictionary<string,double> settings){ cfg=settings; }
    long previousMarker,previousSample,settleUntil;
    internal bool Steer(double fish,double bar,long marker,long now)
    {
        // Only Halibut warnings and Oppressor projectiles supply a marker.
        bool returning=previousMarker!=0 && marker==0;
        if(previousMarker!=marker) lastFish=fish;
        if(marker!=0)settleUntil=0;
        if(returning)settleUntil=now+550;
        long dt=now-previousSample;
        previousSample=now;
        previousMarker=marker;
        double edge=cfg["edge_boundary"];
        if(initialized && now<settleUntil && dt>0 && dt<=100 &&
           bar>=edge && bar<=1-edge && Math.Abs(fish-bar)<=0.14){
            // Normalize movement to a 16 ms frame, including the parry key hold.
            double scale=16.0/Math.Max(8L,dt);
            double velocity=(bar-lastBar)*scale;
            double targetSpeed=(fish-lastFish)*scale;
            double error=fish-bar;
            double tolerance=Math.Min(0.008,cfg["close_threshold"]);
            double correction=Math.Sign(error)*Math.Max(0,Math.Abs(error)-tolerance);
            lastBar=bar;lastFish=fish;
            double duty=cfg["neutral_duty_cycle"]+6*correction-70*velocity+
                Math.Max(-0.18,Math.Min(0.18,30*targetSpeed));
            return Pulse(duty);
        }
        return Update(fish,bar);
    }
    internal bool Update(double fish,double bar)
    {
        double v=initialized?bar-lastBar:0, fv=initialized?fish-lastFish:0;
        lastBar=bar; lastFish=fish; initialized=true;
        double edge=cfg["edge_boundary"];
        if(bar<edge) return true;
        if(bar>1-edge) return false;
        double error=fish-bar, remaining=Math.Max(0,Math.Abs(error)-cfg["close_threshold"]);
        double brake=Math.Abs(v)*8;
        bool slowing=error*v>0 && brake>=remaining;
        if(remaining>0 && error*(error-v*cfg["prediction_strength"])>0 && !slowing)
            return error>0;
        double duty=cfg["neutral_duty_cycle"];
        if(slowing){
            double urgency=1-remaining/brake;
            duty+=(error>0?-duty:1-duty)*urgency;
        }else{
            duty+=cfg["proportional_gain"]*error+cfg["derivative_gain"]*fv-cfg["velocity_damping"]*v;
        }
        return Pulse(duty);
    }
    bool Pulse(double duty){
        accumulator+=Math.Max(0,Math.Min(1,duty));
        if(accumulator<1) return false;
        accumulator--;
        return true;
    }
}
internal sealed partial class FishingRun
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
    struct Rect { public int left,top,right,bottom; }
    readonly ManualResetEvent cancel=new ManualResetEvent(false);
    readonly Dictionary<string,double> cfg;
    readonly Action<object> publish;
    readonly Stopwatch clock=Stopwatch.StartNew();
    IntPtr window;
    int pid;
    internal FishingSession Stats;
    bool held;
    long changed=-100000000;
    internal FishingRun(Dictionary<string,double> options,Action<object> output)
    {
        cfg=options; publish=output;
    }
    string stopSource;
    internal void Stop(string source){
        Interlocked.CompareExchange(ref stopSource,source,null);
        cancel.Set();
    }
    internal void Dispose(){ cancel.Dispose(); }
    bool SameWindow(){
        int owner;
        return window!=IntPtr.Zero && GetWindowThreadProcessId(window,out owner)!=0 && owner==pid;
    }
    internal Func<string[]> SessionActions;
    void Guard(){
        if(SessionActions==null || SessionActions()==null)throw new InvalidOperationException("License session ended.");
        if(cancel.WaitOne(0)) throw new OperationCanceledException();
        if(!SameWindow() || GetForegroundWindow()!=window)
            throw new InvalidOperationException("Roblox lost focus or closed.");
    }
    void Report(string phase,string rod,double power,double progress,bool running){
        if(running)TraceStage(phase);
        else log.Finish(phase=="Stopped" && stopSource!=null?"Stopped by "+stopSource:phase);
        publish(new FishingSnapshot{appraisal=Appraisal,profile=Profile,totemFailure=TotemFailure,totemState=cfg["totems-enabled"]==0?"Off":UsingTotems?"Using":"Enabled",elapsed=Stats.Uptime.Elapsed,window=window,timeouts=Stats.Timeouts,totems=Stats.Totems,phase=phase,rod=rod,power=power,progress=progress,running=running,caught=Stats.Caught,lost=Stats.Lost});
    }

    internal static string NextPreCastAction(string[] schedule,bool totems,bool recharge,bool aquarium){
        if(schedule==null || schedule.Length!=8)throw new InvalidOperationException("Missing session policy.");
        return schedule[(totems?1:0)|(recharge?2:0)|(aquarium?4:0)];
    }
    internal void Run(string folder){
        string reason="Stopped";
        TraceStage(DateTime.Now.ToString("yyyy-MM-dd")+" "+(cfg["passive"]==1?"Starting passive, aquarium skipped":
            "Starting active, aquarium "+(cfg["aquarium-enabled"]==1?"enabled":"disabled")));
        try{
            ProbeResult result=ConnectionProbe.Run(folder,Loop,Appraisal || Enchanting);
            if(finalStatus!=null) reason=finalStatus;
            if(!result.verified) reason=result.status+" — "+result.detail;
        }catch(OperationCanceledException){}
        catch(Exception e){reason=e.Message;}
        finally{
            try{Mouse(false);}catch(Exception e){reason+=" | Mouse release: "+e.Message;}
            try{Right(false);}catch(Exception e){reason+=" | Right release: "+e.Message;}
            Report(reason,"",-1,-1,false);
        }
    }
    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint code,uint kind);
    void EquipStartingRod(ReadonlySession session){
        session.ValidateFrame(false);
        if(session.RodEquipped() || session.RefreshRod())return;
        double key;
        if(!cfg.ContainsKey("auto-equip") || cfg["auto-equip"]!=1)
            throw new InvalidOperationException("Equip your rod or enable Auto-equip rod.");
        if(!cfg.TryGetValue("equip-key",out key) || key!=Math.Truncate(key) ||
           !(key>=65 && key<=90 || key>=48 && key<=57))
            throw new InvalidOperationException("Choose a rod equip key.");
        session.CheckTyping();
        Guard();
        Report("Equipping rod with "+(char)key,"",-1,-1,true);
        ushort scan=(ushort)MapVirtualKey((uint)key,0);
        if(scan==0)throw new InvalidOperationException("Rod key unavailable.");
        PressGameKey((ushort)key,scan);
        long until=clock.ElapsedMilliseconds+2500;
        do{
            Pause(60);
            session.ValidateFrame(false);
            if(session.RefreshRod()){
                session.ValidateFrame();
                TraceStage("Rod equipped: "+session.Rod);
                return;
            }
        }while(clock.ElapsedMilliseconds<until);
        throw new InvalidOperationException("Rod not equipped. Check your equip key ("+(char)key+").");
    }
    void Loop(Process process,ReadonlySession session){

        pid=process.Id; window=process.MainWindowHandle;
        if(!SameWindow()) throw new InvalidOperationException("Roblox window unavailable.");
        TraceStage("Attached: "+session.Rod);
        Report("Focus Roblox within 10 seconds",session.Rod,-1,-1,true);
        long deadline=clock.ElapsedMilliseconds+10000;
        while(GetForegroundWindow()!=window && clock.ElapsedMilliseconds<deadline && !cancel.WaitOne(25)){}
        Guard();
        if(Enchanting){RunAltar(session);return;}
        if(Appraisal){WatchMutation(session);return;}
        EquipStartingRod(session);
        bool passive=cfg["passive"]==1, armed=false, complete=false;
        string idle=passive?"Waiting for manual cast":"Preparing";
        string phase=idle;
        long since=clock.ElapsedMilliseconds, missing=-1, lastShake=-100000000, report=-100, partial=-1;
        double timeout=cfg["cast-timeout"]*1000;
        StandardController controller=null;
        bool pressed=false,clicked=false;
        long released=-10000;
        string lastShakeState="";
        int retryDelay=100;
        while(!cancel.WaitOne(0)){
            bool addon=false;
            try{
                Guard();
                long start=clock.ElapsedMilliseconds;
                session.ValidateFrame(false);
                if(!session.RodEquipped()){
                    Mouse(false);Right(false);
                    Report("Waiting for rod","",-1,-1,true);
                    long rodWaitStart=clock.ElapsedMilliseconds;
                    do{
                        Pause(clock.ElapsedMilliseconds-rodWaitStart<5000 ? 120 : 500);
                        Guard();
                        session.ValidateFrame(false);
                        if(clock.ElapsedMilliseconds-rodWaitStart>=30000)throw new TimeoutException("No rod detected for 30 seconds. Equip a rod and start again.");
                    }while(!session.RefreshRod());
                    session.ValidateFrame();
                    Guard();
                    idle=passive?"Waiting for manual cast":"Preparing";
                    phase=idle; since=clock.ElapsedMilliseconds;
                    controller=leftControl=rightControl=null;
                    leftDone=rightDone=pressed=clicked=complete=armed=false;
                    partial=missing=-1; released=-10000;lastShake=-100000000;lastShakeState="";
                    Report("Rod detected",session.Rod,-1,-1,true);
                    continue;
                }
                double fish,bar,progress,power=-1;
                bool visible=session.Reel(out fish,out bar,out progress);
                long now=clock.ElapsedMilliseconds;
                if(clock.ElapsedMilliseconds-start>250) throw new TimeoutException("Fishing reads stalled.");
                Guard();
                if(session.stellar && phase=="Reeling" && progress<0) visible=false;
                if(!visible) partial=-1;
                if(visible && phase!="Reeling" && progress>=0) TraceStage("Reel bars verified");
                if(visible && progress<0 && !complete){
                    Mouse(false);
                    if(partial<0) partial=now;
                    if(now-partial>500) throw new InvalidOperationException("Incomplete reel UI.");
                }else if(visible){
                    partial=missing=-1;
                    if(phase!="Reeling"){
                        pressed=false; released=-10000; Mouse(false); controller=new StandardController(cfg); phase="Reeling"; since=now;
                    }
                    if(session.bellona) complete=BalanceBoth(session,now);
                    else complete |= progress>=cfg["completion"];
                    if(complete) Mouse(false);
                    else if(session.bellona){ /* BalanceBoth already processed both sides. */ }
                    else if(session.tranquility){Mouse(false); session.PlayLanes(now,Tap);}
                    else if(session.lullaby){
                        bool hit=ReadonlySession.InWindow(session.rotation,(int)cfg["lullaby"]);
                        if(hit && !clicked){
                            session.CheckTyping(); Mouse(true); cancel.WaitOne(30); Mouse(false);
                        }
                        clicked=hit;
                    }else {
                        if(session.stellar && ZodiacClick(session)){
                            // The sign animation takes several frames. Resume on current reel data.
                            if(!session.Reel(out fish,out bar,out progress) || progress<0) continue;
                            if(progress>=cfg["completion"]){complete=true;continue;}
                            now=clock.ElapsedMilliseconds;
                            Guard();
                        }
                        bool down=controller.Steer(fish,bar,session.Marker,now);
                        if(session.dream && progress>=40) down=!down;
                        if(session.parry || (session.fairy && session.FairyShift(now))){session.CheckTyping();Tap(0xa0,42);}
                        if(now-changed>=(session.requiem?165:cfg["fishing-delay"])) {if(down && !held) session.CheckTyping(); Mouse(down);}
                    }
                    if(now-since>180000) throw new TimeoutException("Reel timed out.");
                }else if(phase=="Reeling"){
                    Mouse(false); Right(false);
                    if(missing<0){
                        missing=now;
                        if(session.stellar && !complete){
                            controller=new StandardController(cfg);
                            TraceStage("Stellarwave waiting for reel UI");
                        }
                    }
                    if(now-missing>=(session.stellar && !complete?1800:100)){
                        leftDone=rightDone=false;leftControl=rightControl=null;
                        clicked=false;session.ResetSpecial(); if(complete) Stats.Caught++; else Stats.Lost++;
                        phase=idle; since=now; complete=armed=false; missing=-1;
                    }
                }else if(passive && phase==idle){
                    if(GetAsyncKeyState(1)<0){
                        pressed=true;
                        power=session.Power();
                        if(power>=0 && !armed)TraceStage("Manual power bar detected");
                        armed |= power>=0;
                        
                    }else{
                        if(pressed){pressed=false;released=now;TraceStage(armed?"Manual cast released":"Released without power reading");}
                        if(armed || (now-released<3000 && session.ShakeState()=="shake UI active")){
                            lastShakeState="";
                            armed=false; released=-10000; phase="Waiting for bite"; since=now;
                        }
                    }
                }else if(phase==idle){
                    if(now-since>=cfg["pre-cast"]){
                        if(GetAsyncKeyState(1)<0 || session.Power()>=0)
                            throw new InvalidOperationException("Finish the current cast before starting.");
                        string action=NextPreCastAction(SessionActions(),cfg["totems-enabled"]==1 && now>=nextTotem,
                            cfg["recharge-enabled"]==1 && now>=nextRecharge,
                            cfg["aquarium-enabled"]==1 && Stats.AquariumDue(cfg["aquarium-minutes"],DateTime.UtcNow));
                        if(action=="totems"){
                            addon=true; UsingTotems=true;
                            try{RunTotems(session);}
                            catch(OperationCanceledException){throw;}
                            catch{TotemFailure=true;throw;}
                            finally{UsingTotems=false;}
                            continue;
                        }
                        if(action=="aquarium"){addon=true; Feed(session);continue;}
                        if(action=="recharge"){addon=true; Recharge(session);continue;}
                        session.CheckTyping(); Guard(); Mouse(true); if(!held)throw new InvalidOperationException("Release the mouse before casting."); phase="Casting"; since=now;
                    }
                }else if(phase=="Casting"){
                    power=session.Power();
                    if(power>=cfg["power"]){
                        Mouse(false); lastShakeState=""; phase="Waiting for bite"; since=now;
                    }else if(now-since>=Math.Min(timeout,15000)){
                        Mouse(false);
                        Stats.Timeouts++;
                        if(power<0 || cfg["retry"]==0) throw new TimeoutException("Cast power not confirmed.");
                        phase=idle; since=now;
                    }
                }else if(now-since>=timeout){
                    Stats.Timeouts++;
                    if(!passive && cfg["retry"]==0) throw new TimeoutException("Bite timed out.");
                    phase=idle; since=now;
                }else if(now-since>=cfg["post-cast"] && now-lastShake>=cfg["shake"]){
                    string shake=session.ShakeState();
                    if(shake!=lastShakeState){TraceStage(shake);lastShakeState=shake;}
                    if(shake=="shake UI active"){
                        session.CheckTyping();
                        Tap(13,28);
                        phase="Shaking / waiting for bite";
                    }
                    lastShake=now;
                }
                retryDelay=100;
                if(held && now-changed>15000) throw new TimeoutException("Mouse hold limit reached.");
                if(now-report>=80){Report(pressed?(armed?"Charging":"Checking cast power"):phase,session.Rod,power,progress,true); report=now;}
                int interval=(int)cfg["update_rate"];
                if(session.stellar && phase=="Reeling") interval=Math.Min(interval,8);
                cancel.WaitOne(Math.Max(1,interval-(int)(clock.ElapsedMilliseconds-start)));
            }catch(UnstableChildrenException){
                // Never replay a purchase or tool action after an ambiguous result.
                if(addon) throw;
                Mouse(false); Right(false);
                Guard();
                Report("Waiting for stable game UI",session.Rod,-1,-1,true);
                if(phase=="Casting"){
                    phase="Waiting for bite";
                    lastShakeState="";
                }
                if(phase=="Reeling") controller=new StandardController(cfg);
                leftControl=rightControl=null;
                partial=missing=-1;
                Pause(retryDelay);
                retryDelay=Math.Min(2000,retryDelay*2);
                since=clock.ElapsedMilliseconds;
                // The next iteration validates focus, session, rod and UI before input.
            }
        }
    }
}

// Adapted from TideHalibutController and TideHalibutDualCentre in TideAddon.ahk.
internal sealed partial class ReadonlySession
{
    bool halibut;
    internal long Marker { get; private set; }
    struct Bounds
    {
        internal double X,Y,Width,Height;
        internal double Center { get { return X+Width/2; } }
    }
    bool VisibleBounds(long obj,out Bounds result)
    {
        result=new Bounds();
        if(obj==0 || !Flag(obj,"Visible")) return false;
        byte[] pos=Read(MemberAddress(obj,"GuiBase2D.AbsolutePosition"),8);
        byte[] size=Read(MemberAddress(obj,"GuiBase2D.AbsoluteSize"),8);
        result.X=BitConverter.ToSingle(pos,0);
        double y=result.Y=BitConverter.ToSingle(pos,4);
        result.Width=BitConverter.ToSingle(size,0);
        result.Height=BitConverter.ToSingle(size,4);
        Require(Math.Abs(result.X)<=100000 && Math.Abs(y)<=100000 &&
            Math.Abs(result.Width)<=100000 && Math.Abs(result.Height)<=100000,
            "Invalid rod GUI bounds.");
        return result.Width>1 && result.Height>1;
    }
    internal static double DualCentre(double x,double width,double playerWidth,double fish,double marker)
    {
        if(width<=1 || playerWidth<=1) return -1;
        double half=Math.Min(width,playerWidth)/2;
        double left=Math.Max(x+half,Math.Max(fish,marker)-half);
        double right=Math.Min(x+width-half,Math.Min(fish,marker)+half);
        return left>right ? -1 : ((left+right)/2-x)/width;
    }
    double HalibutTarget(long track,long target,long slider,double fallback)
    {
        Bounds reel,playerBar,fish;
        if(!VisibleBounds(track,out reel) || !VisibleBounds(slider,out playerBar)
            || !VisibleBounds(target,out fish)) return fallback;
        double bestGap=double.MaxValue, desired=fallback;
        foreach(long child in Children(track)){
            if(Name(child)!="warningContainer" || !Flag(child,"Visible")) continue;
            Bounds warning;
            if(!VisibleBounds(Child(child,"warning"),out warning) ||
                warning.Width<=2 || warning.Height<=2) continue;
            double gap=Math.Abs(fish.Center-warning.Center);
            double joint=DualCentre(reel.X,reel.Width,playerBar.Width,fish.Center,warning.Center);
            if(joint<0 || gap>=bestGap) continue;
            bestGap=gap;
            Marker=child;
            desired=joint;
        }
        return desired;
    }
}








