/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// SPDX-License-Identifier: AGPL-3.0-only
// Ported from OpenMacro XTernal and Trident. See Resources/NOTICE.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

public sealed partial class TridentWebHost
{
    static readonly string[] Shortcuts={"start_macro","stop_appraise","fix_roblox","reload"};
    readonly Dictionary<string,string> keys=new Dictionary<string,string>();
    string KeysFile {get{return Path.Combine(Directory.GetParent(offsets.Folder).FullName,"csharp-hotkeys.json");}}
    static readonly Dictionary<string,Keys> special=new Dictionary<string,Keys>(StringComparer.OrdinalIgnoreCase){
        {"Esc",Keys.Escape},{"Tab",Keys.Tab},{"Space",Keys.Space},{"Enter",Keys.Return},
        {"Up",Keys.Up},{"Down",Keys.Down},{"Left",Keys.Left},{"Right",Keys.Right},{"Home",Keys.Home},
        {"End",Keys.End},{"PgUp",Keys.PageUp},{"PgDn",Keys.PageDown},{"Insert",Keys.Insert},
        {"Delete",Keys.Delete},{"Backspace",Keys.Back}
    };
    internal static uint ParseKey(string shortcut,out uint mods){
        mods=0x4000; // MOD_NOREPEAT
        string name=shortcut.TrimStart('^','!','+','#');
        foreach(char c in shortcut.Substring(0,shortcut.Length-name.Length)){
            uint bit=c=='!'?1u:c=='^'?2u:c=='+'?4u:8u;
            if((mods&bit)!=0)throw new ArgumentException("Duplicate modifier.");
            mods|=bit;
        }
        Keys key;
        if(special.TryGetValue(name,out key))return (uint)key;
        if(Regex.IsMatch(name,@"\A[A-Za-z0-9]\z"))return Char.ToUpperInvariant(name[0]);
        if(Regex.IsMatch(name,@"\AF([1-9]|1[0-9]|2[0-4])\z",RegexOptions.IgnoreCase)){
            uint vk=111+UInt32.Parse(name.Substring(1));
            if((mods==0x4002 && (vk==119||vk==121)) || (mods==0x4006 && vk==123))
                throw new ArgumentException("Reserved shortcut.");
            return vk;
        }
        if(Regex.IsMatch(name,@"\ANumpad[0-9]\z",RegexOptions.IgnoreCase))return (uint)(96+name[6]-'0');
        throw new ArgumentException("Unsupported shortcut.");
    }
    void KeyState(string error){
        view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="shortcut_state",keys,error}));
    }
    void AssignKey(int index,string value){
        string action=Shortcuts[index],old;
        keys.TryGetValue(action,out old);
        if(value==old)return;
        uint mods=0,key=value.Length==0?0:ParseKey(value,out mods);
        if(!String.IsNullOrEmpty(old))UnregisterHotKey(Handle,71+index);
        if(key!=0 && !RegisterHotKey(Handle,71+index,mods,key)){
            if(!String.IsNullOrEmpty(old)){
                key=ParseKey(old,out mods);
                if(!RegisterHotKey(Handle,71+index,mods,key))keys[action]="";
            }
            throw new ArgumentException("Shortcut already in use. Choose another key.");
        }
        keys[action]=value;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    bool altarBusy;
    async void CaptureAltar(){
        if(altarBusy)return;
        altarBusy=true;
        try{
            var window=GetForegroundWindow();
            var folder=offsets.Folder;
            var dir=Path.GetFullPath(Path.Combine(assets,"..","..","..","AltarSnapshots"));
            var now=DateTime.Now;
            await System.Threading.Tasks.Task.Run(()=>{
                int pid=0;
                foreach(var proc in System.Diagnostics.Process.GetProcessesByName("RobloxPlayerBeta"))
                    using(proc)if(window!=IntPtr.Zero && proc.MainWindowHandle==window)pid=proc.Id;
                if(pid==0)return;
                Directory.CreateDirectory(dir);
                var lines=new List<string>{now.ToString("O")};
                try{
                    var result=ConnectionProbe.Run(folder,(p,s)=>{
                        if(p.Id!=pid || GetForegroundWindow()!=window){lines.Add("Focus changed");return;}
                        s.AltarSnapshot(lines);
                    },true);
                    lines.Add(result.status+" "+result.detail);
                }catch(Exception e){lines.Add(e.Message);}
                File.WriteAllLines(Path.Combine(dir,now.ToString("yyyyMMdd-HHmmss-fff")+".txt"),lines);
            });
        }catch(Exception ex){if(!IsDisposed)KeyState("Altar snapshot: "+ex.Message);}
        finally{altarBusy=false;}
    }
    void InitKeys(){
        var stored=new Dictionary<string,string>();
        var errors=new List<string>();
        try{
            if(File.Exists(KeysFile)) stored=json.Deserialize<Dictionary<string,string>>(File.ReadAllText(KeysFile))??stored;
        }catch(Exception){errors.Add("Could not read saved shortcuts.");}
        for(int i=0;i<Shortcuts.Length;i++){
            string value;
            if(!stored.TryGetValue(Shortcuts[i],out value)||value==null)value="F"+(i+1);
            try{AssignKey(i,value);}catch(ArgumentException){errors.Add(value+" unavailable");}
        }
        if(!RegisterHotKey(Handle,78,0x4000,(uint)Keys.F8))errors.Add("F8 altar snapshots unavailable");
        KeyState(String.Join(". ",errors));
    }
    void SetShortcut(Dictionary<string,object> message){
        int index=Array.IndexOf(Shortcuts,Convert.ToString(message["name"]));
        if(index<0 || run!=null)return;
        string old;
        keys.TryGetValue(Shortcuts[index],out old);
        try{
            AssignKey(index,Convert.ToString(message["key"]));
            try{File.WriteAllText(KeysFile,json.Serialize(keys));}
            catch{AssignKey(index,old??"");throw;}
            KeyState("");
        }catch(Exception e){KeyState(e.Message);}
    }
    bool reloadPending;
    void Shortcut(int id,bool panelClick=false){
        if(!ready||failed)return;
        switch(id){
            case 71:
                if(run!=null)run.Stop(panelClick?"compact panel":"start/stop hotkey");
                else view.CoreWebView2.PostWebMessageAsJson("{\"type\":\"fish_toggle\"}");
                break;
            case 72:
                if(run!=null && run.Appraisal)run.Stop("monitor stop");
                break;
            case 73:
                if(run==null)CheckConnection(true);
                break;
            case 74:
                if(run!=null){reloadPending=true;run.Stop("interface reload");}
                else if(!probeBusy)ReloadFrontend();
                break;
        }
    }
    void ReloadFrontend(){
        reloadPending=false;
        if(!ready||failed)return;
        hook.Disable();
        if(panel!=null)panel.Close();
        view.CoreWebView2.Reload();
    }
    Form panel;
    Label panelStatus;
    Button panelToggle;
    void NativeControls(){
        if(panel!=null){panel.Activate();return;}
        var native=new Form{Text="Trident · C# controls",ClientSize=new Size(405,176),
            FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen,
            BackColor=Color.FromArgb(14,23,27),ForeColor=Color.White,Font=new Font("Segoe UI",10)};
        panel=native;
        panelStatus=new Label{Left=18,Top=14,Width=370,Height=74,Text="Uses your current Fishing settings. Return to Trident to edit them."};
        panelToggle=PanelButton("Start macro",18);
        panelToggle.Click+=(s,e)=>Shortcut(71,true);
        var attach=PanelButton("Reattach",145);attach.Click+=(s,e)=>Shortcut(73);
        var back=PanelButton("Return",272);back.Click+=(s,e)=>native.Close();
        native.Controls.AddRange(new Control[]{panelStatus,panelToggle,attach,back});
        native.FormClosed+=(s,e)=>{panel=null;if(ready){Show();Activate();}};
        native.Show();Hide();
    }
    static Button PanelButton(string label,int x){
        return new Button{Text=label,Top=105,Left=x,Width=115,Height=40,FlatStyle=FlatStyle.Flat,
            ForeColor=Color.Black,BackColor=Color.FromArgb(120,217,212)};
    }
    void PanelReport(FishingSnapshot s){
        if(panel==null)return;
        panelToggle.Text=s.running?"Stop macro":"Start macro";
        panelStatus.Text=s.phase+Environment.NewLine+s.rod+"    Caught "+s.caught+"    Lost "+s.lost;
    }
}

internal sealed partial class ReadonlySession
{
    internal void AltarSnapshot(List<string> lines){
        try{lines.Add("Equipped: "+Equipped());}catch(Exception e){lines.Add(e.Message);}
        var queue=new Queue<Tuple<long,string>>();
        queue.Enqueue(Tuple.Create(gui,"PlayerGui"));
        int visited=0,errors=0;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        while(queue.Count>0 && visited<4000 && timer.ElapsedMilliseconds<1800){
            var entry=queue.Dequeue();
            visited++;
            try{
                foreach(long node in Children(entry.Item1)){
                    try{
                        string kind=Class(node),name=Name(node);
                        if(Regex.IsMatch(name,"chat|playerlist|backpack|leaderboard",RegexOptions.IgnoreCase))continue;
                        string path=entry.Item2+"/"+name;
                        if(kind=="ScreenGui"){
                            if(!Flag(node,"ScreenGui_Enabled"))continue;
                        }else if(kind!="Folder"){
                            if(!Regex.IsMatch(kind,"^(Frame|ScrollingFrame|CanvasGroup|TextLabel|TextButton|ImageLabel|ImageButton|ViewportFrame)$"))continue;
                            if(!Flag(node,"Visible"))continue;
                            if(kind.StartsWith("Text") || kind=="ImageButton"){
                                string text="",bounds="?";
                                try{if(kind.StartsWith("Text"))text=GuiText(node);}catch(Exception){errors++;}
                                try{
                                    Bounds b;
                                    if(VisibleBounds(node,out b))bounds=String.Format("{0:F0},{1:F0} {2:F0}x{3:F0}",b.X,b.Y,b.Width,b.Height);
                                }catch(Exception){errors++;}
                                lines.Add(path+" ["+kind+" "+bounds+"] "+text.Replace("\n"," "));
                            }
                        }
                        queue.Enqueue(Tuple.Create(node,path));
                    }catch(Exception ex){if(++errors<=3)lines.Add("Partial: "+ex.Message);}
                }
            }catch(Exception ex){if(++errors<=3)lines.Add("Partial: "+ex.Message);}
        }
        lines.Add(String.Format("{0} ms, {1} visited, {2} unread, {3} pending",timer.ElapsedMilliseconds,visited,errors,queue.Count));
    }

    internal string FishInfo(){
        long label=PathOf(character,"fishinfo","Info","Subvalues");
        if(label==0 || ChildClass(character,"Tool")==0 || !Flag(label,"Visible"))return "";
        return CleanItem(FoodLabel(label)).Replace('\n',' ');
    }
    internal static bool HasMutation(string text,string target){
        if(String.IsNullOrWhiteSpace(text) || String.IsNullOrWhiteSpace(target))return false;
        foreach(string part in target.Split('\n')){
            if(String.IsNullOrWhiteSpace(part) || !Regex.IsMatch(text,@"(?<![\p{L}\d])"+(part.Trim().Equals("Tanned",StringComparison.OrdinalIgnoreCase)?"(?<!Super-)":"")+Regex.Escape(part.Trim())+@"(?![\p{L}\d])",RegexOptions.IgnoreCase))return false;
        }
        return true;
    }
    internal static bool ItemMatches(string label,string item){
        foreach(string line in CleanItem(label).Split('\n')){
            string plain=Regex.Replace(line.Trim(),@"\s+[x×]\s*\d+$","",RegexOptions.IgnoreCase);
            if(plain.Equals(item,StringComparison.OrdinalIgnoreCase))return true;
        }
        return false;
    }
    Dictionary<char,string> Hotbar(long g){
        var map=new Dictionary<char,string>();
        foreach(long slot in Children(PathOf(g,"backpack","hotbar"))){
            if(Name(slot)!="ItemTemplate" || Class(slot)!="ImageButton")continue;
            string label=CleanItem(FoodLabel(Child(slot,"ItemName")));
            if(label.Length==0)continue;
            foreach(long child in Children(slot)){
                if(Name(child)!="TextLabel" || Class(child)!="TextLabel")continue;
                string key=CleanItem(FoodLabel(child));
                if(Regex.IsMatch(key,"^[0-9]$")){map[key[0]]=label;break;}
            }
        }
        return map;
    }
    internal ushort FindSlot(long g,string item,bool rod){
        foreach(var pair in Hotbar(g))
            if(rod?MatchesLabel(pair.Value,item):ItemMatches(pair.Value,item))return pair.Key;
        return 0;
    }
    internal static bool IsTotem(string name){
        return Regex.IsMatch(name??"", @"\btotem\b",RegexOptions.IgnoreCase);
    }
    internal void ScanHotbar(long g,string held,ProbeResult result){
        var map=Hotbar(g);
        result.slots=new string[FishingRun.Items.Length];
        for(int i=0;i<result.slots.Length;i++)result.slots[i]="Not found";
        result.rod=RodName(held);
        result.rodSlot="";
        foreach(char key in "1234567890"){
            string label;
            if(!map.TryGetValue(key,out label))continue;
            for(int i=0;i<result.slots.Length;i++)
                if(ItemMatches(label,FishingRun.Items[i]))result.slots[i]="Slot "+key;
            if(IsTotem(label))continue;
            string rod=RodName(label);
            if(MatchesLabel(label,held) && !IsTotem(held) && (rod!="" || RodName(held)!="")){
                result.rod=held;
                result.rodSlot=key.ToString();
            }else if(result.rod=="" && rod!=""){
                result.rod=rod;
                result.rodSlot=key.ToString();
            }
        }
    }
}
internal sealed partial class FishingRun
{
    internal string Mutation,Profile;
    internal bool Appraisal {get{return !String.IsNullOrEmpty(Mutation) && cfg["passive"]==0;}}
    internal bool TotemFailure,UsingTotems;
    string finalStatus;
    internal long AppraisalLimit;
    // Match the quoted price and question in the dialogue crop. The small
    // leading numeral is easily obscured by the equipped fish.
    static bool OptionMarker(int[] pixels,int width,int height){
        int rows=0,ink=0;
        for(int y=0;y<height;y++){
            int count=0;
            for(int x=0;x<width;x++){
                int c=pixels[y*width+x],r=(c>>16)&255,g=(c>>8)&255,b=c&255;
                if(r>160 && g>145 && Math.Abs(r-g)<55 && Math.Min(r,g)-b>16)count++;
            }
            if(count>0 && count<width/2){rows++;ink+=count;}
        }
        return rows>=Math.Max(3,height/5) && ink>=height/2;
    }
    internal static Point LocatePrice(Bitmap image,bool small){

        int w=image.Width,h=image.Height;
        var data=image.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        try{
            int[] row=new int[w];
            int mw=w/10,mx=w*22/100;
            int[] markers=new int[mw*h];
            int first=-1,last=-1,lines=0,whiteLines=0,left=w,right=0;
            Point hit=Point.Empty;
            for(int y=0;y<h+3;y++){
                int gold=0,white=0,a=w,b=0;
                if(y<h){
                    System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,w);
                    Array.Copy(row,mx,markers,y*mw,mw);
                    for(int x=w/5;x<w*9/10;x++){
                        int r=(row[x]>>16)&255,g=(row[x]>>8)&255,blue=row[x]&255;
                        if(x>w*42/100 && (!small || x<w*78/100) && r>175 && g>165 && Math.Abs(r-g)<45 && Math.Min(r,g)-blue>24){
                            gold++;a=Math.Min(a,x);b=x;
                        }
                        if(x<w*53/100 && Math.Min(r,Math.Min(g,blue))>155 && Math.Abs(r-blue)<45)white++;
                    }
                }
                if(gold>=(small?Math.Max(3,w/160):Math.Max(5,w/140)) && gold<w/6){
                    if(first<0)first=y;
                    last=y;lines++;
                    if(white>w/(small?65:50))whiteLines++;
                    left=Math.Min(left,a);right=Math.Max(right,b);
                }
                if(first<0 || y-last<3)continue;
                int height=last-first+1;
                bool fits=small ? Math.Abs((first+last)/2-h/2)<w/6 && height>=Math.Max(4,w/100) && height<w/26
                                : height>=Math.Max(5,h/60) && height<h/8;
                if(fits && lines>=height*2/3 &&
                   whiteLines>=height/3 && right-left>=height && right-left<w/5){
                    int[] band=new int[mw*height];
                    Array.Copy(markers,first*mw,band,0,band.Length);
                    if(OptionMarker(band,mw,height) && ((!small && right-left<height*9 && right-left>height*2 && left-mx<height*32 && left-mx>height*9) || (left-mx<height*24 && left-mx>height*10 && right-left<height*8 && right-left>height*2))){
                        if(!hit.IsEmpty)return Point.Empty;
                        hit=new Point((left+right)/2,(first+last)/2);
                    }
                }
                first=-1;lines=whiteLines=right=0;left=w;
            }
            return hit;
        }finally{image.UnlockBits(data);}
    }
    // Only reuse a paid click location while a narrow strip still contains
    // price glyphs on the same baseline. The live option text is checked separately.
    internal static bool PriceAtAnchor(Bitmap strip){
        int w=strip.Width,h=strip.Height,rows=0,edges=0,above=0,below=0;
        var data=strip.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        try{
            int[] line=new int[w];
            for(int y=0;y<h;y++){
                System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),line,0,w);
                int gold=0,runs=0;
                bool prev=false;
                for(int x=0;x<w;x++){
                    int pixel=line[x],r=(pixel>>16)&255,g=(pixel>>8)&255,b=pixel&255;
                    bool ink=r>=157 && g>=150 && Math.Abs(r-g)<52 && Math.Min(r,g)-b>=22;
                    if(ink){gold++;if(!prev)runs++;}
                    prev=ink;
                }
                if(gold>=Math.Max(4,w/28) && gold<w*2/3 && runs>=3){
                    rows++;edges+=runs;
                    if(y<h/2)above++;else below++;
                }
            }
        }finally{strip.UnlockBits(data);}
        return above>0 && below>0 && rows>=Math.Max(3,h/4) && edges>=Math.Max(12,h);
    }
    bool MarkerAtAnchor(Point origin,int width,int y,int dy){
        int w=width*65/1000,h=dy*2;
        using(var strip=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(strip))g.CopyFromScreen(origin.X+width*463/1000,y-dy,0,0,strip.Size);
            var data=strip.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,strip.PixelFormat);
            try{
                int[] pixels=new int[w*h];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                return OptionMarker(pixels,w,h);
            }finally{strip.UnlockBits(data);}
        }
    }
    internal static Point ZoomPrice(Bitmap image){
        Point normal=LocatePrice(image,false);
        if(!normal.IsEmpty && normal.X<image.Width*72/100 && Math.Abs(normal.Y-image.Height/2)<image.Height/3)return normal;
        // Dialogue begins near the middle of the viewport and shrinks towards it.
        int center=image.Width*18/65;
        foreach(int scale in new int[]{100,82,68,56,46,38,31,26}){
            int width=image.Width*scale/100;
            if(width<180)break;
            int x=center-width*18/65;
            using(var crop=image.Clone(new Rectangle(x,0,width,image.Height),System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
                Point p=LocatePrice(crop,true);
                if(!p.IsEmpty)return new Point(p.X+x,p.Y);
            }
        }
        return Point.Empty;
    }
    Point QuestionCenter(Point price,Point origin,Size size){
        return new Point((origin.X+size.Width/2+price.X)/2,price.Y);
    }
    Point paidAnchor,locatedPrice;
    Size paidSize;
    Point paidOrigin;
    Point RepeatTarget(){
        Guard();
        Rect r;
        if(!GetClientRect(window,out r) || r.right<320 || r.bottom<200)return Point.Empty;
        Point origin=Point.Empty;
        if(!ClientToScreen(window,ref origin))return Point.Empty;
        Size size=new Size(r.right,r.bottom);
        if(!paidAnchor.IsEmpty && paidOrigin==origin && paidSize==size &&
            GetAncestor(WindowFromPoint(paidAnchor),2)==window){
            int span=paidAnchor.X-origin.X-r.right/2;
            int dx=Math.Max(16,span/4),dy=Math.Max(4,Math.Min(r.bottom/100,span/17));
            using(var strip=new Bitmap(dx*2,dy*2,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
                using(var g=Graphics.FromImage(strip))g.CopyFromScreen(paidAnchor.X-dx,paidAnchor.Y-dy,0,0,strip.Size);
                if(PriceAtAnchor(strip) && MarkerAtAnchor(origin,r.right,paidAnchor.Y,dy)){
                    locatedPrice=paidAnchor;
                    return QuestionCenter(paidAnchor,origin,size);
                }
            }
        }
        paidAnchor=Point.Empty;
        paidOrigin=origin;
        paidSize=size;
        Point start=new Point(r.right*32/100,r.bottom*32/100);
        if(!ClientToScreen(window,ref start))return Point.Empty;
        using(var img=new Bitmap(r.right*65/100,r.bottom*38/100,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(img))g.CopyFromScreen(start,Point.Empty,img.Size);
            Point hit=ZoomPrice(img);
            if(hit.IsEmpty)return hit;
            hit.Offset(start);
            locatedPrice=hit;
            Point question=QuestionCenter(hit,origin,size);
            return GetAncestor(WindowFromPoint(question),2)==window?question:Point.Empty;
        }
    }
    void WatchMutation(ReadonlySession session){
        long started=clock.ElapsedMilliseconds,stable=started,balance=0,due=0,spent=0;
        int count=0;
        string last=null;
        string waiting="";
        Point clicked=Point.Empty;
        bool pending=false,refresh=false;
        var previous=new Dictionary<long,long>();
        Report("Finding priced option 1",session.Rod,-1,-1,true);
        while(!cancel.WaitOne(40)){
            Guard();
            var frame=session.RepeatFrame();
            long now=clock.ElapsedMilliseconds;
            if(ReadonlySession.HasMutation(frame.Info,Mutation)){
                finalStatus="Found "+Mutation.Replace("\n"," + ")+" | "+count+" clicks";
                return;
            }
            if(frame.Notice!=null && ReadonlySession.HasMutation(frame.Notice,Mutation)){
                finalStatus="Check "+Mutation.Replace("\n"," + ")+" notification. Stopped.";
                return;
            }
            if(pending && now-started>7500){
                finalStatus="C$ charge unconfirmed. Stopped.";
                return;
            }
            if(pending){
                bool charged=frame.Coins==balance-due;
                foreach(var debit in frame.Debits)
                    if(debit.Value==due && !previous.ContainsKey(debit.Key))charged=true;
                if(!charged){last=null;continue;}
                paidAnchor=clicked;
                spent+=due;
                pending=false;
                refresh=true;
                last=null;
                Report("Spent "+spent+" C$ | "+count+" appraisals",frame.Info,-1,-1,true);
            }
            string reason=frame.Item==0?"Equip a fish":frame.Info==null?"Waiting for fish label":frame.Price<=0?"Open the priced repeat option":frame.Coins<0?"Waiting for C$ balance":"";
            if(reason!=""){
                if(reason!=waiting){waiting=reason;Report(reason,session.Rod,-1,-1,true);}
                last=null;continue;
            }
            string state=frame.Info+"|"+frame.Price+"|"+frame.Coins+"|"+frame.Item;
            if(last!=state){last=state;stable=now;continue;}
            if(now-stable<100 || now-started<350)continue;
            if(frame.Coins<frame.Price || (AppraisalLimit>0 && frame.Price>AppraisalLimit-spent)){
                finalStatus="C$ limit or insufficient funds. Spent "+spent+" C$";return;
            }
            if(GetAsyncKeyState(1)<0)continue;
            Point anchor=RepeatTarget();
            if(anchor.IsEmpty){
                if(waiting!="price"){waiting="price";Report("Waiting for visible price row",session.Rod,-1,-1,true);}
                Pause(80);continue;
            }
            waiting="";
            // Prime the initial hover with a real movement across the same option.
            // Subsequent clicks already have the cursor over the dialogue.
            bool firstClick=count==0;
            if(firstClick){
                MovePointer(new Point(anchor.X-6,anchor.Y),true);
                Pause(45);
                MovePointer(anchor,true);
                Pause(150);
            }else{
                MovePointer(anchor);
                Pause(35);
            }
            var check=session.RepeatFrame();
            if(check.Item!=frame.Item || check.Price!=frame.Price || check.Info!=frame.Info ||
                ReadonlySession.HasMutation(check.Notice,Mutation) || check.Coins<check.Price)continue;
            Point confirmed=RepeatTarget();
            if(confirmed.IsEmpty || Math.Abs(confirmed.X-anchor.X)>6 || Math.Abs(confirmed.Y-anchor.Y)>3){
                if(waiting!="shift"){waiting="shift";Report("Rechecking moved option 1",session.Rod,-1,-1,true);}
                last=null;continue;
            }
            session.CheckRepeatItem(check.Item,refresh);
            Point cursor;
            Guard();
            if(!GetCursorPos(out cursor) || cursor!=anchor || GetAncestor(WindowFromPoint(cursor),2)!=window)continue;
            previous=check.Debits;
            try{Mouse(true);if(!held)continue;Pause(firstClick?85:25);}
            finally{Mouse(false);}
            clicked=locatedPrice;
            balance=count==0?check.Coins:Math.Min(check.Coins,balance-due);
            due=frame.Price;
            count++;
            pending=true;
            refresh=false;
            started=clock.ElapsedMilliseconds;
            last=null;
            Report("Checking appraisal "+count+" | "+due+" C$",session.Rod,-1,-1,true);
        }
    }
}
internal sealed partial class ReadonlySession
{
    internal sealed class RepeatState{
        internal long Price,Coins=-1,Item;
        internal Dictionary<long,long> Debits=new Dictionary<long,long>();
        internal string Info,Notice;
    }
    internal static long RepeatPrice(string label){
        var text=CleanItem(label).Trim('[',']','"', ' ');
        var match=Regex.Match(text,@"^Can you appraise it again\?\s*\[\s*([1-9]\d*(?:,\d{3})*)\s*C\$\s*$",RegexOptions.IgnoreCase);
        long price;
        return match.Success && Int64.TryParse(match.Groups[1].Value.Replace(",",""),out price)?price:0;
    }
    internal void CheckRepeatItem(long current,bool paid){
        Require(current!=0 && (current==tool || paid) && ChildClass(character,"Tool")==current && Name(current)==Rod,
            "Held item changed. Appraisal stopped.");
        tool=current;
    }
    internal RepeatState RepeatFrame(){
        ValidateFrame(false);
        CheckTyping();
        long current=ChildClass(character,"Tool");
        if(current==0 || IsTotem(Name(current)))return new RepeatState();
        if(tool==0 || IsTotem(Rod)){tool=current;Rod=Name(current);}
        Require(Name(current)==Rod,"Held fish changed. Appraisal stopped.");
        var frame=new RepeatState{Item=current};
        long info=PathOf(character,"fishinfo","Info");
        if(info==0)return frame;
        long label=Child(info,"_Name"),sub=Child(info,"Subvalues");
        if(label!=0 && Flag(label,"Visible") && CleanItem(FoodLabel(label)).Length>0 && sub!=0){
            frame.Info=Flag(sub,"Visible")?CleanItem(FoodLabel(sub)):"";
            if(frame.Info=="" && Flag(sub,"Visible"))frame.Info=null;
        }
        long safe=PathOf(gui,"hud","safezone");
        long coins=Child(safe,"coins");
        long amount;
        if(coins!=0 && Int64.TryParse(CleanItem(FoodLabel(coins)).Replace("C$","").Replace(",","").Trim(),out amount))frame.Coins=amount;
        if(safe==0)return frame;
        long changes=Child(safe,"StatChangeList");
        if(changes!=0)foreach(long change in Children(changes)){
            string debit=Name(change);
            if(debit.StartsWith("-") && debit.EndsWith(" C$") && Int64.TryParse(debit.Substring(1,debit.Length-4).Replace(",",""),out amount))
                frame.Debits[change]=amount;
        }
        long notices=Child(safe,"reflections");
        if(notices!=0)foreach(long entry in Children(notices)){
            if(Name(entry)!="ReflectionTemplate" || !Flag(entry,"Visible"))continue;
            long title=Child(entry,"Label");
            if(title==0 || !FoodLabel(title).StartsWith("Appraised",StringComparison.OrdinalIgnoreCase))continue;
            foreach(long detail in Children(Child(entry,"Details"))){
                if(Name(detail)!="ExtraLabel" || !Flag(detail,"Visible"))continue;
                string line=CleanItem(FoodLabel(detail));
                if(Regex.IsMatch(line,@"^Mutation (Changed|Gained|Added)",RegexOptions.IgnoreCase))frame.Notice+=" "+line;
            }
        }
        long menu=Child(gui,"options");
        if(menu==0 || Class(menu)!="BillboardGui")return frame;
        long zone=Child(menu,"safezone"),option=Child(zone,"1option");
        long button=Child(option,"button"),text=Child(option,"text");
        if(zone!=0 && option!=0 && button!=0 && text!=0 && Flag(zone,"Visible") && Flag(option,"Visible") &&
            Flag(button,"Visible") && Flag(text,"Visible") && Class(button)=="ImageButton")
            frame.Price=RepeatPrice(FoodLabel(text));
        return frame;
    }
}
internal sealed partial class ReadonlySession
{
    internal long SearchBox(out PointF center){
        long box=PathOf(Inventory(),"Topbar","Search","TextBox");
        Bounds bounds;
        Require(box!=0 && Class(box)=="TextBox","Inventory search field unavailable.");
        Require(VisibleBounds(box,out bounds),"Inventory search field hidden.");
        center=new PointF((float)bounds.Center,(float)(bounds.Y+bounds.Height/2));
        return box;
    }
    internal void VerifySearch(long box){
        ValidateFrame(true,false,true);
        PointF p;
        Require(SearchBox(out p)==box && FocusedInput()==box,"Inventory search lost focus.");
    }
    internal bool FilterReady(string item){
        long grid=Child(Inventory(),"itemContainer");
        bool found=false;
        foreach(long tile in Children(grid)){
            if(Name(tile)!="ItemTemplate" || !Flag(tile,"Visible"))continue;
            string name=CleanItem(GuiText(Child(tile,"ItemName")));
            if(name==item)found=true;
            else if(!name.EndsWith(" "+item,StringComparison.OrdinalIgnoreCase))return false;
        }
        return found;
    }
}
internal sealed partial class FishingRun
{
    void SearchRelic(ReadonlySession s,string item){
        s.ValidateFrame(true,false,true);s.CheckTyping();
        PointF point,check;
        long box=s.SearchBox(out point);
        PointAt(s,point);Pause(65);
        if(s.SearchBox(out check)!=box || check!=point)throw new InvalidOperationException("Inventory moved.");
        Click();Pause(160);
        s.VerifySearch(box);
        for(int i=0;i<2;i++){
            s.VerifySearch(box);
            Guard();
            // One SendInput batch, releasing both keys even on a partial send.
            Input ctrl=new Input{type=1,key=17},up=ctrl,a=new Input{type=1,key=65},aUp=a;
            up.keyFlags=aUp.keyFlags=2;
            if(GetAsyncKeyState(17)<0 || GetAsyncKeyState(65)<0)throw new InvalidOperationException("Release Ctrl and A before recharge.");
            Guard();
            uint sent=SendInput(4,new[]{ctrl,a,aUp,up},40);
            if(sent!=4){
                if(sent==2)Emit(aUp,up);
                else if(sent>0)Emit(up);
                throw new InvalidOperationException("Could not select inventory search text.");
            }
            Pause(40);s.VerifySearch(box);Tap(8,14);Pause(40);
        }
        foreach(char c in "mutation:no "+item.ToLowerInvariant()){
            s.VerifySearch(box);
            Input press=new Input{type=1,scan=c,keyFlags=4},release=press;
            release.keyFlags=6;
            Guard();
            uint sent=SendInput(2,new[]{press,release},40);
            if(sent==1)Emit(release);
            if(sent!=2)throw new InvalidOperationException("Inventory search interrupted.");
            Pause(40);
        }
        long deadline=clock.ElapsedMilliseconds+4000;
        do{
            Pause(80);s.VerifySearch(box);
            if(!s.FilterReady(item))continue;
            s.VerifySearch(box);Tap(13,28);Pause(200);
            s.ValidateFrame(true,false,true);s.CheckTyping();
            if(s.FilterReady(item))return;
            break;
        }while(clock.ElapsedMilliseconds<deadline);
        throw new InvalidOperationException("Filtered inventory did not show an exact "+item+". No relic used.");
    }
}

// One lifetime per Trident window. Only the aquarium timestamp survives exit.
internal sealed class FishingSession
{
    internal int Caught,Lost,Totems,Timeouts;
    internal readonly System.Diagnostics.Stopwatch Uptime=System.Diagnostics.Stopwatch.StartNew();
    readonly string file;
    long lastAquarium;
    internal FishingSession(string settings){
        file=Path.Combine(settings,"aquarium-last-check.txt");
        if(File.Exists(file)){
            long saved;
            if(Int64.TryParse(File.ReadAllText(file),out saved) && saved>0 && saved<=DateTime.MaxValue.Ticks)
                lastAquarium=saved;
        }
    }
    internal bool AquariumDue(double minutes,DateTime utc){
        return lastAquarium==0 || utc.Ticks-lastAquarium>=TimeSpan.FromMinutes(minutes).Ticks;
    }
    internal void CheckedAquarium(DateTime utc){
        lastAquarium=utc.Ticks;
        string temp=file+".tmp";
        File.WriteAllText(temp,lastAquarium.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if(File.Exists(file))File.Replace(temp,file,null);
        else File.Move(temp,file);
    }
    internal FishingSnapshot Snapshot(){
        return new FishingSnapshot{phase="Stopped",rod="",power=-1,progress=-1,elapsed=Uptime.Elapsed,
            caught=Caught,lost=Lost,totems=Totems,timeouts=Timeouts};
    }
}

