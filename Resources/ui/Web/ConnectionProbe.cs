/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// SPDX-License-Identifier: AGPL-3.0-only
// C# connection diagnostics adapted from OpenMacro XTernal, Copyright (c) 2026 (@anorexc).
// Corresponding source and attribution: Resources/NOTICE.
// Read-only session shared by explicit diagnostics and the fishing worker.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

internal sealed class ProbeResult
{
    public string rodSlot {get;set;}
    public string[] slots {get;set;}
    public string type { get { return "connection_probe"; } }
    public string build { get; set; }
    public string status { get; set; }
    public string detail { get; set; }
    public string rod { get; set; }
    public bool matched { get; set; }
    public bool verified { get; set; }
    public string[] missing { get; set; }
    public string checkedAt { get; set; }
    public ProbeResult()
    {
        build = ""; status = "Not checked"; detail = ""; rod = "";
        missing = new string[0]; checkedAt = DateTime.Now.ToString("HH:mm:ss");
    }
}

internal static class ConnectionProbe
{
    static readonly string[] Required = {
        "FakeDataModel.RealDataModel", "Instance.Name", "Instance.ClassDescriptor",
        "Instance.ClassName", "Instance.ChildrenStart", "DataModel.GameId"
    };

    static bool Has(OffsetFile file, string key)
    {
        long n;
        return file.Fields.TryGetValue(key, out n) && n > 0;
    }

    static ProbeResult Fail(ProbeResult r, string status, string detail)
    {
        r.verified = false; r.status = status; r.detail = detail; return r;
    }

    public static ProbeResult Run(string catalogFolder, Action<Process,ReadonlySession> fish = null,bool appraisal=false,bool slots=false,OffsetFile downloaded=null)
    {
        var result = new ProbeResult();
        Process[] processes = new Process[0];
        try {
            processes = Process.GetProcessesByName("RobloxPlayerBeta");
            if (processes.Length == 0) return Fail(result, "Roblox not running", "Open Fisch, then check again.");
            if (processes.Length != 1) return Fail(result, "Multiple clients", "The probe requires exactly one running Roblox client.");
            Process process = processes[0];
            string image = ReadonlySession.ExecutablePath(process.Id);
            string folder = Path.GetFileName(Path.GetDirectoryName(image));
            if (!Regex.IsMatch(folder ?? "", @"^version-[0-9a-fA-F]{8,64}$"))
                return Fail(result, "Build not identified", "The running executable does not have a recognised version folder.");
            result.build = folder.ToLowerInvariant();
            var catalog = new OffsetCatalog(catalogFolder);
            bool pending=!catalog.Contains(result.build);
            if(downloaded!=null && (downloaded.Version!=result.build || fish!=null))
                return Fail(result,"Build changed","Discarded the download. Check the client again.");
            var offsets=pending?(downloaded??catalog.Candidate(result.build)):catalog.LoadVersion(result.build);
            if(offsets==null)
                return Fail(result, "No matching offsets", "Missing "+result.build+".json. Import matching JSON in Settings > Advanced.");
            result.matched = true;
            var missing = new List<string>();
            foreach (string key in Required)
                if (!Has(offsets, key)) missing.Add(key);
            if (!Has(offsets, "FakeDataModel.Pointer") &&
                !(Has(offsets, "VisualEngine.Pointer") && Has(offsets, "VisualEngine.FakeDataModel")))
                missing.Add("FakeDataModel.Pointer or VisualEngine pointer path");
            result.missing = missing.ToArray();
            if (missing.Count > 0)
                return Fail(result, "Incomplete offsets", "Required non-zero connection fields are missing. No live reads attempted.");
            if (IntPtr.Size != 8)
                return Fail(result, "64-bit build required", "Live validation supports the 64-bit application only.");
            using (var session = new ReadonlySession(process, offsets)) {
                session.Check(result,fish!=null,appraisal,slots);
                if(result.verified && pending && !catalog.Contains(result.build)){
                    catalog.Save(offsets,false);
                    result.detail+=downloaded==null?" Imported the matching local build.":" Saved the matching online file after verification.";
                }
                if(result.verified && fish!=null) fish(process,session);
                return result;
            }
        } catch (OperationCanceledException) { throw; } catch (System.ComponentModel.Win32Exception ex) {
            return Fail(result, "Connection unavailable", "Windows denied or could not complete the read-only query (error " + ex.NativeErrorCode + "). No further access attempted.");
        } catch (Exception ex) {
            return Fail(result, "Check failed", ex.Message);
        } finally {
            foreach (var process in processes) process.Dispose();
            result.checkedAt = DateTime.Now.ToString("HH:mm:ss");
        }
    }
}

internal sealed partial class ReadonlySession : IDisposable
{
    const uint QueryLimited = 0x1000, VmRead = 0x0010;
    const long MaxUser = 0x00007FFFFFFFFFFF;
    const long FischUniverse = 5750914919L;
    readonly SafeProcessHandle handle;
    readonly long moduleBase;
    readonly int moduleSize;
    readonly OffsetFile file;
    readonly Stopwatch timer = Stopwatch.StartNew();
    int readsLeft = 18000;

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool QueryFullProcessImageName(SafeProcessHandle process, int flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr address, [Out] byte[] buffer, UIntPtr size, out UIntPtr read);

    public static string ExecutablePath(int pid)
    {
        using (var h = OpenProcess(QueryLimited, false, pid)) {
            if (h.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            var name = new StringBuilder(32768);
            int length = name.Capacity;
            if (!QueryFullProcessImageName(h, 0, name, ref length))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return name.ToString();
        }
    }

    public ReadonlySession(Process process, OffsetFile offsets)
    {
        file = offsets;
        handle = OpenProcess(QueryLimited | VmRead, false, process.Id);
        try {
            if (handle.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            using (ProcessModule module = process.MainModule) {
                if (module == null) throw new InvalidOperationException("Cannot identify the executable module.");
                moduleBase = module.BaseAddress.ToInt64();
                moduleSize = module.ModuleMemorySize;
            }
            if (!Valid(moduleBase) || moduleSize <= 0) throw new InvalidOperationException("Executable module was not available.");
        } catch {
            handle.Dispose();
            throw;
        }
    }
    public void Dispose() { handle.Dispose(); }

    static bool Valid(long address) { return address >= 0x10000 && address <= MaxUser; }
    long Field(string key)
    {
        long n;
        return file.Fields.TryGetValue(key, out n) && n > 0 ? n : 0;
    }

    byte[] Read(long address, int count)
    {
        if (!Valid(address) || count <= 0 || count > 16000 || address > MaxUser - count) return null;
        if (--readsLeft < 0 || timer.ElapsedMilliseconds > 3500)
            throw new TimeoutException("The limited read-only probe timed out.");
        var data = new byte[count];
        UIntPtr actual;
        if (!ReadProcessMemory(handle, new IntPtr(address), data, new UIntPtr((uint)count), out actual) || actual.ToUInt64() != (ulong)count)
        {
            int error=Marshal.GetLastWin32Error();
            if(fishing && error==299) throw new PartialReadException();
            if(fishing && error!=5) throw new InvalidOperationException("Fishing read failed (Windows error "+error+").");
            if(error==5) throw new System.ComponentModel.Win32Exception(error);
            return null;
        }
        return data;
    }

    long Pointer(long address)
    {
        byte[] data = Read(address, 8);
        long n = data == null ? 0 : BitConverter.ToInt64(data, 0);
        return Valid(n) ? n : 0;
    }
    long MemberAddress(long instance, string key)
    {
        long offset = Field(key);
        return Valid(instance) && offset > 0 && offset <= 0x1000000 && instance <= MaxUser - offset ? instance + offset : 0;
    }
    long MemberPointer(long instance, string key) { return Pointer(MemberAddress(instance, key)); }
    long ModulePointer(string key)
    {
        long offset = Field(key);
        if (offset <= 0 || offset > moduleSize - 8) return 0;
        return Pointer(moduleBase + offset);
    }
    string ReadString(long address)
    {
        if (!Valid(address)) return "";
        long lengthOffset = Field("Misc.StringLength");
        if (lengthOffset == 0) lengthOffset = 16; // existing MSVC string-layout fallback
        if (lengthOffset > 256) return "";
        byte[] size = Read(address + lengthOffset, 4);
        int length = size == null ? 0 : BitConverter.ToInt32(size, 0);
        if (length <= 0 || length > 1000) return "";
        long dataAddress = length > 15 ? Pointer(address) : address;
        byte[] bytes = Read(dataAddress, length);
        if (bytes == null) return "";
        try { return new UTF8Encoding(false, true).GetString(bytes).TrimEnd('\0'); }
        catch (DecoderFallbackException) { return ""; }
    }
    string Name(long instance)
    {
        long container = MemberPointer(instance, "Instance.NameContainer");
        if (container != 0) {
            string name = ReadString(MemberAddress(container, "Instance.Name"));
            if (name.Length > 0) return name;
        }
        return ReadString(MemberPointer(instance, "Instance.Name"));
    }
    string Class(long instance)
    {
        long desc = MemberPointer(instance, "Instance.ClassDescriptor");
        return ReadString(MemberPointer(desc, "Instance.ClassName"));
    }
    List<long> Children(long instance)
    {
        // A UI transition can invalidate entries between the range and data reads.
        // Discard the whole snapshot and retry from the parent.
        for(int attempt=0;attempt<3;attempt++){
            if(attempt>0) System.Threading.Thread.Sleep(8);
            var snapshot=ReadChildrenSnapshot(instance);
            if(snapshot!=null) return snapshot;
        }
        throw new UnstableChildrenException();
    }
    List<long> ReadChildrenSnapshot(long instance)
    {
        var children = new List<long>();
        if(instance==0) return children;
        long field=MemberAddress(instance,"Instance.ChildrenStart");
        byte[] raw=Read(field,8);
        if(raw==null){
            if(fishing) throw new InvalidOperationException("Unreadable child list field.");
            return children;
        }
        // A null child vector is normal on leaves of the cast-power GUI.
        long list=BitConverter.ToInt64(raw,0);
        if(list==0) return children;
        if(fishing) Require(Valid(list),"Invalid non-null child list.");
        if(!Valid(list)) return children;
        byte[] range=Read(list,16);
        if(range==null) return children;
        long start=BitConverter.ToInt64(range,0), end=BitConverter.ToInt64(range,8);
        if(start==0 && end==0) return children;
        bool valid=Valid(start) && Valid(end) && end>=start && (end-start)%16==0 && end-start<=16000;
        if(fishing) Require(valid,"Invalid child range.");
        if(!valid || start==end) return children;
        byte[] values = Read(start, (int)(end - start));
        if (values == null) return children;
        for (int i = 0; i < values.Length; i += 16) {
            long child = BitConverter.ToInt64(values, i);
            if (Valid(child)) children.Add(child);
            else if(fishing) return null;
        }
        return children;
    }
    long Child(long instance, string name)
    {
        foreach (long child in Children(instance))
            if (Name(child) == name) return child;
        return 0;
    }
    long ChildClass(long instance, string name)
    {
        foreach (long child in Children(instance))
            if (Class(child) == name) return child;
        return 0;
    }
    long ResolveRoot()
    {
        long direct = MemberPointer(ModulePointer("FakeDataModel.Pointer"), "FakeDataModel.RealDataModel");
        if (direct != 0 && Class(direct) == "DataModel") return direct;
        long visual = ModulePointer("VisualEngine.Pointer");
        long other = MemberPointer(MemberPointer(visual, "VisualEngine.FakeDataModel"), "FakeDataModel.RealDataModel");
        return other != 0 && Class(other) == "DataModel" ? other : 0;
    }
    string GuiText(long instance)
    {
        if(fishing)return FoodLabel(instance);
        long field = MemberAddress(instance, "GuiObject.Text");
        if(field==0) return "";
        string text = ReadString(Pointer(field));
        if (text.Length == 0) text = ReadString(field);
        return text;
    }
    // From Trident shared/Memory.ahk. Keep this catalog independent of controller selection.
    internal static readonly string[] KnownRods = {
        "Chasm-Stalker", "Castbound", "Noiseform", "Onirifalx",
        "Black Fairy",
        "Halibut Harpoon",
        "Oppressor",
        "Bellona's Waraxe",
        "Pinion's Aria",
        "Tranquility Rod",
        "Rod Of The Eternal King",
        "Rod Of The Depths",
        "Rod Of Time",
        "Flimsy Rod",
        "Training Rod",
        "Plastic Rod",
        "Steady Rod",
        "Reinforced Rod",
        "Phoenix Rod",
        "Mythical Rod",
        "No-Life Rod",
        "Sunken Rod",
        "Trident Rod",
        "Kings Rod",
        "Wisdom Rod",
        "Toxinburst Rod",
        "The Lost Rod",
        "Riptide Rod",
        "Lucid Rod",
        "Celestial Rod",
        "Seasons Rod",
        "Krampus's Rod",
        "Precision Rod",
        "Resourceful Rod",
        "Toxic Spire Rod",
        "Gardenkeeper Rod",
        "Voyager Rod",
        "Vineweaver Rod",
        "Stellarwave Melody"
    };
    internal static string CleanItem(string text){
        string plain=Regex.Replace(text??"","<[^>]+>","").Replace('\u2019','\'').Replace('\u00a0',' ');
        return Regex.Replace(Regex.Replace(plain,@"[ \t]+"," "),@"[\r\n]+","\n").Trim();
    }
    internal static string RodName(string text){
        string item=CleanItem(text);
        foreach(string rod in KnownRods)
            if(item.IndexOf(rod,StringComparison.OrdinalIgnoreCase)>=0) return rod;
        foreach(string line in item.Split('\n'))
            if(Regex.IsMatch(line,@"\brod\b|dreambreaker|requiem|tranquility|lullaby|stellarwave|pinion|bellona|waraxe",RegexOptions.IgnoreCase))
                return line.Trim();
        return "";
    }
    internal static bool MatchesLabel(string label,string toolName){
        string name=CleanItem(toolName);
        if(name.Length==0) return false;
        foreach(string line in CleanItem(label).Split('\n')){
            string item=line.Trim();
            if(item.Equals(name,StringComparison.OrdinalIgnoreCase) ||
               item.EndsWith(" "+name,StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
    string FindRod(long players,long workspace)
    {
        long local = MemberPointer(players, "Player.LocalPlayer");
        long playerGui = ChildClass(local, "PlayerGui");
        long hotbar = Child(Child(playerGui, "backpack"), "hotbar");
        long equippedTool=ChildClass(Child(workspace,Name(local)),"Tool");
        string equipped=CleanItem(Name(equippedTool));
        string recognized=RodName(equipped);
        if(recognized.Length>0) return recognized;
        string fallback="",known="";
        foreach (long slot in Children(hotbar)) {
            if (Name(slot) != "ItemTemplate" || Class(slot) != "ImageButton") continue;
            string item=CleanItem(GuiText(Child(slot,"ItemName")));
            if(item.Length==0) continue;
            if(MatchesLabel(item,equipped))return equipped;
            string rod=RodName(item);
            if(rod.Length>0 && known=="") known=rod;
            if(fallback.Length==0) fallback=item;
        }
        return known.Length>0?known:fallback;
    }

    public ProbeResult Check(ProbeResult r,bool attach,bool appraisal,bool slots)
    {
        long root = ResolveRoot(), players = 0, workspace = 0;
        if (root != 0) {
            foreach (long child in Children(root)) {
                string name = Name(child);
                if (name == "Players" && Class(child) == name) players = child;
                if (name == "Workspace" && Class(child) == name) workspace = child;
                if (players != 0 && workspace != 0) break;
            }
        }
        if (root == 0 || players == 0 || workspace == 0) {
            r.status = "Offsets not verified";
            r.detail = "The expected object names and classes could not be verified. No gameplay commands are enabled.";
            return r;
        }
        byte[] data = Read(MemberAddress(root, "DataModel.GameId"), 8);
        if (data == null) {
            r.status = "Offsets not verified"; r.detail = "Game identification could not be read."; return r;
        }
        if (BitConverter.ToInt64(data, 0) != FischUniverse) {
            r.status = "Fisch not detected";
            r.detail = "The object tree matched, but Fisch was not confirmed. Open Fisch and check again.";
            return r;
        }
        r.verified = true; r.status = "Fisch detected";
        r.detail = "The core object tree and game ID were verified for the matched build. This does not validate every gameplay offset.";
        if(attach){AttachFishing(root,players,workspace,appraisal); return r;}
        try {
            long local=MemberPointer(players,"Player.LocalPlayer");
            string held=Name(ChildClass(Child(workspace,Name(local)),"Tool"));
            ScanHotbar(ChildClass(local,"PlayerGui"),held,r);
        }
        catch (TimeoutException) { r.rod = ""; }
        if (r.rod.Length == 0) r.detail += " Hotbar rod not identified.";
        return r;
    }
}





internal sealed class UnstableChildrenException : InvalidOperationException {
    internal UnstableChildrenException() : base("Invalid child pointer after 3 reads.") {}
}

internal sealed class PartialReadException : InvalidOperationException {
    internal PartialReadException() : base("Fishing read failed (Windows error 299).") {}
}
