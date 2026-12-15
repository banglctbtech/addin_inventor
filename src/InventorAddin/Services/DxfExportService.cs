using System.Text;
using Inventor;
using InventorAddin.Config;

namespace InventorAddin.Services;

internal sealed class DxfExportService
{
    private readonly Application _app;

    public DxfExportService(Application app) => _app = app;

    public sealed record DxfLogEntry(string Source, string Output, bool Success, string Message);

    public IReadOnlyList<DxfLogEntry> Export(DxfExportOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.OutputFolder))
            throw new InvalidOperationException("Chưa chọn thư mục xuất DXF.");

        Directory.CreateDirectory(options.OutputFolder);
        var log = new List<DxfLogEntry>();
        var active = _app.ActiveDocument
                     ?? throw new InvalidOperationException("Không có tài liệu đang mở.");

        if (active.DocumentType == DocumentTypeEnum.kDrawingDocumentObject)
        {
            if (options.ExportDrawings)
                ExportDrawing((DrawingDocument)active, options.OutputFolder, log);
            return log;
        }

        if (active.DocumentType == DocumentTypeEnum.kPartDocumentObject)
        {
            if (options.ExportSheetMetalFlatPatterns)
                ExportPartFlatPattern((PartDocument)active, options.OutputFolder, log);
            return log;
        }

        if (active.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
            throw new InvalidOperationException("Cần Part, Assembly hoặc Drawing đang mở.");

        var asm = (AssemblyDocument)active;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Unique leaf documents
        var leaf = asm.ComponentDefinition.Occurrences.AllLeafOccurrences;
        for (var i = 1; i <= leaf.Count; i++)
        {
            var occ = leaf[i];
            if (occ.Suppressed)
                continue;

            Document? refDoc;
            try { refDoc = occ.Definition.Document; }
            catch { continue; }

            if (refDoc is null || !seen.Add(refDoc.FullDocumentName))
                continue;

            if (refDoc.DocumentType == DocumentTypeEnum.kPartDocumentObject
                && options.ExportSheetMetalFlatPatterns)
            {
                ExportPartFlatPattern((PartDocument)refDoc, options.OutputFolder, log);
            }
        }

        if (options.ExportDrawings)
        {
            // Look for sibling .idw next to each processed part (common vault layout).
            foreach (var entry in log.Where(e => e.Success).ToList())
            {
                // Already handled flat patterns; drawings discovered by part path convention.
            }

            foreach (var path in seen)
            {
                try
                {
                    var dir = Path.GetDirectoryName(path);
                    var name = Path.GetFileNameWithoutExtension(path);
                    if (dir is null || name is null)
                        continue;
                    var idw = Path.Combine(dir, name + ".idw");
                    if (!File.Exists(idw))
                        continue;

                    var wasSilent = _app.SilentOperation;
                    _app.SilentOperation = true;
                    try
                    {
                        var d = _app.Documents.Open(idw, openVisible: false);
                        if (d is DrawingDocument drawing)
                            ExportDrawing(drawing, options.OutputFolder, log);
                        d.Close(true);
                    }
                    finally
                    {
                        _app.SilentOperation = wasSilent;
                    }
                }
                catch (Exception ex)
                {
                    log.Add(new DxfLogEntry(path, "", false, "Không mở được bản vẽ: " + ex.Message));
                }
            }
        }

        WriteLogFile(options.OutputFolder, log);
        return log;
    }

    private void ExportPartFlatPattern(PartDocument part, string folder, List<DxfLogEntry> log)
    {
        var partNumber = PropertyAccess.GetPartNumber(part);
        var safeName = SanitizeFileName(partNumber);
        var outPath = Path.Combine(folder, safeName + "_Flat.dxf");

        try
        {
            var def = part.ComponentDefinition;
            if (!def.IsSheetMetal)
            {
                log.Add(new DxfLogEntry(part.FullFileName, outPath, false, "Không phải chi tiết sheet metal."));
                return;
            }

            // Sheet metal definition is the same COM object with a wider interface.
            var sm = (SheetMetalComponentDefinition)(object)def;
            if (!sm.HasFlatPattern)
                sm.Unfold();

            sm.FlatPattern.DataIO.WriteDataToFile("FLAT PATTERN DXF", outPath);
            log.Add(new DxfLogEntry(part.FullFileName, outPath, true, "Đã xuất flat pattern."));
        }
        catch (Exception ex)
        {
            log.Add(new DxfLogEntry(part.FullFileName, outPath, false, ex.Message));
        }
    }

    private void ExportDrawing(DrawingDocument drawing, string folder, List<DxfLogEntry> log)
    {
        var partNumber = PropertyAccess.GetPartNumber(drawing);
        if (string.IsNullOrWhiteSpace(partNumber) || partNumber == drawing.DisplayName)
            partNumber = Path.GetFileNameWithoutExtension(drawing.FullFileName) ?? drawing.DisplayName;

        var outPath = Path.Combine(folder, SanitizeFileName(partNumber) + ".dxf");
        try
        {
            // SaveCopyAs to DXF — Inventor resolves translator by extension.
            drawing.SaveAs(outPath, true);
            log.Add(new DxfLogEntry(drawing.FullFileName, outPath, true, "Đã xuất bản vẽ DXF."));
        }
        catch (Exception ex)
        {
            log.Add(new DxfLogEntry(drawing.FullFileName, outPath, false, ex.Message));
        }
    }

    private static void WriteLogFile(string folder, IReadOnlyList<DxfLogEntry> log)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Thời gian: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Tổng: {log.Count}, Thành công: {log.Count(l => l.Success)}, Lỗi: {log.Count(l => !l.Success)}");
        sb.AppendLine(new string('-', 80));
        foreach (var e in log)
        {
            sb.AppendLine($"[{(e.Success ? "OK" : "FAIL")}] {e.Source}");
            sb.AppendLine($"  -> {e.Output}");
            sb.AppendLine($"  {e.Message}");
        }

        File.WriteAllText(Path.Combine(folder, $"dxf-export-log_{DateTime.Now:yyyyMMdd_HHmmss}.txt"), sb.ToString(), Encoding.UTF8);
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return string.IsNullOrWhiteSpace(name) ? "unnamed" : name.Trim();
    }
}
