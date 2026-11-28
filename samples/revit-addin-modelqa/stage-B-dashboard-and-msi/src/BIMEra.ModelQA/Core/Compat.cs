using Autodesk.Revit.DB;

namespace BIMEra.ModelQA.Core
{
    /// <summary>
    /// The few places where Revit years differ, kept in one file.
    /// Revit 2024+ stores element ids as 64-bit numbers (ElementId.Value);
    /// Revit 2023 only has IntegerValue, and Revit 2026+ removed IntegerValue.
    /// </summary>
    public static class Compat
    {
        public static long IdValue(ElementId id)
        {
#if REVIT2023
            return id.IntegerValue;
#else
            return id.Value;
#endif
        }

        public static ElementId ToId(long value)
        {
#if REVIT2023
            return new ElementId((int)value);
#else
            return new ElementId(value);
#endif
        }
    }
}
