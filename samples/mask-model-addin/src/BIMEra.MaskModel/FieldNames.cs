namespace BIMEra.MaskModel
{
    /// <summary>Revit's own field names that hold private data. Add your office's fields here.</summary>
    internal static class FieldNames
    {
        /// <summary>Project Information fields. Their values are also masked wherever else they are repeated in the model.</summary>
        public static readonly string[] ProjectInfoFields =
        {
            "Client Name", "Project Name", "Project Address", "Project Number", "Building Name",
            "Organization Name", "Organization Description", "Author",
        };

        /// <summary>Fields that hold a person's name. Any field ending in "By" is treated the same way.</summary>
        public static readonly string[] UserFields =
        {
            "Designed By", "Checked By", "Drawn By", "Approved By", "Owner", "Creator", "Last Changed By",
            "Edited By", "Borrowed By", "Requested By", "User Name", "Username", "Revit User",
        };
    }
}
