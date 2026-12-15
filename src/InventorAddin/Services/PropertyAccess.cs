using Inventor;

namespace InventorAddin.Services;

/// <summary>Helpers for reading/writing Inventor PropertySets by well-known names.</summary>
internal static class PropertyAccess
{
    public const string DesignTracking = "Design Tracking Properties";
    public const string SummaryInfo = "Inventor Summary Information";
    public const string DocSummary = "Inventor Document Summary Information";
    public const string UserDefined = "Inventor User Defined Properties";

    public static PropertySet GetSet(Document doc, string name)
    {
        try
        {
            return doc.PropertySets[name];
        }
        catch
        {
            // User-defined set may be missing on brand-new files — create it.
            if (name == UserDefined)
                return doc.PropertySets.Add(UserDefined);
            throw;
        }
    }

    public static void SetProperty(PropertySet set, string name, object value, bool overwrite)
    {
        try
        {
            var prop = set[name];
            if (!overwrite)
            {
                var current = prop.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(current))
                    return;
            }
            prop.Value = value;
        }
        catch
        {
            set.Add(value, name);
        }
    }

    public static string? TryGetString(PropertySet set, string name)
    {
        try
        {
            return set[name].Value?.ToString();
        }
        catch
        {
            return null;
        }
    }

    public static string GetPartNumber(Document doc)
    {
        try
        {
            return TryGetString(GetSet(doc, DesignTracking), "Part Number")
                   ?? Path.GetFileNameWithoutExtension(doc.FullFileName)
                   ?? doc.DisplayName;
        }
        catch
        {
            return Path.GetFileNameWithoutExtension(doc.FullFileName) ?? doc.DisplayName;
        }
    }
}
