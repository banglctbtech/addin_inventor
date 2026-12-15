using System.Text.Json;
using Inventor;
using InventorAddin.Config;

namespace InventorAddin.Services;

internal sealed class IPropertyService
{
    private readonly Application _app;

    public IPropertyService(Application app) => _app = app;

    public static string DefaultTemplatePath =>
        Path.Combine(AppContext.BaseDirectory, "Config", "default-iproperties.json");

    public IPropertyTemplate LoadTemplate(string? path = null)
    {
        var file = string.IsNullOrWhiteSpace(path) ? DefaultTemplatePath : path;
        if (!File.Exists(file))
            return new IPropertyTemplate();

        var json = File.ReadAllText(file);
        return JsonSerializer.Deserialize<IPropertyTemplate>(json) ?? new IPropertyTemplate();
    }

    public void SaveTemplate(IPropertyTemplate template, string path)
    {
        var json = JsonSerializer.Serialize(template, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    public int ApplyToActiveDocument(IPropertyTemplate template)
    {
        var doc = _app.ActiveDocument
                  ?? throw new InvalidOperationException("Không có tài liệu đang mở.");
        ApplyToDocument(doc, template);
        return 1;
    }

    /// <summary>
    /// Applies template to the active assembly and each unique referenced part/assembly document.
    /// </summary>
    public int ApplyToAssemblyBatch(IPropertyTemplate template)
    {
        var doc = _app.ActiveDocument
                  ?? throw new InvalidOperationException("Không có tài liệu đang mở.");
        if (doc.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
            throw new InvalidOperationException("Cần mở một cụm lắp (Assembly) để chạy hàng loạt.");

        var asm = (AssemblyDocument)doc;
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var count = 0;

        ApplyToDocument(asm, template);
        unique.Add(asm.FullDocumentName);
        count++;

        var leaf = asm.ComponentDefinition.Occurrences.AllLeafOccurrences;
        for (var i = 1; i <= leaf.Count; i++)
        {
            var occ = leaf[i];
            if (occ.Suppressed)
                continue;

            Document? refDoc = null;
            try
            {
                refDoc = occ.Definition.Document;
            }
            catch
            {
                continue;
            }

            if (refDoc is null || string.IsNullOrEmpty(refDoc.FullDocumentName))
                continue;
            if (!unique.Add(refDoc.FullDocumentName))
                continue;

            ApplyToDocument(refDoc, template);
            count++;
        }

        return count;
    }

    public void ApplyToDocument(Document doc, IPropertyTemplate template)
    {
        var ctx = BuildContext(doc);
        var design = PropertyAccess.GetSet(doc, PropertyAccess.DesignTracking);
        var summary = PropertyAccess.GetSet(doc, PropertyAccess.SummaryInfo);
        var docSummary = PropertyAccess.GetSet(doc, PropertyAccess.DocSummary);

        SetIfConfigured(design, "Part Number", Expand(template.PartNumber, ctx), template.OverwriteExisting);
        SetIfConfigured(design, "Description", Expand(template.Description, ctx), template.OverwriteExisting);
        SetIfConfigured(summary, "Title", Expand(template.Title, ctx), template.OverwriteExisting);
        SetIfConfigured(summary, "Author", Expand(template.Author, ctx), template.OverwriteExisting);
        SetIfConfigured(docSummary, "Project", Expand(template.Project, ctx), template.OverwriteExisting);

        if (template.CustomProperties is { Count: > 0 })
        {
            var custom = PropertyAccess.GetSet(doc, PropertyAccess.UserDefined);
            foreach (var kv in template.CustomProperties)
            {
                var value = Expand(kv.Value, ctx);
                if (value is null)
                    continue;
                PropertyAccess.SetProperty(custom, kv.Key, value, template.OverwriteExisting);
            }
        }

        try { doc.Update(); } catch { /* some docs reject Update while dirty in silent ops */ }
    }

    private static void SetIfConfigured(PropertySet set, string name, string? value, bool overwrite)
    {
        if (value is null)
            return;
        PropertyAccess.SetProperty(set, name, value, overwrite);
    }

    private Dictionary<string, string> BuildContext(Document doc)
    {
        var fileName = Path.GetFileNameWithoutExtension(doc.FullFileName) ?? doc.DisplayName;
        var material = "";
        try
        {
            if (doc is PartDocument part)
                material = part.ComponentDefinition.Material?.Name ?? "";
        }
        catch { /* ignore */ }

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["FILENAME"] = fileName,
            ["FILEPATH"] = doc.FullFileName ?? "",
            ["MATERIAL"] = material,
            ["DATE"] = DateTime.Now.ToString("yyyy-MM-dd"),
            ["USER"] = Environment.UserName,
        };
    }

    /// <summary>Null template field means "do not touch"; empty string clears / writes blank.</summary>
    private static string? Expand(string? template, IReadOnlyDictionary<string, string> ctx)
    {
        if (template is null)
            return null;
        var result = template;
        foreach (var kv in ctx)
            result = result.Replace("{" + kv.Key + "}", kv.Value, StringComparison.OrdinalIgnoreCase);
        return result;
    }
}
