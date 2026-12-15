using System.Text.Json.Serialization;

namespace InventorAddin.Config;

/// <summary>
/// JSON template for auto iProperties.
/// Placeholders: {FILENAME}, {FILEPATH}, {MATERIAL}, {DATE}, {USER}
/// </summary>
public sealed class IPropertyTemplate
{
    [JsonPropertyName("partNumber")]
    public string? PartNumber { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("project")]
    public string? Project { get; set; }

    [JsonPropertyName("customProperties")]
    public Dictionary<string, string>? CustomProperties { get; set; }

    [JsonPropertyName("overwriteExisting")]
    public bool OverwriteExisting { get; set; } = true;

    [JsonPropertyName("applyToReferencedDocuments")]
    public bool ApplyToReferencedDocuments { get; set; } = true;
}

public sealed class BomExportOptions
{
    /// <summary>Machining allowance (mm) added to each side of L and W (and H when 3D stock).</summary>
    public double MachiningAllowanceMm { get; set; } = 3.0;

    /// <summary>If true, apply allowance to thickness (H) as well; otherwise H stays as model thickness.</summary>
    public bool ApplyAllowanceToThickness { get; set; }

    /// <summary>Fallback density (g/cm³) when the part has no material density.</summary>
    public double FallbackDensityGPerCm3 { get; set; } = 7.85;

    public bool StructuredView { get; set; } = true;

    public string OutputPath { get; set; } = string.Empty;
}

public sealed class DxfExportOptions
{
    public string OutputFolder { get; set; } = string.Empty;
    public bool ExportSheetMetalFlatPatterns { get; set; } = true;
    public bool ExportDrawings { get; set; } = true;
    public bool IncludeSubAssemblies { get; set; } = true;
}

public sealed class DrawingCreationOptions
{
    public string TemplatePath { get; set; } = string.Empty;
    public string OutputPath { get; set; } = string.Empty;
    public bool AddProjectedViews { get; set; } = true;
    public bool AddPartsList { get; set; } = true;
    public bool AddBalloons { get; set; }
    public double PreferredScale { get; set; }
}
