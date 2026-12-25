/* Trident Macro | Preserve author credits and license notices. See Resources/NOTICE and AGENTS.md. */
// Trident Macro C# local offset library. SPDX-License-Identifier: AGPL-3.0-only.
// This component validates and archives user-supplied JSON. It does not read game memory.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal sealed class OffsetFile
{
    public string Version;
    public string Json;
    public int Categories, Entries, Zeroes;
    public Dictionary<string,long> Fields = new Dictionary<string,long>(StringComparer.Ordinal);
}

internal sealed class OffsetCatalog
{
    readonly string folder;
    readonly JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = 2097152, RecursionLimit = 32 };
    static readonly Regex Build = new Regex(@"^version-[0-9a-fA-F]{8,64}$");
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    public string Folder { get { return folder; } }

    public OffsetCatalog(string path)
    {
        folder = Path.GetFullPath(path);
        Directory.CreateDirectory(folder);
    }

    public OffsetFile Read(string path)
    {
        string input;
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            if (stream.Length == 0 || stream.Length > 2097152)
                throw new InvalidDataException("JSON must be between 1 byte and 2 MB.");
            using (var reader = new StreamReader(stream, Utf8, true)) input = reader.ReadToEnd();
        }
        return Parse(input);
    }

    internal OffsetFile Parse(string input){
        if(String.IsNullOrWhiteSpace(input)||Utf8.GetByteCount(input)>2097152)throw new InvalidDataException("Invalid JSON size.");
        var root = serializer.DeserializeObject(input) as Dictionary<string,object>;
        if (root == null) throw new InvalidDataException("Expected a JSON object.");
        object value;
        if (!root.TryGetValue("version", out value) && !root.TryGetValue("Roblox Version", out value))
            throw new InvalidDataException("The file does not declare a build version.");
        string version = value as string;
        if (version == null || !Build.IsMatch(version))
            throw new InvalidDataException("Invalid build version.");
        if (!root.TryGetValue("offsets", out value) && !root.TryGetValue("Offsets", out value))
            throw new InvalidDataException("Missing offsets object.");
        var categories = value as Dictionary<string,object>;
        if (categories == null || categories.Count == 0)
            throw new InvalidDataException("Offsets must contain at least one category.");
        var result = new OffsetFile { Version = version.ToLowerInvariant(), Json = input, Categories = categories.Count };
        foreach (var category in categories) {
            var fields = category.Value as Dictionary<string,object>;
            if (String.IsNullOrWhiteSpace(category.Key) || fields == null)
                throw new InvalidDataException("Invalid offset category.");
            foreach (var field in fields) {
                if (String.IsNullOrWhiteSpace(field.Key) || !(field.Value is int || field.Value is long))
                    throw new InvalidDataException("Offset values must be JSON integers.");
                long number = Convert.ToInt64(field.Value);
                if (number < 0) throw new InvalidDataException("Negative offset values are not accepted.");
                result.Fields.Add(category.Key + "." + field.Key, number);
                result.Entries++;
                if (number == 0) result.Zeroes++;
            }
        }
        if (result.Entries == 0 || result.Entries == result.Zeroes)
            throw new InvalidDataException("The file contains no non-zero values.");
        return result;
    }

    string Destination(string version)
    {
        if (version == null || !Build.IsMatch(version)) throw new ArgumentException("Invalid build version.");
        return Path.Combine(folder, version.ToLowerInvariant() + ".json");
    }

    public OffsetFile LoadVersion(string version)
    {
        var item = Read(Destination(version));
        if (!String.Equals(item.Version, version, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Filename and declared version do not match.");
        return item;
    }

    string SourceFile {get{return Path.Combine(Directory.GetParent(folder).FullName,"offset-source.txt");}}
    public string Source {get{return File.Exists(SourceFile)?File.ReadAllText(SourceFile).Trim():"";}}
    public void SetSource(string path){
        if(path!="" && (!Path.IsPathRooted(path) || path.StartsWith(@"\\") || !Directory.Exists(path)))
            throw new InvalidDataException("Select a local folder.");
        File.WriteAllText(SourceFile,path,Utf8);
    }
    public OffsetFile Candidate(string version){
        string source=Source;
        if(source.Length==0)return null;
        if(!Path.IsPathRooted(source)||source.StartsWith(@"\\"))throw new InvalidDataException("Invalid local library path.");
        string path=Path.Combine(source,Path.GetFileName(Destination(version)));
        if(!File.Exists(path))return null;
        var item=Read(path);
        if(!String.Equals(item.Version,version,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The local source declared a different build.");
        return item;
    }

    public bool Contains(string version) { return File.Exists(Destination(version)); }

    public void Save(OffsetFile item){Save(item,true);}
    public void Save(OffsetFile item,bool replace)
    {
        string dest = Destination(item.Version);
        string temp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(temp, item.Json, Utf8);
            if (replace && File.Exists(dest)) {
                string backup = dest + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "." + Guid.NewGuid().ToString("N") + ".bak";
                File.Replace(temp, dest, backup);
            } else File.Move(temp, dest);
        } finally {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public object[] List()
    {
        var items = new List<object>();
        var files = Directory.GetFiles(folder, "*.json");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string file in files) {
            string stem = Path.GetFileNameWithoutExtension(file);
            if (!Build.IsMatch(stem)) continue;
            try {
                OffsetFile item = Read(file);
                if (!String.Equals(item.Version, stem, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Filename and declared version do not match.");
                items.Add(new { version = item.Version, categories = item.Categories, entries = item.Entries, zeroes = item.Zeroes, valid = true });
            } catch (Exception ex) {
                items.Add(new { version = stem, valid = false, error = ex.Message });
            }
        }
        return items.ToArray();
    }
}
