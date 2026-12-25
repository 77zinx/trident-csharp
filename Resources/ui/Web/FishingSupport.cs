/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// SPDX-License-Identifier: AGPL-3.0-only
// Adapted from OpenMacro XTernal Fish.ahk and TideAddon.ahk. Copyright (c) 2026 (@anorexc).
using System;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

internal sealed partial class FishingRun
{
    // Win64 INPUT union. Mouse and keyboard payloads share the same storage.
    [StructLayout(LayoutKind.Explicit, Size=40)]
    struct Input {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public int dx;
        [FieldOffset(12)] public int dy;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(10)] public ushort scan;
        [FieldOffset(12)] public uint keyFlags;
        [FieldOffset(16)] public int wheelDelta;
        [FieldOffset(20)] public uint mouseFlags;
    }
    [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,Input[] inputs,int size);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr window,ref Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flags);
    static void Emit(params Input[] events){
        if(SendInput((uint)events.Length,events,40)!=events.Length)
            throw new InvalidOperationException("Windows rejected fishing input. Stopping.");
    }
    void Tap(ushort key,ushort scan){
        if(GetAsyncKeyState(key)<0) return;
        Input press=new Input{type=1,key=key,scan=scan}, release=press;
        release.keyFlags=2;
        Guard();
        uint sent=SendInput(2,new[]{press,release},40);
        if(sent==1) Emit(release);
        if(sent!=2) throw new InvalidOperationException("Windows rejected the fishing key.");
    }
    void CheckPointer(){
            Point p; Rect r;
            if(!GetCursorPos(out p) || GetAncestor(WindowFromPoint(p),2)!=window ||
               !ScreenToClient(window,ref p) || !GetClientRect(window,out r) ||
               p.X<0 || p.Y<0 || p.X>=r.right || p.Y>=r.bottom)
                throw new InvalidOperationException("Keep the pointer inside the Roblox play area.");
    }
    void Mouse(bool down){
        if(held==down) return;
        if(down){
            CheckPointer();
            if(GetAsyncKeyState(1)<0) return;
            Guard();
        }
        Emit(new Input{mouseFlags=down?2u:4u});
        held=down; changed=clock.ElapsedMilliseconds;
    }
    readonly FishingLog log=new FishingLog(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Resources"));
    void TraceStage(string stage){log.Stage(stage);}
}

internal sealed class FishingLog
{
    readonly string active,previous,stop;
    string last="";
    internal FishingLog(string folder){
        active=Path.Combine(folder,"Fishing.log");
        previous=Path.Combine(folder,"Fishing.previous.log");
        stop=Path.Combine(folder,"Fishing.last-stop.txt");
    }
    internal void Stage(string stage){
        if(stage==last)return;
        if(Write(stage,false))last=stage;
    }
    internal void Finish(string reason){
        Write("Run ended | "+reason+" | Last activity: "+last,true);
    }
    bool Write(string message,bool terminal){
        string line=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+message+Environment.NewLine;
        // Keep the latest outcome even after subsequent runs rotate the activity log.
        if(terminal){
            try{File.WriteAllText(stop,line);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        try{
            var file=new FileInfo(active);
            if(file.Exists && file.Length>=524288){
                // If the archive is locked, keep appending instead of dropping events.
                try{
                    File.Copy(active,previous,true);
                    File.WriteAllText(active,line);
                    return true;
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            File.AppendAllText(active,line);
            return true;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
}

internal sealed partial class ReadonlySession
{
    internal bool dream,requiem,pinion,fairy;
    internal long trackNow;
    long inputService;
    internal long FocusedInput(){
        if(inputService==0) inputService=ChildClass(root,"UserInputService");
        long state=MemberPointer(inputService,"UserInputService.WindowInputState");
        Require(state!=0 && Field("WindowInputState.CurrentTextBox")>0,"Cannot verify Roblox text input.");
        return MemberPointer(state,"WindowInputState.CurrentTextBox");
    }
    internal void CheckTyping(){
        Require(FocusedInput()==0,"Close Roblox chat before fishing.");
    }
    internal string ShakeState(){
        foreach(long child in Children(gui)){
            if(!String.Equals(Name(child),"shakeui",StringComparison.OrdinalIgnoreCase)) continue;
            if(!Flag(child,"ScreenGui_Enabled")) return "shake UI disabled";
            return "shake UI active";
        }
        return "no shake UI";
    }
    int notes;
    bool counted;
    internal double NoteTarget(long track,long slider,double fish,double bar){
        long container=Child(track,"noteContainer");
        double x=0,y=-31;
        foreach(string name in new[]{"note1","note2"}){
            long note=Child(container,name);
            if(note==0) continue;
            double sy=BitConverter.ToSingle(Read(MemberAddress(note,"GuiObject.Position")+8,4),0);
            if(sy>=-30 && sy<=.55 && sy>y){y=sy;x=Scale(note,"Position");}
        }
        if(y< -30) return fish;
        if(notes>=7) return x;
        double half=Scale(slider,"Size")/2;
        if(!counted && y>=-.8 && y<=.53){
            counted=true; notes=Math.Abs(x-bar)<=half+.1 ? notes+1 : 0;
        }
        if(y< -8) counted=false;
        double distance=Math.Abs(x-fish);
        if(y<=Math.Max(-22,-16.5-30*Math.Abs(x-bar)-10*distance)) return fish;
        if(distance>2*half) return x;
        return distance<=half ? fish : x-Math.Sign(x-fish)*half;
    }
    long token,seen,firedAt;
    bool fired;
    double previous;
    internal void ResetSpecial(){round=0;answered.Clear();parry=false;token=projectile=0;hit.Clear();notes=0;counted=false;fired=false;}
    internal bool FairyShift(long now){
        long skill=Child(trackNow,"skillcheck");
        Bounds area,knife,indicator;
        if(!VisibleBounds(skill,out area)){
            if(now-seen>120) token=0;
            return false;
        }
        long hint=Child(skill,"PC_Shift");
        if(hint==0 || !Flag(hint,"Visible") || !VisibleBounds(Child(skill,"Knife"),out knife)
           || !VisibleBounds(Child(skill,"Indicator"),out indicator)) return false;
        double d=(indicator.Center-knife.Center)/area.Width, old=previous;
        long dt=now-seen; seen=now; previous=d;
        if(token!=skill){token=skill; fired=false; return false;}
        if(fired && Math.Abs(old)<.20 && Math.Abs(d)>.26 && Math.Abs(d-old)>.22 && now-firedAt>140) fired=false;
        if(fired || dt<1 || dt>150) return false;
        double v=(d-old)/dt;
        if((Math.Abs(old)>Math.Abs(d)||old*d<0) && Math.Abs(v)>=.00004 &&
            Math.Abs(d)<=.065 && (Math.Abs(d+18*v)<=.024 || old*d<0)){
            fired=true; firedAt=now; return true;
        }
        return false;
    }
}

internal sealed class FishingOverlay : Form
{
    readonly Font heading=new Font("Segoe UI",10,FontStyle.Bold);
    readonly Font number=new Font("Segoe UI",15,FontStyle.Bold);
    readonly Font caption=new Font("Segoe UI",9);
    readonly Color accent=Color.FromArgb(120,217,212),muted=Color.FromArgb(168,188,195),ink=Color.FromArgb(237,243,243);
    FishingSnapshot current;
    internal static string FormatUptime(TimeSpan t){
        return String.Format("Uptime: {0:00}:{1:00}:{2:00}",(long)t.TotalHours,t.Minutes,t.Seconds);
    }
    Point drag;
    bool moved;
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Rectangle rect);
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var cp=base.CreateParams; cp.ExStyle|=0x08000080; return cp; }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
        base.WndProc(ref m);
    }
    public FishingOverlay(){
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual; DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None; BackColor=Color.FromArgb(16,25,30); ClientSize=new Size(400,132);
        using(var path=new GraphicsPath()){
            path.AddArc(0,0,24,24,180,90); path.AddArc(376,0,24,24,270,90);
            path.AddArc(376,108,24,24,0,90); path.AddArc(0,108,24,24,90,90);
            path.CloseFigure(); Region=new Region(path);
        }
        MouseDown+=(s,e)=>{drag=e.Location;};
        MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left){
            moved=true; Location=new Point(Left+e.X-drag.X,Top+e.Y-drag.Y);
        }};
    }
    internal void Display(FishingSnapshot data){
        if(!data.running){Hide();return;}
        if(!Visible && !moved){
            Rectangle bounds;
            if(!GetWindowRect(data.window,out bounds)) return;
            Location=new Point(bounds.X+24,bounds.Y+72);
        }
        if(Visible && data.SameOverlay(current))return;
        current=data;
        if(!Visible) Show();
        Invalidate();
    }
    static void Label(Graphics g,string text,Font font,Color color,int x,int y,int w,int h,bool right=false){
        var flags=TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
        if(right)flags|=TextFormatFlags.Right;
        TextRenderer.DrawText(g,text??"",font,new Rectangle(x,y,w,h),color,flags);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var d=current;
        if(d==null)return;
        Graphics g=e.Graphics;
        Label(g,"Trident",heading,accent,16,9,55,23);
        Label(g,d.rod,caption,ink,76,9,181,23);
        Label(g,FormatUptime(d.elapsed),caption,muted,258,9,126,23,true);
        string[] labels={"Caught","Lost","Success rate","Totems used"};
        int total=d.caught+d.lost;
        string[] values={d.caught.ToString(),d.lost.ToString(),total==0?"—":(100.0*d.caught/total).ToString("0.#")+"%",d.totems.ToString()};
        for(int i=0;i<4;i++){
            int x=16+94*i;
            Label(g,labels[i],caption,muted,x,45,88,18);
            Label(g,values[i],number,i==0?accent:ink,x,63,88,30);
        }
        string status=d.phase;
        if(status=="Shaking / waiting for bite" || status=="Waiting for bite")status="Shaking";
        if(status=="Charging" || status=="Checking cast power")status="Casting";
        string progress=status=="Reeling" && d.progress>=0?Math.Round(Math.Min(100,d.progress))+"%":"—";
        Label(g,"Fishing status: "+status,caption,ink,16,100,248,20);
        Label(g,"Progress: "+progress,caption,accent,264,100,120,20,true);
        using(var divider=new SolidBrush(Color.FromArgb(41,59,65)))g.FillRectangle(divider,16,38,368,1);
    }
    protected override void Dispose(bool disposing){
        if(disposing){heading.Dispose();caption.Dispose();number.Dispose();}
        base.Dispose(disposing);
    }
}
internal sealed class FishingSnapshot
{
    // Reports are immutable. Only the overlay shows elapsed time.
    bool SameStatus(FishingSnapshot other){
        return other!=null && running==other.running && phase==other.phase && rod==other.rod &&
            caught==other.caught && lost==other.lost && totems==other.totems;
    }
    internal bool SameDashboard(FishingSnapshot other){
        return SameStatus(other) && appraisal==other.appraisal && power==other.power && progress==other.progress;
    }
    internal bool SameOverlay(FishingSnapshot other){
        return SameStatus(other) && elapsed.Ticks/TimeSpan.TicksPerSecond==other.elapsed.Ticks/TimeSpan.TicksPerSecond &&
            (phase!="Reeling" || progress==other.progress);
    }
    internal TimeSpan elapsed;
    internal IntPtr window;
    public string type {get{return "fishing";}}
    public string phase,rod,profile,totemState;
    public bool appraisal,totemFailure;
    public double power,progress;
    public bool running;
    public int caught,lost,totems,timeouts;
}

internal sealed partial class ReadonlySession
{
    internal bool tranquility,lullaby,oppressor,parry;
    long rhythm,lanes;
    internal double rotation;
    internal bool Rhythm(out double progress){
        progress=-1;
        rhythm=Child(Child(gui,"TranquilityRodRhythmGame"),"RhythmGame");
        lanes=Child(rhythm,"LaneContainer");
        if(lanes==0) return false;
        long fill=Child(Child(rhythm,"HealthBar"),"Fill");
        if(fill!=0) progress=Scale(fill,"Size")*100;
        return true;
    }
    readonly System.Collections.Generic.HashSet<long> hit=new System.Collections.Generic.HashSet<long>();
    readonly long[] lastLane=new long[128];
    internal void PlayLanes(long now,Action<ushort,ushort> tap){
        var seenNotes=new System.Collections.Generic.HashSet<long>();
        for(int i=1;i<=4;i++){
            long lane=Child(lanes,"Lane"+i);
            if(lane==0 || !Flag(lane,"Visible")) continue;
            long label=Child(rhythm,"KeyLabel"+i);
            if(label==0) label=Child(lane,"KeyLabel");
            string name=label==0?"":GuiText(label).Trim().ToUpperInvariant();
            char key=name.Length==1?name[0]:"ASDF"[i-1];
            if(key<'A'||key>'Z') continue;
            foreach(long note in Children(lane)){
                if(Name(note)!="Note" || Class(note)!="ImageLabel") continue;
                seenNotes.Add(note);
                if(hit.Contains(note) || !Flag(note,"Visible")) continue;
                float y=BitConverter.ToSingle(Read(MemberAddress(note,"GuiObject.Position")+8,4),0);
                if(y>=.78 && y<=.90 && now-lastLane[key]>=30){
                    CheckTyping();tap(key,0);lastLane[key]=now;hit.Add(note);
                }
            }
        }
        hit.IntersectWith(seenNotes);
    }
    internal static bool InWindow(double angle,int mode){
        if(!(angle>=0 && angle<=180)) return false;
        bool middle=angle>=76 && angle<=104,edge=angle<=20 || angle>=160;
        switch(mode){
            case 0:return edge;
            case 1:return angle<=90;
            case 2:return middle;
            case 3:return edge||middle;
            case 4:return angle>=90;
            default:return false;
        }
    }
    long projectile,markerTime;
    double lastX,lastY,landX,landY,impact;
    bool lifted;
    internal double OppressorTarget(long track,long fishId,long slider,double fish){
        long now=timerGlobal.ElapsedMilliseconds;
        parry=false;
        Bounds playerBar,reel;
        if(!VisibleBounds(slider,out playerBar) || !VisibleBounds(track,out reel)) return fish;
        foreach(long frame in Children(track)){
            if(Name(frame)!="Frame" || !Flag(frame,"Visible")) continue;
            long ballId=Child(frame,"Projectile");
            Bounds ball,mark;
            if(!VisibleBounds(ballId,out ball)) continue;
            bool marked=VisibleBounds(Child(frame,"Marker"),out mark);
            if(projectile!=ballId || now-seen>120){
                projectile=ballId; fired=lifted=false; markerTime=-1000; landY=double.NaN;seen=now;
            }
            double x=ball.Center,y=ball.Y+ball.Height/2,px=playerBar.Center,py=playerBar.Y+playerBar.Height/2;
            double dt=now-seen,vx=dt>0?(x-lastX)/dt:0,vy=dt>0?(y-lastY)/dt:0,h=ball.Height;
            seen=now;lastX=x;lastY=y;
            if(marked){landX=mark.Center;landY=mark.Y+mark.Height/2;markerTime=now;}
            if(fired && y<impact-h*.46) lifted=true;
            bool stable=Math.Abs(py-landY)<h*.22;
            if(fired && lifted && vy>h*.00055 && now-firedAt>120 && (marked||stable)){
                fired=lifted=false;
                if(!marked) landX=x;
            }
            double target=double.NaN;
            if(marked || (!fired && now-markerTime<=180)) target=landX;
            else if(!fired && stable && vy>h*.00055) target=x+vx*Math.Min(120,Math.Max(0,(py-y)/vy));
            double gap=landY-y, intercept=double.IsNaN(target)?x+vx*26:target;
            if(!fired && Math.Abs(py-landY)<=h*.30 && vy>h*.0015 && gap<=h*.95 && gap>=-h*.22 &&
               gap-vy*26<=h*.32 && Math.Abs(intercept-px)<=playerBar.Width/2-2 &&
               Math.Abs(x+vx*26-px)<=playerBar.Width/2+ball.Width*.06){
                parry=fired=true; firedAt=now; impact=landY; lifted=false;
            }
            // Cover both when possible, otherwise prioritize the pending parry.
            if(!fired && !double.IsNaN(target) && reel.Width>1){
                Bounds fishBounds;
                Marker=ballId;
                if(VisibleBounds(fishId,out fishBounds)){
                    double joint=DualCentre(reel.X,reel.Width,playerBar.Width,fishBounds.Center,target);
                    if(joint>=0) return joint;
                }
                double half=Math.Min(.5,playerBar.Width/(2*reel.Width));
                return Math.Max(half,Math.Min(1-half,(target-reel.X)/reel.Width));
            }
            break;
        }
        return fish;
    }
    readonly Stopwatch timerGlobal=Stopwatch.StartNew();
}


// Bellona uses independent buttons and latches completion on each side.
internal sealed partial class ReadonlySession
{
    internal bool bellona,stellar;
    internal sealed class Side {internal double x,fish,bar,progress;}
    internal Side left,right;
    internal bool DualReel(out double progress){
        left=right=null; progress=-1;
        var sides=new System.Collections.Generic.List<Side>();
        foreach(long reel in Children(gui)){
            if(Name(reel)!="reel" || !Flag(reel,"ScreenGui_Enabled")) continue;
            long track=Child(reel,"bar"),fish=Child(track,"fish"),bar=Child(track,"playerbar"),
                 fill=PathOf(track,"progress","bar");
            if(fish==0 || bar==0 || fill==0) continue;
            sides.Add(new Side{x=Scale(track,"Position"),fish=Scale(fish,"Position")+Scale(fish,"Size")/2,
                bar=Scale(bar,"Position"),progress=Scale(fill,"Size")*100});
        }
        if(sides.Count==0) return false;
        sides.Sort((a,b)=>a.x.CompareTo(b.x));
        if(sides.Count>1 || sides[0].x<.5) left=sides[0];
        if(sides.Count>1 || sides[0].x>=.5) right=sides[sides.Count-1];
        progress=left==null?right.progress:right==null?left.progress:(left.progress+right.progress)/2;
        return true;
    }
    readonly System.Collections.Generic.HashSet<long> answered=new System.Collections.Generic.HashSet<long>();
    long round;
    string Glyph(long obj){
        if(obj==0) return "";
        string image=ReadString(MemberAddress(obj,"GuiObject.Image"));
        var match=System.Text.RegularExpressions.Regex.Match(image,@"\d{8,}");
        if(!match.Success) return "";
        int index=Array.IndexOf(signs,match.Value);
        return index<0?match.Value:(index%12).ToString();
    }
    internal long Zodiac(out PointF point){
        point=PointF.Empty;
        long container=Child(trackNow,"signContainer");
        Bounds row;
        if(!VisibleBounds(container,out row)){round=0;return 0;}
        var board=new System.Collections.Generic.Dictionary<string,long>();

        foreach(long button in Children(container)){
            if(Class(button)!="TextButton") continue;
            string sign="";
            foreach(string layer in new[]{"baseSign","glowSign","glowSign2"}){
                sign=Glyph(Child(button,layer));if(sign!="")break;
            }
            if(sign=="") return 0;
            board[sign]=button;
        }
        if(round!=container || !answered.Overlaps(board.Values)) answered.Clear();
        round=container;
        long reel=MemberPointer(trackNow,"Instance.Parent"),signbar=Child(reel,"signbar");
        if(signbar==0)foreach(long child in Children(reel)){
            if(child!=trackNow && (signbar=Child(child,"signbar"))!=0) break;
        }
        var order=new System.Collections.Generic.SortedDictionary<double,string>();
        foreach(long star in Children(signbar)){
            Bounds b;
            if(Name(star)=="star" && VisibleBounds(star,out b)) order[b.X]=Glyph(Child(star,"sign"));
        }
        foreach(string sign in order.Values){
            long button;
            if(sign=="") return 0;
            if(!board.TryGetValue(sign,out button)){
                if(sign.Length>2) return 0;
                continue;
            }
            if(answered.Contains(button)) continue;
            Bounds b;
            if(MemberPointer(button,"Instance.Parent")!=container || !VisibleBounds(button,out b)) return 0;
            point=new PointF((float)b.Center,(float)(b.Y+b.Height/2));
            if(point.X<row.X-b.Width || point.X>row.X+row.Width+b.Width ||
               point.Y<row.Y-b.Height/2 || point.Y>row.Y+row.Height+b.Height/2) return 0;
            return button;
        }
        return 0;
    }
    internal void Answered(long id){answered.Add(id);}
    static readonly string[] signs={"125302445958483","117513835761256","118230882140700","115079204174105","125344705992662","136666079531813","78728966038999","108794287269065","72337254711587","81139403523874","104541677855659","86735374079048","87713177367461","79785331277449","131660825899150","112848958832289","101622591206402","134568966081333","78633129282959","85750329590074","135640910512677","118096235948723","82332081547151","131990023531922","113241679006265","139876409598017","136966459699557","113321480934426","129072950219218","88060410759370","92031092823033","89738590852503","104158216634955","81034559612359","136036324989147","125767396757241"};
}

internal sealed partial class FishingRun
{
    bool rightHeld,leftDone,rightDone;
    long rightChanged=-100000;
    StandardController leftControl,rightControl;
    void Right(bool down){
        if(rightHeld==down)return;
        if(down){
            CheckPointer();
            if(GetAsyncKeyState(2)<0)return;
            Guard();
        }
        Emit(new Input{mouseFlags=down?8u:16u});
        rightHeld=down;rightChanged=clock.ElapsedMilliseconds;
    }
    bool BalanceBoth(ReadonlySession session,long now){
        var a=session.left;var b=session.right;
        if(a!=null) leftDone|=a.progress>=cfg["completion"];
        if(b!=null) rightDone|=b.progress>=cfg["completion"];
        session.CheckTyping();
        if(a==null || leftDone){Mouse(false);leftControl=null;}
        else{
            if(leftControl==null)leftControl=new StandardController(cfg);
            bool down=leftControl.Update(a.fish,a.bar);
            if(now-changed>=cfg["fishing-delay"])Mouse(down);
        }
        if(b==null || rightDone){Right(false);rightControl=null;}
        else{
            if(rightControl==null)rightControl=new StandardController(cfg);
            bool down=rightControl.Update(b.fish,b.bar);
            if(now-rightChanged>=cfg["fishing-delay"])Right(down);
        }
        if(rightHeld && now-rightChanged>15000)throw new TimeoutException("Right hold exceeded.");
        return leftDone && rightDone;
    }
    long nextSign;
    bool ZodiacClick(ReadonlySession session){
        if(clock.ElapsedMilliseconds<nextSign)return false;
        PointF point;
        long id=session.Zodiac(out point);
        if(id==0)return false;
        session.CheckTyping();
        Mouse(false);
        IntPtr prior=SetThreadDpiAwarenessContext(new IntPtr(-4));
        if(prior==IntPtr.Zero) throw new InvalidOperationException("Could not verify Stellarwave screen scaling.");
        try{
            Point center=ScreenTarget(session,point);
            TraceStage("Stellarwave targeting sign at "+center);
            MovePointer(new Point(center.X+2,center.Y),true);
            Pause(15);
            VerifyPointer();
            MovePointer(center,true);
            Pause(45);
            VerifyPointer();
            session.ValidateFrame();
            session.CheckTyping();
            double fish,bar,progress;
            PointF check;
            if(session.Reel(out fish,out bar,out progress) && progress>=0 && progress<cfg["completion"]
               && session.Zodiac(out check)==id && ScreenTarget(session,check)==center){
                VerifyPointer();
                Mouse(true);
                if(held){
                    try{ Pause(75); VerifyPointer(); }
                    finally{ Mouse(false); }
                    Pause(32);
                    VerifyPointer();
                    session.Answered(id);
                    TraceStage("Stellarwave sign click sent (75 ms hold)");
                }else TraceStage("Stellarwave sign deferred while mouse held");
            }else TraceStage("Stellarwave target changed before click");
            // Move off the button so steering cannot click the same sign again.
            PointF clear=new PointF(point.X,session.Viewport().Y/2);
            MovePointer(ScreenTarget(session,clear),true);
            Pause(15);
            VerifyPointer();
            nextSign=clock.ElapsedMilliseconds+180;
        }finally{ SetThreadDpiAwarenessContext(prior); }
        return true;
    }
}



// Session-only webhook. No URL is written into profiles, logs or settings.
internal sealed class SummaryHook : IDisposable
{
    static SummaryHook(){
        // Legacy .NET Framework builds otherwise negotiate only SSL3/TLS 1.0.
        if((int)System.Net.ServicePointManager.SecurityProtocol!=0)
            System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
    }
    internal static string DeliveryError(int code){
        switch(code){
            case 400:return "Discord rejected the message (400).";
            case 401:case 403:return "Discord denied webhook access ("+code+"). Check the webhook and channel permissions.";
            case 404:return "Webhook not found (404). Copy the current webhook URL from Discord.";
            case 429:return "Discord rate limit (429). Wait before testing again.";
            default:return "Webhook delivery failed (HTTP "+code+").";
        }
    }
    readonly System.Net.Http.HttpClient client = new System.Net.Http.HttpClient(
        new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(8)};
    readonly Stopwatch timer=new Stopwatch();
    string url;
    System.Collections.Generic.Dictionary<string,object> fields;
    long due,interval;
    bool sending;
    internal void Configure(System.Collections.Generic.Dictionary<string,object> options){
        url=null;
        if(!Convert.ToBoolean(options["enabled"])) return;
        string endpoint=Convert.ToString(options["url"]).Trim();
        if(!System.Text.RegularExpressions.Regex.IsMatch(endpoint,@"\Ahttps://discord\.com/api/webhooks/[0-9]+/[a-zA-Z0-9_-]+\z"))
            throw new ArgumentException("Enter a Discord HTTPS webhook URL.");
        interval=Math.Max(1,Convert.ToInt32(options["interval"]))*60000L;
        fields=options;
        url=endpoint;
    }
    internal void Disable(){url=null;}
    internal void Begin(){timer.Restart();due=interval;}
    static string Card(string title,string description,int color,System.Collections.Generic.List<object> items){
        var embed=new {
            title,description,color,fields=items,footer=new {text="Trident Macro"},
            timestamp=DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",System.Globalization.CultureInfo.InvariantCulture)
        };
        return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {
            embeds=new[]{embed},allowed_mentions=new {parse=new string[0]}
        });
    }
    internal string SummaryCard(FishingSnapshot s,bool preview){
        var items=new System.Collections.Generic.List<object>();
        Action<string,object> add=(name,raw)=>{
            string value=Convert.ToString(raw).Trim();
            if(value.Length==0)value="Unavailable";
            if(value.Length>128)value=value.Substring(0,125)+"...";
            items.Add(new {name,value="`"+value.Replace("`","'").Replace("\r"," ").Replace("\n"," ")+"`",inline=true});
        };
        Func<string,bool> show=key=>Convert.ToBoolean(fields["webhook_summary_"+key]);
        if(show("fish")){add("Caught",s.caught);add("Lost",s.lost);}
        if(show("success_rate"))add("Success rate",s.caught+s.lost==0?"No catches yet":
            (s.caught*100.0/Math.Max(1,s.caught+s.lost)).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"%");
        if(show("session_time"))add("Session time",FishingOverlay.FormatUptime(s.elapsed));
        if(show("rod"))add("Rod",s.rod);
        if(show("config"))add("Profile",s.profile??"Current settings");
        if(show("totem_state"))add("Auto totems",s.totemState);
        if(show("totem_pops"))add("Totems used",s.totems);
        if(show("cast_timeouts"))add("Cast timeouts",s.timeouts);
        if(items.Count==0 && !preview)return null;
        return Card(preview?"Fishing summary | Test":"Fishing summary",
            preview?(items.Count==0?"Webhook connected. No summary fields selected.":"Preview using sample data."):"Auto Fishing",0x78D9D4,items);
    }
    internal System.Threading.Tasks.Task SendTest(){
        return Send(SummaryCard(new FishingSnapshot{caught=48,lost=2,elapsed=TimeSpan.FromMinutes(30),
            rod="Example rod",profile="Example profile",totemState="Enabled",totems=3,timeouts=1},true));
    }
    async System.Threading.Tasks.Task Send(string payload){
        if(url==null) throw new InvalidOperationException("Enable and save webhook settings first.");
        if(sending)return;
        sending=true;
        try{
            using(var body=new System.Net.Http.StringContent(payload,System.Text.Encoding.UTF8,"application/json"))
            using(var result=await client.PostAsync(url,body)){
                if(!result.IsSuccessStatusCode) throw new InvalidOperationException(DeliveryError((int)result.StatusCode));
            }
        }catch(InvalidOperationException){throw;}
        catch(OperationCanceledException){throw new InvalidOperationException("Discord connection timed out.");}
        catch(Exception e){
            for(Exception inner=e;inner!=null;inner=inner.InnerException){
                var web=inner as System.Net.WebException;
                if(web!=null)throw new InvalidOperationException("Discord connection failed ("+web.Status+").");
            }
            throw new InvalidOperationException("Discord connection failed. Check your network.");
        }
        finally{sending=false;}
    }
    internal async void Update(FishingSnapshot s,Action<string> failure){
        if(url==null || s.appraisal)return;
        if(s.totemFailure && Convert.ToBoolean(fields["webhook_alert_totem_failed"])){
            try{await Send(Card("Totem alert","Trident could not complete a totem action. Check the local fishing log.",0xE8AA63,new System.Collections.Generic.List<object>()));}
            catch(Exception e){failure(e.Message);}
            return;
        }
        if(!s.running || timer.ElapsedMilliseconds<due || sending) return;
        due=timer.ElapsedMilliseconds+interval;
        string payload=SummaryCard(s,false);
        if(payload==null)return;
        try{await Send(payload);}
        catch(Exception e){failure(e.Message);}
    }
    public void Dispose(){client.Dispose();}
}








