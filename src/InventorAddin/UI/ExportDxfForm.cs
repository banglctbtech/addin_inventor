using System.Text;
using Inventor;
using InventorAddin.Config;
using InventorAddin.Services;

namespace InventorAddin.UI;

internal sealed class ExportDxfForm : Form
{
    private readonly Application _app;
    private readonly TextBox _folder = new();
    private readonly CheckBox _flat = new() { Text = "Xuất flat pattern sheet metal", Checked = true, AutoSize = true };
    private readonly CheckBox _drawings = new() { Text = "Xuất bản vẽ .idw cạnh chi tiết (nếu có)", Checked = true, AutoSize = true };
    private readonly TextBox _log = new() { Multiline = true, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, ReadOnly = true, Font = new Font("Consolas", 9f) };

    public ExportDxfForm(Application app)
    {
        _app = app;
        Text = "Xuất DXF hàng loạt";
        Width = 640;
        Height = 480;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 140, ColumnCount = 2, Padding = new Padding(12) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var pathPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, Dock = DockStyle.Fill };
        _folder.Width = 360;
        var browse = new Button { Text = "Chọn thư mục…", AutoSize = true };
        browse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { Description = "Thư mục xuất DXF" };
            if (fbd.ShowDialog(this) == DialogResult.OK)
                _folder.Text = fbd.SelectedPath;
        };
        pathPanel.Controls.Add(_folder);
        pathPanel.Controls.Add(browse);
        top.Controls.Add(new Label { Text = "Thư mục:", AutoSize = true }, 0, 0);
        top.Controls.Add(pathPanel, 1, 0);
        top.Controls.Add(_flat, 1, 1);
        top.Controls.Add(_drawings, 1, 2);

        var run = new Button { Text = "Bắt đầu xuất", AutoSize = true };
        run.Click += (_, _) => DoExport();
        top.Controls.Add(run, 1, 3);

        Controls.Add(_log);
        Controls.Add(top);
    }

    private void DoExport()
    {
        try
        {
            var options = new DxfExportOptions
            {
                OutputFolder = _folder.Text.Trim(),
                ExportSheetMetalFlatPatterns = _flat.Checked,
                ExportDrawings = _drawings.Checked,
            };
            var entries = new DxfExportService(_app).Export(options);
            var sb = new StringBuilder();
            foreach (var e in entries)
                sb.AppendLine($"[{(e.Success ? "OK" : "FAIL")}] {e.Message}\n  {e.Source}\n  -> {e.Output}\n");
            _log.Text = sb.ToString();
            MessageBox.Show(this,
                $"Hoàn tất. Thành công: {entries.Count(x => x.Success)} / {entries.Count}. Xem nhật ký bên dưới và file log trong thư mục xuất.",
                "Xuất DXF", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
