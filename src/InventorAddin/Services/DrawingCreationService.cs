using Inventor;
using InventorAddin.Config;

namespace InventorAddin.Services;

internal sealed class DrawingCreationService
{
    private readonly Application _app;

    public DrawingCreationService(Application app) => _app = app;

    public string CreateDrawing(DrawingCreationOptions options)
    {
        var model = _app.ActiveDocument
                    ?? throw new InvalidOperationException("Không có tài liệu Part/Assembly đang mở.");

        if (model.DocumentType is not (DocumentTypeEnum.kPartDocumentObject
            or DocumentTypeEnum.kAssemblyDocumentObject))
            throw new InvalidOperationException("Tạo bản vẽ yêu cầu Part hoặc Assembly đang mở.");

        if (string.IsNullOrWhiteSpace(options.OutputPath))
            throw new InvalidOperationException("Chưa chọn đường dẫn file .idw xuất.");

        var template = ResolveTemplate(options.TemplatePath);
        var wasSilent = _app.SilentOperation;
        _app.SilentOperation = true;

        DrawingDocument drawing;
        try
        {
            drawing = (DrawingDocument)_app.Documents.Add(
                DocumentTypeEnum.kDrawingDocumentObject,
                templateFileName: template,
                createVisible: true);
        }
        finally
        {
            _app.SilentOperation = wasSilent;
        }

        var sheet = drawing.Sheets[1];
        sheet.Activate();

        var tg = _app.TransientGeometry;
        var center = tg.CreatePoint2d(sheet.Width / 2.0, sheet.Height / 2.0);

        // Base view — scale is refined after placement when PreferredScale == 0 (fit).
        var initialScale = options.PreferredScale > 0 ? options.PreferredScale : 1.0;
        var baseView = sheet.DrawingViews.AddBaseView(
            model,
            center,
            initialScale,
            ViewOrientationTypeEnum.kIsoTopRightViewOrientation,
            DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);

        if (options.PreferredScale <= 0)
            FitScale(sheet, baseView);

        if (options.AddProjectedViews)
        {
            // Orthographic projected views around the base (top / right relative positions).
            var topPos = tg.CreatePoint2d(baseView.Center.X, baseView.Center.Y + baseView.Height * 1.4);
            var rightPos = tg.CreatePoint2d(baseView.Center.X + baseView.Width * 1.4, baseView.Center.Y);

            try
            {
                sheet.DrawingViews.AddProjectedView(
                    baseView, topPos, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
            }
            catch { /* template / view may reject */ }

            try
            {
                sheet.DrawingViews.AddProjectedView(
                    baseView, rightPos, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
            }
            catch { /* ignore */ }
        }

        if (options.AddPartsList && model.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject)
        {
            try
            {
                var place = tg.CreatePoint2d(sheet.Width * 0.05, sheet.Height * 0.95);
                sheet.PartsLists.Add(baseView, place, PartsListLevelEnum.kStructuredAllLevels);
            }
            catch
            {
                // Parts list may require a structured BOM enabled on the assembly.
            }
        }

        if (options.AddBalloons && model.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject)
        {
            // Automatic ballooning depends heavily on template / view style;
            // leave a clear no-op with documentation rather than fragile COM calls.
            // Users can run Inventor's "Balloon" command after creation if needed.
        }

        Directory.CreateDirectory(Path.GetDirectoryName(options.OutputPath)!);
        drawing.SaveAs(options.OutputPath, false);
        return options.OutputPath;
    }

    private string ResolveTemplate(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
            return configured;

        // Default Inventor templates under InstallPath\Templates
        try
        {
            var install = _app.InstallPath;
            var candidates = new[]
            {
                Path.Combine(install, "Templates", "Metric", "ANSI (mm).idw"),
                Path.Combine(install, "Templates", "Metric", "ISO.idw"),
                Path.Combine(install, "Templates", "Standard.idw"),
                Path.Combine(install, "Templates", "idw", "Standard.idw"),
            };
            foreach (var c in candidates)
            {
                if (File.Exists(c))
                    return c;
            }
        }
        catch { /* fall through */ }

        // Empty string lets Inventor use the default drawing template.
        return "";
    }

    private static void FitScale(Sheet sheet, DrawingView view)
    {
        // Target ~45% of the smaller sheet dimension for the base view footprint.
        var target = Math.Min(sheet.Width, sheet.Height) * 0.45;
        var current = Math.Max(view.Width, view.Height);
        if (current <= 0)
            return;

        var factor = target / current;
        var newScale = view.Scale * factor;

        // Snap to a common engineering scale near the fitted value.
        var standards = new[]
        {
            0.01, 0.02, 0.05, 0.1, 0.2, 0.25, 0.5, 1.0, 2.0, 5.0, 10.0
        };
        var best = standards.OrderBy(s => Math.Abs(Math.Log(s) - Math.Log(Math.Max(newScale, 1e-6)))).First();
        try { view.Scale = best; }
        catch { try { view.Scale = newScale; } catch { /* keep */ } }
    }
}
