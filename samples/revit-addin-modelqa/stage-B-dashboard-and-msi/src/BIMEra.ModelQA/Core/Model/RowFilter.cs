using System;

namespace BIMEra.ModelQA.Core.Model
{
    /// <summary>Decides which rows the list shows: the chosen check and the search text (all columns).</summary>
    public static class RowFilter
    {
        public const string AllChecks = "All checks";

        public static bool Matches(QaRow row, string check, string search)
        {
            if (row == null) return false;
            if (!string.IsNullOrEmpty(check) && check != AllChecks && row.Check != check) return false;
            if (string.IsNullOrWhiteSpace(search)) return true;

            string s = search.Trim();
            return Has(row.Check, s) || Has(row.Severity, s) || Has(row.Problem, s)
                || Has(row.ElementText, s) || Has(row.Details, s) || Has(row.IdText, s);
        }

        private static bool Has(string text, string search)
        {
            return text != null && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
