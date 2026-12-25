/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// Trident Macro C# development entry point. SPDX-License-Identifier: AGPL-3.0-only.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class StandaloneEntry
{
    static readonly string Root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    static readonly string Resources = Path.Combine(Root, "Resources");
    static readonly string Runtime = Path.Combine(Resources, "runtime");
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SetDllDirectory(string path);

    static Assembly ResolveSdk(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        if (name != "BouncyCastle.Cryptography" && name != "Microsoft.Web.WebView2.Core" && name != "Microsoft.Web.WebView2.WinForms") return null;
        string path = Path.Combine(Runtime, name + ".dll");
        return File.Exists(path) ? Assembly.LoadFrom(path) : null;
    }

    [STAThread]
    public static int Main()
    {
        try {
            using (var mutex = new Mutex(false, "Local\\Trident.CSharp.Development")) {
                bool acquired;
                try { acquired = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) { MessageBox.Show("The C# development edition is already open."); return 0; }
                try {
                    try { ReleaseTrust.Check(Root); }
                    catch (InvalidDataException) {
                        MessageBox.Show(ReleaseTrust.ModifiedWarning, "Trident Macro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return 1;
                    }
                    AppDomain.CurrentDomain.AssemblyResolve += ResolveSdk;
                    if (!SetDllDirectory(Runtime)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    return Run();
                } finally { mutex.ReleaseMutex(); }
            }
        } catch (Exception ex) {
            try { File.WriteAllText(Path.Combine(Resources, "Trident-CSharp-Diagnostic.txt"), ex.ToString()); } catch {}
            MessageBox.Show(ex.Message, "Trident C# development startup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string assets = Path.Combine(Resources, "ui", "Web", "public");
        if (!File.Exists(Path.Combine(assets, "index.html"))) throw new FileNotFoundException("Missing frontend files.");
        string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TridentMacroCSharp", "WebView2Data");
        TridentWebHost.Run(assets, data, Path.Combine(Resources, "settings", "offsets"));
        return 0;
    }
}

// Trident Macro release verification. AGPL-3.0-only. Preserve upstream attribution.
internal static class ReleaseTrust {
    const string PublicKey="RUNTMSAAAAAwhMCUhL34esU+bblEzgA6QpPnocW45a5uWmePGB65uDtShKiR7pr/G6feM82lt3VhFsnnD7h6t/puMB6jkLlD";
    internal static void Verify(string message,string signature){
        byte[] sig=Convert.FromBase64String(signature??"");
        using(var key=System.Security.Cryptography.CngKey.Import(Convert.FromBase64String(PublicKey),System.Security.Cryptography.CngKeyBlobFormat.EccPublicBlob))
        using(var verifier=new System.Security.Cryptography.ECDsaCng(key)){
            verifier.HashAlgorithm=System.Security.Cryptography.CngAlgorithm.Sha256;
            if(sig.Length!=64 || !verifier.VerifyData(System.Text.Encoding.UTF8.GetBytes(message),sig))
                throw new InvalidDataException("Trident signature check failed. Restore a trusted copy.");
        }
    }
    internal static readonly string[] Payload={
        "trident-csharp.exe","Resources/runtime/Microsoft.Web.WebView2.Core.dll",
        "Resources/runtime/Microsoft.Web.WebView2.WinForms.dll","Resources/runtime/WebView2Loader.dll",
        "Resources/runtime/BouncyCastle.Cryptography.dll","Resources/ui/Web/public/index.html",
        "Resources/ui/Web/public/app.js","Resources/ui/Web/public/styles.css","Resources/ui/Web/public/trident.png"
    };
    internal const string ModifiedWarning="Modified client detected. Please redownload Trident Macro to use it.";
    internal static void Check(string root){
        try { CheckPayload(root); }
        catch(InvalidDataException){ throw new InvalidDataException(ModifiedWarning); }
        catch(FormatException){ throw new InvalidDataException(ModifiedWarning); }
        catch(FileNotFoundException){ throw new InvalidDataException(ModifiedWarning); }
        catch(DirectoryNotFoundException){ throw new InvalidDataException(ModifiedWarning); }
    }
    static void CheckPayload(string root){
        var message=new System.Text.StringBuilder("Trident-files-v1");
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            foreach(string file in Payload)using(var stream=File.OpenRead(Path.Combine(root,file)))
                message.Append("\n").Append(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""));
        }
        Verify(message.ToString(),File.ReadAllText(Path.Combine(root,"Resources/release.sig")));
    }
}

// Local release transfer. Only files shipped with Trident are eligible.
internal static class TridentRelease
{
    static readonly string[] files={
        "trident-csharp.exe","Resources/Build-CSharp.cmd","Resources/NOTICE","Resources/LICENSE","Resources/Sign-Release.ps1","Resources/Prepare-Host.ps1","Resources/release.sig","README.md","Resources/images/Trident.ico",
        "Resources/runtime/Microsoft.Web.WebView2.Core.dll","Resources/runtime/Microsoft.Web.WebView2.WinForms.dll","Resources/runtime/WebView2Loader.dll","Resources/runtime/BouncyCastle.Cryptography.dll","Resources/runtime/BouncyCastle-LICENSE.md",
        "Resources/ui/Web/StandaloneEntry.cs","Resources/ui/Web/Host.cs","Resources/ui/Web/OffsetCatalog.cs","Resources/ui/Web/ConnectionProbe.cs",
        "Resources/ui/Web/Fishing.cs","Resources/ui/Web/FishingSupport.cs","Resources/ui/Web/FishingAddons.cs","Resources/ui/Web/DesktopFeatures.cs",
        "Resources/ui/Web/public/app.js","Resources/ui/Web/public/index.html","Resources/ui/Web/public/styles.css","Resources/ui/Web/public/trident.png"
    };
    static string Local(string root,string name){
        // Older releases and rollback snapshots stored the guide under Resources.
        if(name=="README.md" && !File.Exists(Path.Combine(root,name)))
            name="Resources/README.md";
        string path=Path.GetFullPath(root);
        if(path.StartsWith(@"\\"))throw new IOException("Select a local installation.");
        foreach(string part in name.Split('/')){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked folder refused.");
            path=Path.Combine(path,part);
        }
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked file refused.");
        return path;
    }
    static void Transfer(string from,string to,bool replace){
        File.Copy(from,to,replace);
        using(var sha=System.Security.Cryptography.SHA256.Create())
        using(var a=File.OpenRead(from))
        using(var b=File.OpenRead(to)){
            if(Convert.ToBase64String(sha.ComputeHash(a))!=Convert.ToBase64String(sha.ComputeHash(b)))
                throw new IOException("Copy verification failed.");
        }
    }
    internal static string Apply(string source,string target,bool rollback){
        source=Path.GetFullPath(source).TrimEnd('\\');
        target=Path.GetFullPath(target).TrimEnd('\\');
        if(String.Equals(source,target,StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a separate installation.");
        Local(target,files[0]);
        string history=Path.Combine(target,"Resources","release-backups");
        Local(target,files[1]);
        if(Directory.Exists(history) && (File.GetAttributes(history)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked backups refused.");
        if(rollback){
            string latest="";
            if(Directory.Exists(history))foreach(string dir in Directory.GetDirectories(history)){
                long stamp;
                if(Int64.TryParse(Path.GetFileName(dir),out stamp) && File.Exists(Path.Combine(dir,"complete")) && String.CompareOrdinal(dir,latest)>0)latest=dir;
            }
            if(latest=="")throw new IOException("No complete backup found.");
            source=latest;
        }
        foreach(string file in files){Local(source,file);Local(target,file);}
        ReleaseTrust.Check(source);
        ReleaseTrust.Check(target);
        string guide=Path.Combine(target,"README.md");
        if(!File.Exists(guide)) File.Move(Local(target,"Resources/README.md"),guide);
        string backup=Path.Combine(history,DateTime.UtcNow.Ticks.ToString());
        foreach(string file in files){
            string dest=Path.Combine(backup,file);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            Transfer(Local(target,file),dest,false);
        }
        File.WriteAllText(Path.Combine(backup,"complete"),"ok");
        int changed=0;
        try{
            foreach(string file in files){
                changed++;
                Transfer(Local(source,file),Local(target,file),true);
            }
        }catch{
            bool failed=false;
            for(int i=0;i<changed;i++){
                try{Transfer(Local(backup,files[i]),Local(target,files[i]),true);}
                catch{failed=true;}
            }
            if(failed)throw new IOException("Some files could not be restored. Backup at "+backup);
            throw;
        }
        return backup;
    }
    internal static void Choose(Form owner,bool rollback){
        using(var picker=new FolderBrowserDialog{Description="Select the other Trident C# folder containing trident-csharp.exe."}){
            if(picker.ShowDialog(owner)!=DialogResult.OK)return;
            string target=picker.SelectedPath;
            string action=rollback?"Restore the latest backup in ":"Install this copy of Trident C# into ";
            if(MessageBox.Show(owner,action+target+"? Settings will be preserved.","Trident",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            try{
                string backup=Apply(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),target,rollback);
                MessageBox.Show(owner,"Verified. Close this copy before launching the other installation. Backup at "+backup,"Trident");
            }catch(Exception ex){MessageBox.Show(owner,ex.Message,"Trident update failed");}
        }
    }
}
