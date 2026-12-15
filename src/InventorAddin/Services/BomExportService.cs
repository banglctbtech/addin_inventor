using ClosedXML.Excel;
using Inventor;
using InventorAddin.Config;

namespace InventorAddin.Services;

internal sealed class BomExportService
{
    private readonly Application _app;

    public BomExportService(Application app) => _app = app;

    public string Export(BomExportOptions options)
    {
        var doc = _app.ActiveDocument
                  ?? throw new InvalidOperationException("Không có tài liệu đang mở.");
        if (doc.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
            throw new InvalidOperationException("Xuất BOM yêu cầu tài liệu Assembly đang mở.");

        var asm = (AssemblyDocument)doc;
        var bom = asm.ComponentDefinition.BOM;
        bom.StructuredViewEnabled = true;
        bom.PartsOnlyViewEnabled = true;

        var viewType = options.StructuredView
            ? BOMViewTypeEnum.kStructuredBOMViewType
            : BOMViewTypeEnum.kPartsOnlyBOMViewType;

        BOMView? view = null;
        foreach (BOMView v in bom.BOMViews)
        {
            if (v.ViewType == viewType)
            {
                view = v;
                break;
            }
        }

        view ??= options.StructuredView
            ? bom.BOMViews["Structured"]
            : bom.BOMViews["Parts Only"];

        var rows = new List<BomLine>();
        CollectRows(view.BOMRows, rows, level: 1);

        if (string.IsNullOrWhiteSpace(options.OutputPath))
            throw new InvalidOperationException("Chưa chọn đường dẫn file Excel.");

        Directory.CreateDirectory(Path.GetDirectoryName(options.OutputPath)!);
        WriteExcel(rows, options, options.OutputPath);
        return options.OutputPath;
    }

    private static void CollectRows(BOMRowsEnumerator rows, List<BomLine> output, int level)
    {
        for (var i = 1; i <= rows.Count; i++)
        {
            var row = rows[i];
            ComponentDefinition? def = null;
            try
            {
                if (row.ComponentDefinitions.Count >= 1)
                    def = row.ComponentDefinitions[1];
            }
            catch { /* skip */ }

            Document? refDoc = null;
            try { refDoc = def?.Document; } catch { /* skip */ }

            var partNumber = refDoc is not null ? PropertyAccess.GetPartNumber(refDoc) : "";
            var description = "";
            if (refDoc is not null)
            {
                try
                {
                    description = PropertyAccess.TryGetString(
                        PropertyAccess.GetSet(refDoc, PropertyAccess.DesignTracking),
                        "Description") ?? "";
                }
                catch { /* ignore */ }
            }

            var material = "";
            try { material = def?.Material?.Name ?? ""; } catch { /* ignore */ }

            double? mass = def is not null ? BoundingBoxHelper.TryGetMassKg(def) : null;
            BoundingBoxHelper.BoxDims? box = def is not null
                ? BoundingBoxHelper.TryGetPartBoxMm(def)
                : null;

            output.Add(new BomLine(
                Level: level,
                PartNumber: partNumber,
                Description: description,
                Material: material,
                Quantity: row.TotalQuantity > 0 ? row.TotalQuantity : row.ItemQuantity,
                MassKg: mass,
                Box: box,
                Definition: def));

            try
            {
                if (row.ChildRows is { Count: > 0 })
                    CollectRows(row.ChildRows, output, level + 1);
            }
            catch { /* leaf */ }
        }
    }

    private static void WriteExcel(List<BomLine> rows, BomExportOptions options, string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("BOM");

        var headers = new[]
        {
            "Cấp", "Part Number", "Description", "Vật liệu", "Số lượng",
            "L (mm)", "W (mm)", "H (mm)", "Khối lượng CT (kg)",
            "L phôi (mm)", "W phôi (mm)", "H phôi (mm)",
            "Mật độ (g/cm³)", "Khối lượng phôi (kg)"
        };
        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];

        ws.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;

        for (var r = 0; r < rows.Count; r++)
        {
            var line = rows[r];
            var excelRow = r + 2;
            ws.Cell(excelRow, 1).Value = line.Level;
            ws.Cell(excelRow, 2).Value = line.PartNumber;
            ws.Cell(excelRow, 3).Value = line.Description;
            ws.Cell(excelRow, 4).Value = line.Material;
            ws.Cell(excelRow, 5).Value = line.Quantity;

            if (line.Box is { } box)
            {
                ws.Cell(excelRow, 6).Value = Math.Round(box.LengthMm, 3);
                ws.Cell(excelRow, 7).Value = Math.Round(box.WidthMm, 3);
                ws.Cell(excelRow, 8).Value = Math.Round(box.HeightMm, 3);
            }

            if (line.MassKg is { } mass)
                ws.Cell(excelRow, 9).Value = Math.Round(mass, 4);

            if (line.Definition is not null)
            {
                var blank = BoundingBoxHelper.TryComputeBlankMass(line.Definition, options);
                if (blank is { } b)
                {
                    ws.Cell(excelRow, 10).Value = Math.Round(b.BlankBoxMm.LengthMm, 3);
                    ws.Cell(excelRow, 11).Value = Math.Round(b.BlankBoxMm.WidthMm, 3);
                    ws.Cell(excelRow, 12).Value = Math.Round(b.BlankBoxMm.HeightMm, 3);
                    ws.Cell(excelRow, 13).Value = Math.Round(b.DensityGPerCm3, 4);
                    ws.Cell(excelRow, 14).Value = Math.Round(b.BlankMassKg, 4);
                }
            }
        }

        var note = wb.Worksheets.Add("CongThucPhoi");
        note.Cell(1, 1).Value = "Công thức khối lượng phôi";
        note.Cell(1, 1).Style.Font.Bold = true;
        note.Cell(2, 1).Value =
            "L_phôi = L + 2·a; W_phôi = W + 2·a; H_phôi = H (+ 2·a nếu bật gia công chiều dày); " +
            "m_phôi (kg) = (L_phôi·W_phôi·H_phôi) · ρ / 1e6; " +
            "a = lượng dư gia công (mm); ρ = mật độ vật liệu (g/cm³). " +
            $"a hiện tại = {options.MachiningAllowanceMm} mm; " +
            $"áp dụng lên H = {options.ApplyAllowanceToThickness}; " +
            $"ρ dự phòng = {options.FallbackDensityGPerCm3} g/cm³.";
        note.Column(1).Width = 120;

        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    private sealed record BomLine(
        int Level,
        string PartNumber,
        string Description,
        string Material,
        double Quantity,
        double? MassKg,
        BoundingBoxHelper.BoxDims? Box,
        ComponentDefinition? Definition);
}
