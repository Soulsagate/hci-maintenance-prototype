using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if MONOCHECK
using System.Web.Script.Serialization;
#else
using System.Text.Json;
#endif

namespace TrustMaint.Logging
{
    public class SavedRecord
    {
        public Summary Summary { get; set; }
        public List<LogEvent> Events { get; set; }
    }

    /// <summary>
    /// One JSON file per participant in Documents (hci_P7.json). Replaces localStorage and survives restarts.
    /// </summary>
    public static class Storage
    {
        public static string Folder
        {
            get
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrEmpty(docs)) docs = AppDomain.CurrentDomain.BaseDirectory;
                Directory.CreateDirectory(docs);
                return docs;
            }
        }

        public static string PathFor(string participant)
        {
            string safe = new string(participant.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
            return Path.Combine(Folder, "hci_" + safe + ".json");
        }

#if MONOCHECK
        // Build-check only (Mono has no System.Text.Json). The real build uses the #else branch.
        private static readonly JavaScriptSerializer Js = new JavaScriptSerializer();
        public static string ToJson(object value) { return Js.Serialize(value); }
        private static SavedRecord FromJson(string json) { return Js.Deserialize<SavedRecord>(json); }
        public static string DetailText(object detail)
        {
            if (detail == null) return "";
            if (detail is string) return (string)detail;
            return Js.Serialize(detail);
        }
#else
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        private static readonly JsonSerializerOptions Compact = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public static string ToJson(object value) { return JsonSerializer.Serialize(value, Options); }

        private static SavedRecord FromJson(string json) { return JsonSerializer.Deserialize<SavedRecord>(json, Options); }

        /// <summary>Readable detail text for the results grid / CSV (works for live objects and loaded JSON).</summary>
        public static string DetailText(object detail)
        {
            if (detail == null) return "";
            if (detail is string) return (string)detail;
            if (detail is JsonElement)
            {
                var el = (JsonElement)detail;
                if (el.ValueKind == JsonValueKind.String) return el.GetString();
                if (el.ValueKind == JsonValueKind.Null) return "";
                return JsonSerializer.Serialize(el, Compact);
            }
            return JsonSerializer.Serialize(detail, Compact);
        }
#endif

        public static void Save(SavedRecord record)
        {
            File.WriteAllText(PathFor(record.Summary.Participant), ToJson(record));
        }

        /// <summary>All saved results, keyed "hci_P7" like the HTML localStorage keys.</summary>
        public static SortedDictionary<string, SavedRecord> LoadAll()
        {
            var all = new SortedDictionary<string, SavedRecord>();
            foreach (string file in Directory.GetFiles(Folder, "hci_*.json"))
            {
                try
                {
                    SavedRecord rec = FromJson(File.ReadAllText(file));
                    if (rec != null && rec.Summary != null)
                        all[Path.GetFileNameWithoutExtension(file)] = rec;
                }
                catch (Exception)
                {
                    // skip unreadable files
                }
            }
            return all;
        }
    }
}
