/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// Trident Macro local WebView2 host. AGPL-3.0-only.
// Standalone C# host for diagnostics and standard fishing.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

public sealed partial class TridentWebHost : Form
{
    const string Home = "https://trident.local/index.html";
    readonly string assets, dataFolder;
    readonly OffsetCatalog offsets;
    readonly WebView2 view;
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    bool ready = false, failed = false;
    bool probeBusy;
    readonly FishingSession sessionStats;
    readonly Timer rodDisplayTimer=new Timer{Interval=3000};
    int rodGeneration;
    bool checkingRod;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    bool applyingCornerShape;


    Size shapedSize;

    // Use an actual borderless form; no painted Win32 sizing frame remains.
    // Keep system minimize/maximize commands, without native border styles.
    protected override CreateParams CreateParams
    {
        get {
            CreateParams cp = base.CreateParams;
            cp.Style &= ~0x00C40000; // WS_CAPTION | WS_THICKFRAME
            cp.Style |= 0x000B0000; // WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX
            cp.ExStyle &= ~0x00020300; // static, window and client edges
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0x312 && !Licensed)return;
        if(m.Msg==0x312 && m.WParam.ToInt32()==78){CaptureAltar();return;}
        if(m.Msg==0x312 && m.WParam.ToInt32()>=71 && m.WParam.ToInt32()<=74){
            Shortcut(m.WParam.ToInt32());return;
        }
        base.WndProc(ref m);
        // Keep maximized borderless windows clear of the taskbar.
        if (m.Msg == 0x0024 && m.LParam != IntPtr.Zero) { // WM_GETMINMAXINFO
            Screen screen = Screen.FromHandle(m.HWnd);
            Rectangle monitor = screen.Bounds, area = screen.WorkingArea;
            Marshal.WriteInt32(m.LParam, 8, area.Width);
            Marshal.WriteInt32(m.LParam, 12, area.Height);
            Marshal.WriteInt32(m.LParam, 16, area.Left - monitor.Left);
            Marshal.WriteInt32(m.LParam, 20, area.Top - monitor.Top);
        }
    }

    const int EdgeLeft = 1, EdgeRight = 2, EdgeTop = 4, EdgeBottom = 8;
    int resizeEdge;
    Point resizeOrigin;
    Rectangle resizeBounds;

    int ResizeEdgeAt(Point p)
    {
        if (WindowState != FormWindowState.Normal) return 0;
        int edge = 6;
        if (edge <= 0) return 0;
        bool l = p.X < edge, r = p.X >= ClientSize.Width - edge;
        bool t = p.Y < edge, d = p.Y >= ClientSize.Height - edge;
        if (!(l || r || t || d)) return 0;
        int corner = edge * 4;
        if (t || d) {
            l |= p.X < corner;
            r |= p.X >= ClientSize.Width - corner;
        }
        if (l || r) {
            t |= p.Y < corner;
            d |= p.Y >= ClientSize.Height - corner;
        }
        return (l ? EdgeLeft : 0) | (r ? EdgeRight : 0) |
            (t ? EdgeTop : 0) | (d ? EdgeBottom : 0);
    }

    static Cursor ResizeCursor(int edge)
    {
        bool horizontal = (edge & (EdgeLeft | EdgeRight)) != 0;
        bool vertical = (edge & (EdgeTop | EdgeBottom)) != 0;
        if (horizontal && vertical)
            return edge == (EdgeLeft | EdgeTop) || edge == (EdgeRight | EdgeBottom)
                ? Cursors.SizeNWSE : Cursors.SizeNESW;
        if (horizontal) return Cursors.SizeWE;
        if (vertical) return Cursors.SizeNS;
        return Cursors.Default;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        BeginEdgeDrag(ResizeEdgeAt(e.Location));
    }

    void BeginEdgeDrag(int edge)
    {
        if (WindowState != FormWindowState.Normal || (Control.MouseButtons & MouseButtons.Left)==0) return;
        resizeEdge = edge;
        if (resizeEdge == 0) return;
        resizeOrigin = MousePosition;
        resizeBounds = Bounds;
        Capture = true;
        Cursor = ResizeCursor(resizeEdge);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (resizeEdge == 0 || !Capture) {
            resizeEdge = 0;
            Cursor = ResizeCursor(ResizeEdgeAt(e.Location));
            return;
        }
        Point now = MousePosition;
        int dx = now.X - resizeOrigin.X, dy = now.Y - resizeOrigin.Y;
        int l = resizeBounds.Left, r = resizeBounds.Right;
        int t = resizeBounds.Top, b = resizeBounds.Bottom;
        if ((resizeEdge & EdgeLeft) != 0) l = Math.Min(r - MinimumSize.Width, l + dx);
        if ((resizeEdge & EdgeRight) != 0) r = Math.Max(l + MinimumSize.Width, r + dx);
        if ((resizeEdge & EdgeTop) != 0) t = Math.Min(b - MinimumSize.Height, t + dy);
        if ((resizeEdge & EdgeBottom) != 0) b = Math.Max(t + MinimumSize.Height, b + dy);
        Bounds = Rectangle.FromLTRB(l, t, r, b);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && resizeEdge != 0) {
            resizeEdge = 0;
            Capture = false;
            Cursor = Cursors.Default;
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture) { resizeEdge = 0; Cursor = Cursors.Default; }
        base.OnMouseCaptureChanged(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (resizeEdge == 0) Cursor = Cursors.Default;
        base.OnMouseLeave(e);
    }

    internal static double InterfaceZoom(int width, int height, int minWidth, int minHeight)
    {
        // Keep fractional growth between the minimum size and its multiples.
        double scale = Math.Min((double)width / minWidth, (double)height / minHeight);
        return Math.Min(5.0, 0.90 * Math.Max(1.0, scale));
    }

    void ScaleInterface()
    {
        if (IsDisposed || WindowState == FormWindowState.Minimized || view.CoreWebView2 == null) return;

        double zoom = InterfaceZoom(view.ClientSize.Width, view.ClientSize.Height, MinimumSize.Width, MinimumSize.Height);
        if (Math.Abs(view.ZoomFactor - zoom) > 0.0001) view.ZoomFactor = zoom;
    }

    public static void Run(string assets, string dataFolder, string catalogFolder)
    {
#if ACCESS_TEST
        using(var gate=new AccessGate()){
            if(gate.ShowDialog()!=DialogResult.OK)return;
            using(var window=new TridentWebHost(assets,dataFolder,catalogFolder))gate.RunChecked(window);
        }
#else
        using (var window = new TridentWebHost(assets, dataFolder, catalogFolder))
            Application.Run(window);
#endif
    }

    TridentWebHost(string assets, string dataFolder, string catalogFolder)
    {
        this.assets = assets;
        this.dataFolder = dataFolder;
        this.offsets = new OffsetCatalog(catalogFolder);
        sessionStats=new FishingSession(Directory.GetParent(offsets.Folder).FullName);
        Text = "Trident Macro - C# development (Phase 2)";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(720, 490);
        MinimumSize = new Size(720, 490);
        BackColor = Color.FromArgb(16, 19, 21);
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = Padding.Empty;
        try {
            var iconPath = Path.GetFullPath(Path.Combine(assets, "..", "..", "..", "images", "Trident.ico"));
            if (File.Exists(iconPath)) Icon = new Icon(iconPath);
        } catch {}
        view = new WebView2();
        view.DefaultBackgroundColor = BackColor;
        view.Dock = DockStyle.Fill;
        Controls.Add(view);
        rodDisplayTimer.Tick+=(s,e)=>RefreshIdleRod();
        FormClosing += OnClosing;
        Resize += (s, e) => {  ApplyRoundedShape(); PublishWindowState(); };
        LocationChanged += (s,e)=>AlignEdges();
        VisibleChanged += (s,e)=>AlignEdges();
        Shown += OnShown;
    }

    async void OnShown(object sender, EventArgs args)
    {
        try {
            int dark = 1;
            DwmSetWindowAttribute(Handle, 20, ref dark, 4);

            // Suppress the DWM outline in addition to the removed native frame.
            int noBorder = unchecked((int)0xFFFFFFFE);
            DwmSetWindowAttribute(Handle, 34, ref noBorder, 4);
            // Disable system-drawn material behind the remaining frame.
            int noBackdrop = 1;
            DwmSetWindowAttribute(Handle, 38, ref noBackdrop, 4);
            ApplyFrameColor(BackColor);
            
            ApplyRoundedShape();
            var environment = await CoreWebView2Environment.CreateAsync(null, dataFolder, null);
            await view.EnsureCoreWebView2Async(environment);
            if (IsDisposed) return;
            view.SizeChanged += delegate { ScaleInterface(); };
            ScaleInterface();
            CoreWebView2 core = view.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsWebMessageEnabled = true;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.IsNonClientRegionSupportEnabled = true;
            core.SetVirtualHostNameToFolderMapping("trident.local", assets, CoreWebView2HostResourceAccessKind.Deny);
            core.NavigationStarting += (s, e) => { if (e.Uri != Home) e.Cancel = true; };
            core.FrameNavigationStarting += (s, e) => { e.Cancel = true; };
            core.NewWindowRequested += (s, e) => { e.Handled = true; };
            core.PermissionRequested += (s, e) => { e.State = CoreWebView2PermissionState.Deny; };
            core.DownloadStarting += (s, e) => { e.Cancel = true; };
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (s, e) => {
                Uri uri;
                if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out uri) || uri.Scheme != "https" || uri.Host != "trident.local")
                    e.Response = core.Environment.CreateWebResourceResponse(new MemoryStream(new byte[0]), 403, "Forbidden", "Content-Type: text/plain");
            };
            core.WebMessageReceived += OnMessage;
            core.ProcessFailed += (s,e) => Fail("The WebView2 renderer stopped.");
            core.NavigationCompleted += (s,e) => { if (!e.IsSuccess) Fail("Could not load the local Trident interface."); };
            core.Navigate(Home);
        } catch (Exception ex) { Fail(ex.Message); }
    }

    // This address is fixed at build time. Never accept a user-selected issuer.
    const string ActivationUrl="https://trident-licenses.nyx-999alt.workers.dev/activate";
    bool licenseBusy;
    static long UnixNow(){return (DateTime.UtcNow.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond;}
    sealed class DeviceReply {
        public string status{get;set;}
        public long expires{get;set;}
        public long issued{get;set;}
        public long until{get;set;}
        public string nonce{get;set;}
        public string[] schedule{get;set;}
    }
    static System.Security.Cryptography.CngKey OpenDeviceKey(){
        const string name="Trident.Device.v1";
        var provider=System.Security.Cryptography.CngProvider.MicrosoftSoftwareKeyStorageProvider;
        if(System.Security.Cryptography.CngKey.Exists(name,provider))
            return System.Security.Cryptography.CngKey.Open(name,provider);
        var options=new System.Security.Cryptography.CngKeyCreationParameters{
            Provider=provider,ExportPolicy=System.Security.Cryptography.CngExportPolicies.None,
            KeyUsage=System.Security.Cryptography.CngKeyUsages.Signing
        };
        return System.Security.Cryptography.CngKey.Create(System.Security.Cryptography.CngAlgorithm.ECDsaP256,name,options);
    }
    static string DeviceProof(string key,System.Security.Cryptography.CngKey identity){
        using(var signer=new System.Security.Cryptography.ECDsaCng(identity)){
            signer.HashAlgorithm=System.Security.Cryptography.CngAlgorithm.Sha256;
            byte[] blob=identity.Export(System.Security.Cryptography.CngKeyBlobFormat.EccPublicBlob);
            if(blob.Length!=72)throw new InvalidDataException();
            byte[] point=new byte[65];point[0]=4;
            Buffer.BlockCopy(blob,8,point,1,64);
            string device=Convert.ToBase64String(point);
            string nonce=Guid.NewGuid().ToString("N");
            long time=UnixNow();
            string message=String.Join("\n","trident-v1",key,device,nonce,time.ToString(System.Globalization.CultureInfo.InvariantCulture));
            string signature=Convert.ToBase64String(signer.SignData(Encoding.UTF8.GetBytes(message)));
            return new JavaScriptSerializer().Serialize(new {key,device,nonce,time,signature});
        }
    }
    static async Task<DeviceReply> LicenseRequest(string key){
        string proof;
        using(var identity=OpenDeviceKey())proof=DeviceProof(key,identity);
        var handler=new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false,UseCookies=false};
        using(var client=new System.Net.Http.HttpClient(handler)){
            client.Timeout=TimeSpan.FromSeconds(15);
            client.MaxResponseContentBufferSize=4096;
            using(var content=new System.Net.Http.StringContent(proof,Encoding.UTF8,"application/json"))
            using(var response=await client.PostAsync(ActivationUrl,content)){
                response.EnsureSuccessStatusCode();
                var parser=new JavaScriptSerializer();
                var result=parser.Deserialize<DeviceReply>(await response.Content.ReadAsStringAsync());
                var sent=parser.Deserialize<Dictionary<string,object>>(proof);
                if(result!=null && result.status=="ok" && !ValidGrant(result,(string)sent["nonce"],UnixNow()))
                    throw new InvalidDataException("Invalid session response.");
                return result;
            }
        }
    }

    readonly Timer expiryTimer=new Timer{Interval=1000};
    long expiresAt;
    string planName;
    string activeKey;
    volatile Grant currentGrant;
    bool refreshing;
    long nextRefresh;
    static bool ValidGrant(DeviceReply r,string nonce,long now){
        if(r==null || r.status!="ok" || string.IsNullOrEmpty(nonce) || r.nonce!=nonce ||
           r.expires>253402300799L || r.issued<now-120 || r.issued>now+120 ||
           r.until<=now || r.until>r.expires || r.until<=r.issued || r.until-r.issued>600 ||
           r.schedule==null || r.schedule.Length!=8)return false;
        for(int i=0;i<8;i++){
            string action=r.schedule[i];
            if(action=="cast" && i==0)continue;
            if(action=="totems" && (i&1)!=0)continue;
            if(action=="recharge" && (i&2)!=0)continue;
            if(action=="aquarium" && (i&4)!=0)continue;
            return false;
        }
        return true;
    }
    sealed class Grant {
        internal readonly DeviceReply Data;
        internal readonly Stopwatch Age=Stopwatch.StartNew();
        internal readonly long Duration;
        internal Grant(DeviceReply data){
            Data=data;Duration=Math.Min(data.until-data.issued,data.until-UnixNow());
        }
        internal bool Active {get{return UnixNow()<Data.until && Age.Elapsed.TotalSeconds<Duration;}}
    }
    bool Licensed {get{var g=currentGrant;return g!=null && g.Active;}}
    void AcceptGrant(DeviceReply data){
        expiresAt=data.expires;
        currentGrant=new Grant(data);
        nextRefresh=420;
    }
    string[] SessionActions(){
        var g=currentGrant;
        return g!=null && g.Active?g.Data.schedule:null;
    }
    static string KeyPath {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TridentMacroCSharp","license.bin"); }
    }
    static void ForgetKey(string path){
        try{File.Delete(path);}catch(Exception){}
    }
    static string ReadSavedKey(string path){
        try{
            var file=new FileInfo(path);
            if(!file.Exists || file.Length>4096)return null;
            var bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
            try{
                string value=Encoding.UTF8.GetString(bytes);
                if(Regex.IsMatch(value,@"\A[a-zA-Z0-9_-]{1,256}\z"))return value;
            }finally{Array.Clear(bytes,0,bytes.Length);}
            ForgetKey(path);
        }catch(CryptographicException){ForgetKey(path);}
        catch(Exception){}
        return null;
    }
    static bool SaveKey(string path,string value){
        string temp=path+"."+Guid.NewGuid().ToString("N");
        var bytes=Encoding.UTF8.GetBytes(value);
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(temp,ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
            return true;
        }catch(Exception){return false;}
        finally{Array.Clear(bytes,0,bytes.Length);ForgetKey(temp);}
    }
    void LicenseNotice(string error,bool retry=false){
        if(IsDisposed || Disposing || failed || view.CoreWebView2==null)return;
        view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="license_result",ok=Licensed,error,retry,plan=planName,expires=expiresAt}));
    }
    async void ExpireLicense(object sender,EventArgs args){
        var g=currentGrant;
        if(g==null || !g.Active){EndSession();return;}
        if(refreshing || g.Age.Elapsed.TotalSeconds<nextRefresh || (g.Data.until==expiresAt && g.Duration<=420))return;
        refreshing=true;
        try{
            var key=activeKey;
            var result=await Task.Run(()=>LicenseRequest(key));
            if(IsDisposed || Disposing || g!=currentGrant)return;
            if(!g.Active || (result!=null && (result.status=="bound" || result.status=="invalid"))){
                if(result!=null && (result.status=="bound" || result.status=="invalid"))ForgetKey(KeyPath);
                EndSession();return;
            }
            if(result!=null && result.status=="ok")AcceptGrant(result);
        }catch(Exception){ /* A transport failure never extends the existing grant. */ }
        finally{refreshing=false;if(currentGrant==g)nextRefresh=g.Age.ElapsedMilliseconds/1000+30;}
    }
    void EndSession(){
        if(expiresAt<=UnixNow())ForgetKey(KeyPath);
        currentGrant=null;activeKey=null;
        expiryTimer.Stop();
        ready=false;
        if(run!=null)run.Stop("License expired");
        Close();
    }
    async void VerifyLicense(Dictionary<string,object> message){
        if(licenseBusy || Licensed || failed)return;
        object raw;
        bool restore=message==null;
        string key=restore?ReadSavedKey(KeyPath):message.TryGetValue("key",out raw)?(raw as string??"").Trim():"";
        if(restore && key==null){LicenseNotice("");return;}
        if(!Regex.IsMatch(key,@"\A[a-zA-Z0-9_-]{1,256}\z")){LicenseNotice("Enter a valid license key.");return;}
        licenseBusy=true;
        try{
            var result=await Task.Run(()=>LicenseRequest(key));
            if(result==null || (result.status!="ok" && result.status!="invalid" && result.status!="bound")){LicenseNotice("The license service is unavailable.",restore);return;}
            if(restore && (result.status=="invalid" || result.status=="bound"))ForgetKey(KeyPath);
            if(result.status=="bound"){LicenseNotice("This key is linked to a different device or Windows account.");return;}
            long expiry=result.status=="ok" && result.expires<=253402300799L ? result.expires : 0;
            if(IsDisposed || Disposing || failed)return;
            long now=UnixNow();
            if(expiry<=now){if(restore)ForgetKey(KeyPath);LicenseNotice("Invalid or expired Trident key.");return;}
            activeKey=key;planName=Regex.IsMatch(key,@"^TRD_[a-f0-9]{64}$") ? (expiry==253402214400L ? "Lifetime" : "Monthly") : "Free (Work.ink)";
            AcceptGrant(result);
            bool saved=restore || SaveKey(KeyPath,key);
            expiryTimer.Tick+=ExpireLicense;
            expiryTimer.Start();
            LicenseNotice(saved?"":"Could not save your key on this PC.");
        }catch(Exception){LicenseNotice("Device verification failed. Check your connection and retry.",restore);}
        finally{licenseBusy=false;}
    }

    void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (e.Source != Home) return;
        try {
            string raw = e.WebMessageAsJson;
            if (raw.Length > 65536) return;
            var message = json.Deserialize<Dictionary<string,object>>(raw);
            object value;
            if (!message.TryGetValue("action", out value) || !(value is string)) return;
            string action = (string)value;
            if(action=="resize_edge"){
                object edge;
                if(message.TryGetValue("edge",out edge) && edge is int &&
                    Array.IndexOf(new int[]{1,2,4,8,5,6,9,10},(int)edge)>=0)
                    BeginEdgeDrag((int)edge);
                return;
            }
            if(action=="window_transparency"){
                object amount;
                if(message.TryGetValue("percent",out amount) && amount is int){
                    Opacity=1.0-Math.Max(0,Math.Min(65,(int)amount))/100.0;
                    edgeColor=Color.Empty;
                    ApplyRoundedShape();
                }
                return;
            }
            if(action=="frame_color"){
                object rawColor;
                if(message.TryGetValue("background",out rawColor) && rawColor is string &&
                    Regex.IsMatch((string)rawColor,@"\A#[0-9a-fA-F]{6}\z")){
                    Color next=ColorTranslator.FromHtml((string)rawColor);
                    if(next.ToArgb()!=BackColor.ToArgb())ApplyFrameColor(next);
                }
                return;
            }
            if(action=="license_state"){if(Licensed)LicenseNotice("");else VerifyLicense(null);return;}
            if(action=="license_open_link"){
                if(!Licensed && !licenseBusy){
                    bool launched=false;
                    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://trident-macro.pages.dev/#key"){UseShellExecute=true});launched=true;}
                    catch(ExternalException){}
                    view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="license_link",launched}));
                }
                return;
            }
            if(action=="license_check"){VerifyLicense(message);return;}
            if(!Licensed && action!="window_close" && action!="window_minimize" && action!="window_toggle_maximize")return;
            if (action == "ready") {
                if(!ready) InitKeys();else KeyState("");
                ready = true;
                PublishWindowState();
                if(run==null)view.CoreWebView2.PostWebMessageAsJson(json.Serialize(sessionStats.Snapshot()));
                PublishCatalog("");
                if(run==null) CheckConnection(true);
                return;
            }
            if (!ready && !action.StartsWith("window_")) return;
            if(action.StartsWith("config_") || action=="configs_folder" || action=="settings_folder"){
                if(run==null) Profiles(action,message);
                return;
            }
            switch (action) {
                
                case "hotkey": SetShortcut(message);break;
                case "native_ui": if(run==null)NativeControls();break;
                case "stop_appraise": Shortcut(72);break;
                case "check_totems": if(run==null)CheckConnection(false,true);break;
                case "hook": if(run==null) ConfigureHook(message);break;
                case "pin": TopMost=message["enabled"] is bool && (bool)message["enabled"];break;
                case "fish_stop": if(run!=null) run.Stop("Stop button"); break;
                case "altar_start":
                    if(!message.ContainsKey("altarRelic"))break;
                    goto case "fish_start";
                case "fish_start":
                    if(probeBusy) PublishCatalog("Wait for the connection check to finish.");
                    else if(run==null) StartFishing(json.Deserialize<Dictionary<string,double>>(json.Serialize(message["options"])),message);
                    break;
                case "window_minimize":
                    WindowState = FormWindowState.Minimized; break;
                case "window_toggle_maximize":
                    WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; break;
                case "window_close":
                    BeginInvoke((MethodInvoker)delegate { Close(); }); break;
                case "reattach_rod":
                case "probe_connection":
                    if(run==null) CheckConnection(action=="reattach_rod"); break;
                case "offset_source":
                case "offset_clear":
                    if(run!=null || probeBusy)break;
                    if(action=="offset_clear")offsets.SetSource("");
                    else using(var picker=new FolderBrowserDialog{Description="Choose your local folder of version-specific JSON files."}){
                        if(picker.ShowDialog(this)!=DialogResult.OK)break;
                        offsets.SetSource(picker.SelectedPath);
                    }
                    PublishCatalog("Local library updated.");
                    CheckConnection(false);
                    break;
                case "online_offsets":
                    if(run==null && !probeBusy){
                        File.WriteAllText(FeedPreference,Convert.ToBoolean(message["enabled"])?"1":"0");
                        CheckConnection(false);
                    }
                    break;
                case "check_release":
                case "download_release":
                    QueryRelease(Convert.ToString(message["url"]),action=="download_release");
                    break;
                case "release_install":
                case "release_restore":
                    if(run==null && !probeBusy)TridentRelease.Choose(this,action=="release_restore");
                    break;
                case "offset_refresh":
                    PublishCatalog(""); break;
                case "offset_import":
                    if (!probeBusy && run==null) ImportOffsets(); break;
                case "offset_folder":
                    Process.Start(new ProcessStartInfo(offsets.Folder) { UseShellExecute = true }); break;
                case "credits":
                    var document = Path.GetFullPath(Path.Combine(assets, "..", "..", "..", "NOTICE"));
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + document + "\"") { UseShellExecute = false });
                    break;
                default:

                    break;
            }
        } catch (Exception ex) {
            PublishCatalog("Operation failed: " + ex.Message);
        }
    }

    void ImportOffsets()
    {
        using (var picker = new OpenFileDialog()) {
            picker.Filter = "JSON offset files (*.json)|*.json";
            picker.CheckFileExists = true;
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            var item = offsets.Read(picker.FileName);
            if (offsets.Contains(item.Version) &&
                MessageBox.Show(this, "Replace the saved file for " + item.Version + "?", "Replace offset file",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            rodGeneration++;rodDisplayTimer.Stop();
            offsets.Save(item);
            rodDisplayTimer.Start();
            PublishProbe(new ProbeResult { status = "Not checked", detail = "The local catalog changed. Check the running client again." });
            PublishCatalog("Imported " + item.Version + ". Format checked; not verified against a live game.");
        }
    }

    string lastProbeKey="",lastLookupBuild="";
    DateTime retryLookupUtc=DateTime.MinValue;
    static string ProbeKey(ProbeResult p){return p.build+"|"+p.status;}
    internal static bool LookupDue(string status,string build,string lastBuild,bool enabled,DateTime now,DateTime retry){
        return enabled && status=="No matching offsets" && !String.IsNullOrEmpty(build) &&
            (build!=lastBuild || now>=retry);
    }
    async void RefreshIdleRod(){
        if(!ready || failed || run!=null || probeBusy || checkingRod)return;
        int generation=rodGeneration;
        checkingRod=true;
        try{
            var result=await Task.Run(()=>ConnectionProbe.Run(offsets.Folder));
            if(!ready || failed || run!=null || generation!=rodGeneration)return;
            if(LookupDue(result.status,result.build,lastLookupBuild,FeedEnabled,DateTime.UtcNow,retryLookupUtc)){
                CheckConnection(false);
                return;
            }
            if(ProbeKey(result)!=lastProbeKey){
                PublishProbe(result);
                if(result.verified)PublishCatalog("");
            }
            if(!result.verified)return;
            view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="idle_rod",result.rod,result.rodSlot,result.slots}));
        }catch(Exception ex){
            if(ready && !IsDisposed && generation==rodGeneration && run==null)
                PublishProbe(new ProbeResult{status="Check failed",detail=ex.Message});
        }
        finally{checkingRod=false;}
    }
    string FeedPreference{get{return Path.Combine(Directory.GetParent(offsets.Folder).FullName,"online-offsets.txt");}}
    bool FeedEnabled{get{return File.Exists(FeedPreference) && File.ReadAllText(FeedPreference).Trim()=="1";}}
    async void CheckConnection(bool reattach,bool slots=false)
    {
        if (probeBusy) return;
        rodGeneration++;
        rodDisplayTimer.Stop();
        probeBusy = true;
        try {
            if(!slots) PublishProbe(new ProbeResult { status = "Checking", detail = "Checking the currently running client and its matching local file." });
            bool online=FeedEnabled;
            string folder=offsets.Folder;
            var local=await Task.Run(()=>ConnectionProbe.Run(folder,null,false,slots));
            if(IsDisposed || !ready)return;
            ProbeResult result=local;
            if(online && local.status=="No matching offsets"){
                lastLookupBuild=local.build;
                retryLookupUtc=DateTime.UtcNow.AddMinutes(5);
                if(!slots)PublishProbe(new ProbeResult{build=local.build,status="Updating",detail="Looking for a compatible Roblox build."});
                result=await Task.Run(()=>TridentOnline.MissingBuild(folder,local,slots));
            }
            if (!IsDisposed && ready){
                if(result.verified){rodDisplayTimer.Start();PublishCatalog("");}
                if(panel!=null)panelStatus.Text=result.status+" "+result.rod;
                if(slots)view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="hotbar",result.rod,result.rodSlot,slots=result.slots,error=result.verified?"":result.detail}));
                else PublishProbe(result);

            }
        } catch (Exception ex) {
            if (!IsDisposed) PublishProbe(new ProbeResult { status = "Check failed", detail = ex.Message });
        } finally { probeBusy = false; if(ready && !IsDisposed && run==null)rodDisplayTimer.Start(); }
    }

    void PublishProbe(ProbeResult result)
    {
        if (!ready || IsDisposed || view.CoreWebView2 == null) return;
        lastProbeKey=ProbeKey(result);
        view.CoreWebView2.PostWebMessageAsJson(json.Serialize(result));
    }

    void PublishCatalog(string message)
    {
        if (!ready || IsDisposed || view.CoreWebView2 == null) return;
        view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {
            type = "offset_catalog", versions = offsets.List(), source=offsets.Source, online=FeedEnabled, message = message
        }));
    }

    void PublishWindowState()
    {
        if (!ready || IsDisposed || view == null || view.CoreWebView2 == null) return;
        try {
            view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {
                type = "window_state",
                radiusPx = (int)Math.Round(24.0*Math.Max(96u,GetDpiForWindow(Handle))/96),
                maximized = WindowState == FormWindowState.Maximized
            }));
        } catch (Exception ex) { Debug.WriteLine(ex.GetType().Name); }
    }

    // The main region contains only completely covered pixels. Four small
    // click-through surfaces supply fractional coverage along the outside arc.
    sealed class CornerEdge : Form {
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr bmp);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get {var cp=base.CreateParams;cp.ExStyle|=0x080800A0;return cp;}
        }
        internal CornerEdge(){
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
        }
        internal void PaintEdge(Bitmap bitmap,Point pos){
            Bounds=new Rectangle(pos,bitmap.Size);
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bmp=IntPtr.Zero,old=IntPtr.Zero;
            try{
                bmp=bitmap.GetHbitmap(Color.FromArgb(0));
                old=SelectObject(dc,bmp);
                Point origin=Point.Empty;Size size=bitmap.Size;
                int blend=0x01ff0000;
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2))
                    throw new InvalidOperationException("Corner blending unavailable.");
            }finally{
                if(old!=IntPtr.Zero)SelectObject(dc,old);
                if(bmp!=IntPtr.Zero)DeleteObject(bmp);
                DeleteDC(dc);
            }
        }
    }
    readonly CornerEdge[] edges=new CornerEdge[4];
    int edgeRadius;
    Color edgeColor;
    bool useSystemShape;
    internal static int CornerCoverage(int r,int x,int y){
        int n=0;
        for(int i=1;i<16;i+=2)for(int j=1;j<16;j+=2){
            int dx=(r-x)*16-i,dy=(r-y)*16-j;
            if(dx*dx+dy*dy<=256*r*r)n++;
        }
        return (n*255+32)/64;
    }
    Point EdgeLocation(int k,int r){
        return new Point(Left+((k&1)==0?0:Width-r),Top+((k&2)==0?0:Height-r));
    }
    void AlignEdges(){
        if(edges==null || applyingCornerShape || useSystemShape || IsDisposed)return;
        for(int k=0;k<4;k++){
            var tile=edges[k];
            if(tile==null || tile.IsDisposed)continue;
            if(!Visible || WindowState!=FormWindowState.Normal || edgeRadius==0){tile.Hide();continue;}
            tile.Location=EdgeLocation(k,edgeRadius);
            if(!tile.Visible)tile.Show(this);
        }
    }
    void ApplyRoundedShape(){
        if(applyingCornerShape || IsDisposed || !IsHandleCreated || useSystemShape ||
           WindowState==FormWindowState.Minimized || Width<1 || Height<1)return;
        int r=WindowState==FormWindowState.Maximized?0:Math.Min(Math.Min(Width,Height)/2,
            (int)Math.Round(24.0*Math.Max(96u,GetDpiForWindow(Handle))/96));
        if(shapedSize==Size && edgeRadius==r && edgeColor==BackColor){AlignEdges();return;}
        applyingCornerShape=true;
        try{
            int square=1;
            DwmSetWindowAttribute(Handle,33,ref square,4);
            if(r==0)Region=null;
            else{
                using(var shape=new Region(new Rectangle(0,0,Width,Height)))
                using(var tile=new Bitmap(r,r,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
                    bool repaint=edgeRadius!=r || edgeColor!=BackColor;
                    for(int y=0;y<r;y++){
                        int cut=0;
                        for(int x=0;x<r;x++){
                            int alpha=CornerCoverage(r,x,y);
                            if(alpha==255)break;
                            cut++;
                            if(repaint && alpha>0)tile.SetPixel(x,y,Color.FromArgb((int)Math.Round(alpha*Opacity),BackColor));
                        }
                        if(cut==0)continue;
                        foreach(int row in new[]{y,Height-1-y}){
                            shape.Exclude(new Rectangle(0,row,cut,1));
                            shape.Exclude(new Rectangle(Width-cut,row,cut,1));
                        }
                    }
                    if(repaint)for(int k=0;k<4;k++){
                        if(edges[k]==null)edges[k]=new CornerEdge();
                        if(k==1 || k==3)tile.RotateFlip(RotateFlipType.RotateNoneFlipX);
                        if(k==2)tile.RotateFlip(RotateFlipType.RotateNoneFlipXY);
                        edges[k].PaintEdge(tile,EdgeLocation(k,r));
                    }
                    Region=shape.Clone();
                }
            }
            edgeRadius=r;edgeColor=BackColor;shapedSize=Size;
        }catch(Exception){
            useSystemShape=true;
            foreach(var tile in edges)if(tile!=null)tile.Dispose();
            Region=null;
            int round=2;DwmSetWindowAttribute(Handle,33,ref round,4);
        }finally{applyingCornerShape=false;}
        AlignEdges();
    }

    void ApplyFrameColor(Color color)
    {
        BackColor = color;
        view.DefaultBackgroundColor = color;
        Invalidate();
        ApplyRoundedShape();
        int caption = ColorTranslator.ToWin32(color);
        DwmSetWindowAttribute(Handle, 35, ref caption, 4);
    }

    void Fail(string message)
    {
        if (failed || IsDisposed) return;
        failed = true;
        if(run!=null) run.Stop("interface failure");
        try { File.WriteAllText(Path.GetFullPath(Path.Combine(assets, "..", "..", "..", "Trident-CSharp-Diagnostic.txt")), message); } catch {}
        MessageBox.Show(this, message, "Trident C# startup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Close();
    }

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    readonly FishingOverlay overlay=new FishingOverlay();
    readonly SummaryHook hook=new SummaryHook();
    async void ConfigureHook(Dictionary<string,object> options){
        try{
            hook.Configure(options);
            bool test=Convert.ToBoolean(options["test"]);
            if(test) await hook.SendTest();
            HookNotice(test?"Test delivered":"Webhook settings applied for this session.");
        }catch(Exception e){HookNotice(e.Message);}
    }
    void HookNotice(string text){
        if(ready && !IsDisposed) view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="hook_notice",text}));
    }
    FishingRun run;
    Task worker;
    async void StartFishing(Dictionary<string,double> options,Dictionary<string,object> message){

        if(!Licensed || !ready)return;
        rodDisplayTimer.Stop();rodGeneration++;
        hook.Begin();
        FishingSnapshot lastDashboard=null;
        var output=new Progress<object>(data=>{
            if(ready && !failed && !IsDisposed){
                var snapshot=(FishingSnapshot)data;
                if(!snapshot.running && snapshot.phase=="Stopped" && !snapshot.appraisal)rodDisplayTimer.Start();
                PanelReport(snapshot);
                overlay.Display((FishingSnapshot)data);
                if(options["passive"]==0) hook.Update((FishingSnapshot)data,HookNotice);
                if(!snapshot.running || !snapshot.SameDashboard(lastDashboard)){
                    view.CoreWebView2.PostWebMessageAsJson(json.Serialize(snapshot));
                    lastDashboard=snapshot;
                }
            }
        });
        var current=new FishingRun(options,((IProgress<object>)output).Report);
        current.SessionActions=SessionActions;
        if(message.ContainsKey("mutation"))current.Mutation=Convert.ToString(message["mutation"]).Trim();
        if(message.ContainsKey("profile"))current.Profile=Convert.ToString(message["profile"]);
        if(current.Appraisal && message.ContainsKey("appraisalLimit"))current.AppraisalLimit=Convert.ToInt64(message["appraisalLimit"]);
        if(message.ContainsKey("altarRelic")){
            current.AltarRelic=Convert.ToString(message["altarRelic"]);
            current.AltarTarget=Convert.ToString(message["altarTarget"]);
        }
        current.Stats=sessionStats;
        run=current;
        string folder=offsets.Folder;
        worker=Task.Run(()=>current.Run(folder));
        try{await worker;}
        finally{run=null; current.Dispose();if(reloadPending)ReloadFrontend();else if(ready && !IsDisposed)rodDisplayTimer.Start();}
    }

    internal static Dictionary<string,object> ImportTide(string input){
        var data=new Dictionary<string,object>();
        string section="";
        foreach(string raw in input.Split('\n')){
            string line=raw.Trim();
            if(line.StartsWith("[") && line.EndsWith("]")){section=line.ToLowerInvariant();continue;}
            int sep=line.IndexOf('=');
            if(sep<1)continue;
            string key=section+line.Substring(0,sep).Trim().ToLowerInvariant();
            string value=line.Substring(sep+1).Trim();
            if(key=="[totems]time" && (value=="Night" || value=="Day"))data["totem-time"]=value;
            if(key=="[totems]selected"){
                string[] selected=value.Split('|');

                for(int i=0;i<FishingRun.Items.Length;i++){
                    bool use=Array.IndexOf(selected,FishingRun.Items[i])>=0;
                    // Preserve legacy import data. The picker resolves conflicting weather choices before use.
                    data["totem-"+FishingRun.TotemIds[i]]=use;
                }

            }
            if(key=="[totems]sundial_wait_sec" || key=="[aquarium]minutes"){
                bool aq=key=="[aquarium]minutes";
                int n;
                if(!Int32.TryParse(value,out n)||n<1||n>(aq?1440:120))throw new InvalidDataException("Invalid interval in Tide.ini.");
                data[aq?"aquarium-minutes":"totem-timeout"]=n;
            }
        }
        if(data.Count==0)throw new InvalidDataException("No compatible Tide.ini settings found.");
        data["tidePartial"]=true;
        return data;
    }
    void Profiles(string action,Dictionary<string,object> message){
        try {
            string settings=Directory.GetParent(offsets.Folder).FullName;
            string folder=Path.Combine(settings,"csharp-profiles");
            Directory.CreateDirectory(folder);
            if(action=="configs_folder" || action=="settings_folder"){
                Process.Start(new ProcessStartInfo(action=="settings_folder"?settings:folder){UseShellExecute=true});
                return;
            }
            string name=message.ContainsKey("name")?Convert.ToString(message["name"]):"";
            if(action!="config_list" && action!="config_import" && action!="config_export" &&
               (!Regex.IsMatch(name,@"^[\w -]{1,64}$") || name=="No configs" || name.Trim()!=name))
                throw new InvalidDataException("Choose a profile name using letters, digits, spaces or dashes.");
            string file=Path.Combine(folder,name+".json");
            object data=null;
            if(action=="config_import"){
                using(var picker=new OpenFileDialog{Filter="Trident profiles or Tide.ini|*.json;*.ini"}){
                    if(picker.ShowDialog(this)!=DialogResult.OK) return;
                    file=picker.FileName;
                }
            }
            if(action=="config_export"){
                using(var picker=new SaveFileDialog{Filter="Trident profiles or Tide.ini|*.json;*.ini",FileName="Fishing.json"}){
                    if(picker.ShowDialog(this)!=DialogResult.OK) return;
                    file=picker.FileName;
                    if(Path.GetFullPath(file).StartsWith(Path.GetFullPath(offsets.Folder)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Choose a location outside the offsets folder.");
                }
            }
            if(action=="config_import" || action=="config_load"){
                if(new FileInfo(file).Length>65536) throw new InvalidDataException("Profile too large.");
                string content=File.ReadAllText(file);
                if(Path.GetExtension(file).Equals(".ini",StringComparison.OrdinalIgnoreCase))data=ImportTide(content);
                else{
                    var profile=json.Deserialize<Dictionary<string,object>>(content);
                    object main,user,mode;
                    if(profile!=null && profile.TryGetValue("main",out main)){
                        var nested=main as Dictionary<string,object>;
                        if(nested!=null && profile.TryGetValue("user",out user) && user is Dictionary<string,object>
                            && ((Dictionary<string,object>)user).TryGetValue("lullaby_mode",out mode))nested["lullaby_mode"]=mode;
                        profile=nested;
                    }
                    if(profile==null || !profile.ContainsKey("update_rate")) throw new InvalidDataException("Invalid fishing profile.");
                    profile.Remove("webhook_url");
                    profile.Remove("webhook");
                    profile.Remove("tidePartial");
                    data=profile;
                }
            }else if(action=="config_delete"){
                if(File.Exists(file)) File.Move(file,file+"."+DateTime.UtcNow.Ticks+".bak");
            }else if(action=="config_save" || action=="config_new" || action=="config_export"){
                if(action=="config_new" && File.Exists(file)) throw new IOException("Profile already exists.");
                if(action=="config_save" && !File.Exists(file)) throw new IOException("Create a profile first.");
                string content=json.Serialize(message["values"]);
                if(File.Exists(file)) File.Copy(file,file+"."+DateTime.UtcNow.Ticks+".bak");
                File.WriteAllText(file,content);
            }
            string[] names=Array.ConvertAll(Directory.GetFiles(folder,"*.json"),p=>Path.GetFileNameWithoutExtension(p));
            view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="profiles",name,names,data,saved=action=="config_save"||action=="config_new",imported=action=="config_import"}));
        }catch(Exception ex){
            view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="profiles",error=ex.Message}));
        }
    }

    void OnClosing(object sender, FormClosingEventArgs e)
    {
        ready=false;
        foreach(var tile in edges)if(tile!=null)tile.Dispose();
        currentGrant=null;activeKey=null;
        expiryTimer.Dispose();
        rodDisplayTimer.Dispose();
        UnregisterHotKey(Handle,78);
        for(int i=0;i<Shortcuts.Length;i++)UnregisterHotKey(Handle,71+i);
        if(panel!=null)panel.Close();
        if(run!=null){run.Stop("application closing"); worker.Wait();}
        hook.Dispose();
        overlay.Dispose();
        view.Dispose();
    }
}









internal static class TridentOnline
{
    internal const string Version="1.0.4";
    internal class Release{
        public string product {get;set;}
        public string version {get;set;}
        public string file {get;set;}
        public string sha256 {get;set;}
        public string signature {get;set;}
    }
    internal static Uri Address(string address){
        Uri u;
        if(!Uri.TryCreate(address,UriKind.Absolute,out u)||u.Scheme!="https"||u.IsLoopback||
           u.HostNameType!=UriHostNameType.Dns||!u.IsDefaultPort||u.UserInfo!=""||u.Fragment!=""||u.Query!="")
            throw new InvalidDataException("Enter a public HTTPS manifest URL without credentials or query parameters.");
        return u;
    }
    internal static Release Parse(string input){
        var r=new JavaScriptSerializer{MaxJsonLength=16384,RecursionLimit=6}.Deserialize<Release>(input);
        System.Version v;
        if(r==null || r.product!="Trident-CSharp" || !System.Version.TryParse(r.version,out v) ||
           v.Build<0 || v.Revision>=0 || v.ToString()!=r.version ||
           r.file!="Trident-CSharp-"+r.version+".zip" ||
           !Regex.IsMatch(r.sha256??"",@"\A[0-9A-Fa-f]{64}\z"))
            throw new InvalidDataException("Expected a C# release manifest. Other editions cannot be installed.");
        ReleaseTrust.Verify(String.Join("\n","Trident-update-v1",r.product,r.version,r.file,r.sha256),r.signature);
        return r;
    }
    internal static byte[] Fetch(Uri uri,int max){
        using(var handler=new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
        using(var client=new System.Net.Http.HttpClient(handler){MaxResponseContentBufferSize=max,Timeout=TimeSpan.FromSeconds(max>2097152?45:8)}){
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Trident-CSharp/"+Version);
            using(var response=client.GetAsync(uri).GetAwaiter().GetResult()){
                if(response.StatusCode!=System.Net.HttpStatusCode.OK)
                    throw new IOException("Server returned HTTP "+(int)response.StatusCode+".");
                byte[] bytes=response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                if(bytes.Length==0 || bytes.Length>max)throw new InvalidDataException("Unexpected download size.");
                return bytes;
            }
        }
    }
    internal static string ReadText(Uri uri,int size){
        return new UTF8Encoding(false,true).GetString(Fetch(uri,size)).TrimStart((char)0xfeff);
    }
    internal static void Verify(Release r,byte[] bytes){
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            string sum=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            if(bytes.Length<4 || bytes[0]!=80 || bytes[1]!=75 || bytes[2]!=3 || bytes[3]!=4 ||
               !String.Equals(sum,r.sha256,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Package format or SHA-256 mismatch. Discarded download.");
        }
    }
    internal static ProbeResult MissingBuild(string folder,ProbeResult local,bool slots){
        if(local.status!="No matching offsets" || !Regex.IsMatch(local.build??"",@"\Aversion-[0-9a-f]{8,64}\z"))return local;
        string error="";
        foreach(string server in new[]{"openmacro.net","swift-proxy.openmacro.workers.dev"}){
            try{
                var uri=Address("https://"+server+"/api/v2/offsets/"+local.build);
                var item=new OffsetCatalog(folder).Parse(ReadText(uri,2097152));
                if(item.Version!=local.build)throw new InvalidDataException("The feed returned a different build.");
                return ConnectionProbe.Run(folder,null,false,slots,item);
            }catch(Exception ex){error=ex.Message;}
        }
        local.detail+=" Online check failed. "+error;
        return local;
    }
}

public sealed partial class TridentWebHost
{
    bool releaseBusy;
    void ReleaseStatus(string status,bool available){
        if(!ready || IsDisposed)return;
        view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {type="release_status",status,available,busy=releaseBusy}));
    }
    async void QueryRelease(string url,bool download){
        if(releaseBusy || run!=null)return;
        releaseBusy=true;
        ReleaseStatus(download?"Verifying release.":"Checking for C# updates.",false);
        string status="";bool available=false;
        try{
            Uri address=TridentOnline.Address(url);
            var release=await Task.Run(()=>TridentOnline.Parse(TridentOnline.ReadText(address,16384)));
            if(!ready || IsDisposed)return;
            available=new Version(release.version)>new Version(TridentOnline.Version);
            status=available?"C# "+release.version+" available.":"Up to date · C# "+TridentOnline.Version;
            if(available && download && run==null){
                var uri=new Uri(address,release.file);
                using(var dialog=new SaveFileDialog{Filter="C# release ZIP|*.zip",FileName=release.file,Title="Save C# release from "+uri.Host}){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    string dest=dialog.FileName;
                    if(File.Exists(dest) || !String.Equals(Path.GetExtension(dest),".zip",StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Choose a new ZIP filename.");
                    byte[] data=await Task.Run(()=>TridentOnline.Fetch(uri,33554432));
                    TridentOnline.Verify(release,data);
                    if(!ready || IsDisposed)return;
                    using(var file=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))file.Write(data,0,data.Length);
                    status="Signature and checksum verified. Extract the ZIP and use Install this version in the new copy.";
                    available=false;
                }
            }
        }catch(Exception ex){status="Update check failed. "+ex.Message;}
        finally{releaseBusy=false;ReleaseStatus(status,available);}
    }
}

