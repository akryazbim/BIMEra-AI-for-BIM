using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BIMEra.ModelQA.Core.Model
{
    /// <summary>Turns rows into CSV text that Excel opens correctly.</summary>
    public static class CsvWriter
    {
        public static string ToCsv(IEnumerable<QaRow> rows)
        {
            var sb = new StringBuilder();
            sb.Append("Check,Severity,Problem,Element,Details,Element id\r\n");
            foreach (var r in rows)
                sb.Append(string.Join(",", new[] { Q(r.Check), Q(r.Severity), Q(r.Problem), Q(r.ElementText), Q(r.Details), Q(r.IdText) }))
                  .Append("\r\n");
            return sb.ToString();
        }

        /// <summary>UTF-8 with a BOM, so Excel shows non-English text correctly.</summary>
        public static Encoding FileEncoding { get { return new UTF8Encoding(true); } }

        /// <summary>A suggested file name such as "ModelQA_S6_run1_20261121_2120.csv".</summary>
        public static string SuggestedFileName(string modelName, DateTime at)
        {
            string name = string.IsNullOrWhiteSpace(modelName) ? "model" : modelName;
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return "ModelQA_" + name + "_" + at.ToString("yyyyMMdd_HHmm") + ".csv";
        }

        // Quote a field if it has a comma, quote or line break; a leading = + - @ is
        // prefixed with ' so Excel shows model text as text and never runs it as a formula.
        private static string Q(string s)
        {
            s = s ?? "";
            if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
            return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }
    }
}
