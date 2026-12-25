using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Autodesk.Revit.DB;
using Newtonsoft.Json;

namespace BIMEra.MaskModel
{
    /// <summary>What the person ticked in the Mask Model window; remembered for the next time.</summary>
    internal sealed class MaskOptions
    {
        public bool ProjectInfo = true, People = true, Emails = true, Location = true;
        public bool Names = true, Text = true, Images = true, RemoveLinks = true;
        /// <summary>Off at first: the AI writes better scripts when it can read names like "Basic Wall".</summary>
        public bool Types = false;
        public List<string> Words = new List<string>();
        public List<string> Parameters = new List<string>();
        public string Folder;

        private static string FilePath => Path.Combine(MaskNames.Folder, "options.dat");
        public static MaskOptions Load()
        {
            try { return JsonConvert.DeserializeObject<MaskOptions>(MaskNames.Unprotect(FilePath)) ?? new MaskOptions(); } catch { return new MaskOptions(); }
        }
        public void Save() { try { MaskNames.Protect(FilePath, JsonConvert.SerializeObject(this)); } catch { } }
    }

    /// <summary>
    /// The private list of real names and their codes for one real model. It never shrinks: masking the model
    /// again gives every name the code it had, so older scripts keep working. Encrypted for this Windows user,
    /// so that a copied file is useless to anyone else.
    /// </summary>
    internal sealed class MaskNames
    {
        public sealed class Entry { public string Space, Real, Code; }

        public string Source, Central, ProjectId, Title;
        /// <summary>The masked copies made from this model: names are not swapped back in those.</summary>
        public List<string> Copies = new List<string>();
        public List<Entry> Entries = new List<Entry>();

        [JsonIgnore] public HashSet<string> InUse = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        [JsonIgnore] private Dictionary<string, string> _codes;
        [JsonIgnore] private readonly Dictionary<string, int> _next = new Dictionary<string, int>();
        [JsonIgnore] private string _file;

        /// <summary>
        /// The same folder the BIMEra Revit MCP uses, so that its Run Script button can turn the codes back into real names.
        /// These files hold your real names: never share them, and never copy them into a project folder.
        /// </summary>
        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BIMEra", "RevitMCP", "masks");

        // ---------- codes ----------

        /// <summary>
        /// Real words share one code wherever they appear. Short values such as "1" or "A" get a code per kind,
        /// or a door mark "1" would read "Grid 001". Levels and their plans go together ("L1").
        /// </summary>
        private static string Space(string kind, string real) =>
            Regex.IsMatch(real, @"\p{L}{3}") ? "*" : kind == "Level" || kind == "View" ? "Level" : kind;

        public string Code(string kind, string real)
        {
            if (string.IsNullOrWhiteSpace(real)) return real;
            if (_codes == null)
            {
                _codes = new Dictionary<string, string>();
                foreach (var e in Entries) { _codes[e.Space + "\n" + e.Real] = e.Code; InUse.Add(e.Code); _issued.Add(e.Code); }
            }
            if (_issued.Contains(real)) return real; // masked already
            var key = Space(kind, real) + "\n" + real;
            if (_codes.TryGetValue(key, out var code)) return code;
            _next.TryGetValue(kind, out int n);
            do code = kind + " " + (++n).ToString("000"); while (!InUse.Add(code));
            _next[kind] = n;
            _codes[key] = code; _issued.Add(code);
            Entries.Add(new Entry { Space = Space(kind, real), Real = real, Code = code });
            return code;
        }
        [JsonIgnore] private readonly HashSet<string> _issued = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>The code this text already has as a name, or null.</summary>
        public string Known(string real) => _codes != null && real != null && _codes.TryGetValue("*\n" + real, out var c) ? c : null;

        // ---------- which model ----------

        public static MaskNames For(Document doc)
        {
            string path = doc.PathName, central = CentralPath(doc), id = doc.ProjectInformation?.UniqueId;
            var found = All().FirstOrDefault(m => m.Matches(path, central, id, doc.Title));
            if (found == null) found = new MaskNames { _file = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".dat") };
            found.Source = path; found.Central = central; found.ProjectId = id; found.Title = doc.Title;
            return found;
        }

        /// <summary>The list for the model with this path, or null. Null for a masked copy itself.</summary>
        public static MaskNames Find(Document doc)
        {
            if (doc == null || string.IsNullOrEmpty(doc.PathName) || !Directory.Exists(Folder)) return null;
            var all = All();
            return all.Any(m => m.Copies.Any(c => Same(c, doc.PathName))) ? null
                : all.FirstOrDefault(m => m.Matches(doc.PathName, CentralPath(doc), doc.ProjectInformation?.UniqueId, doc.Title));
        }

        private bool Matches(string path, string central, string id, string title) =>
            Same(Source, path) || Same(Central, central) || (id != null && id == ProjectId && string.Equals(title, Title, StringComparison.OrdinalIgnoreCase));

        internal static bool Same(string a, string b) => !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static string CentralPath(Document doc)
        {
            try { return doc.IsWorkshared ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : null; } catch { return null; }
        }

        private static List<MaskNames> All()
        {
            var list = new List<MaskNames>();
            if (!Directory.Exists(Folder)) return list;
            foreach (var file in new DirectoryInfo(Folder).GetFiles("*.dat").Where(f => f.Name != "options.dat").OrderByDescending(f => f.LastWriteTimeUtc))
                try { var m = JsonConvert.DeserializeObject<MaskNames>(Unprotect(file.FullName)); m._file = file.FullName; list.Add(m); } catch { }
            return list;
        }

        public void Save() => Protect(_file, JsonConvert.SerializeObject(this));

        /// <summary>Code to real name, for Run Script.</summary>
        public string CodesJson() => JsonConvert.SerializeObject(Entries.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.First().Real));

        // ---------- encryption (Windows DPAPI, this user only) ----------

        [StructLayout(LayoutKind.Sequential)] private struct Blob { public int Size; public IntPtr Data; }
        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(ref Blob input, string description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr memory);

        internal static void Protect(string file, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var temp = file + ".tmp";
            File.WriteAllBytes(temp, Crypt(Encoding.UTF8.GetBytes(text), true));
            if (File.Exists(file)) File.Replace(temp, file, null); else File.Move(temp, file);
        }

        internal static string Unprotect(string file) => Encoding.UTF8.GetString(Crypt(File.ReadAllBytes(file), false));

        private static byte[] Crypt(byte[] data, bool protect)
        {
            var input = new Blob { Size = data.Length, Data = Marshal.AllocHGlobal(data.Length) };
            try
            {
                Marshal.Copy(data, 0, input.Data, data.Length);
                const int noPrompts = 1;
                bool ok = protect ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, noPrompts, out var output)
                                  : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, noPrompts, out output);
                if (!ok) throw new CryptographicException(Marshal.GetLastWin32Error());
                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, output.Size);
                LocalFree(output.Data);
                return result;
            }
            finally { Marshal.FreeHGlobal(input.Data); }
        }
    }
}
