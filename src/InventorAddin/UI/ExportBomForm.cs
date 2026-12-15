using Inventor;
using InventorAddin.Config;
using InventorAddin.Services;

namespace InventorAddin.UI;

internal sealed class ExportBomForm : Form
{
    private readonly Application _app;
    private readonly RadioButton _structured = new() { Text = "BOM có cấu trúc (Structured)", Checked = true, AutoSize = true };
    private readonly RadioButton _partsOnly = new() { Text = "Chỉ chi tiết (Parts Only)", AutoSize = true };
    private readonly NumericUpDown _allowance = new() { DecimalPlaces = 2, Minimum = 0, Maximum = 100, Value = 3, Increment = 0.5M };
    private readonly CheckBox _allowOnThickness = new() { Text = "Cộng lượng dư lên cả chiều dày (H)", AutoSize = true };
    private readonly NumericUpDown _fallbackDensity = new() { DecimalPlaces = 3, Minimum = 0.1M, Maximum = 30, Value = 7.85M, Increment = 0.05M };
    private readonly TextBox _output = new();

    public ExportBomForm(Application app)
    {
        _app = app;
        Text = "Xuất BOM ra Excel";
        Width = 540;
        Height = 360;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9f);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control c)
        {
            var i = root.RowCount++;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(new Label { Text = label, AutoSize = true }, 0, i);
            c.Dock = DockStyle.Fill;
            root.Controls.Add(c, 1, i);
        }

        var viewPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true };
        viewPanel.Controls.Add(_structured);
        viewPanel.Controls.Add(_partsOnly);
        Row("Kiểu BOM:", viewPanel);
        Row("Lượng dư gia công a (mm):", _allowance);
        Row("", _allowOnThickness);
        Row("Mật độ dự phòng (g/cm³):", _fallbackDensity);

        var pathPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, Dock = DockStyle.Fill, WrapContents = false };
        _output.Width = 260;
        var browse = new Button { Text = "Chọn…", AutoSize = true };
        browse.Click += (_, _) =>
        {
            using var sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "BOM.xlsx" };
            if (sfd.ShowDialog(this) == DialogResult.OK)
                _output.Text = sfd.FileName;
        };
        pathPanel.Controls.Add(_output);
        pathPanel.Controls.Add(browse);
        Row("File Excel:", pathPanel);

        var formula = new Label
        {
            Text = "Phôi: L'=L+2a, W'=W+2a, H'=H[+2a]; m(kg)=L'·W'·H'·ρ/1e6",
            AutoSize = true,
            ForeColor = Color.DimGray,
        };
        var fr = root.RowCount++;
        root.SetColumnSpan(formula, 2);
        root.Controls.Add(formula, 0, fr);

        var export = new Button { Text = "Xuất Excel", AutoSize = true };
        export.Click += (_, _) => DoExport();
        var er = root.RowCount++;
        root.Controls.Add(export, 1, er);

        Controls.Add(root);
    }

    private void DoExport()
    {
        try
        {
            var options = new BomExportOptions
            {
                StructuredView = _structured.Checked,
                MachiningAllowanceMm = (double)_allowance.Value,
                ApplyAllowanceToThickness = _allowOnThickness.Checked,
                FallbackDensityGPerCm3 = (double)_fallbackDensity.Value,
                OutputPath = _output.Text.Trim(),
            };
            var path = new BomExportService(_app).Export(options);
            MessageBox.Show(this, "Đã xuất:\n" + path, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
