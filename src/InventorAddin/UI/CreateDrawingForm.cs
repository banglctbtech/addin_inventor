using Inventor;
using InventorAddin.Config;
using InventorAddin.Services;

namespace InventorAddin.UI;

internal sealed class CreateDrawingForm : Form
{
    private readonly Application _app;
    private readonly TextBox _template = new();
    private readonly TextBox _output = new();
    private readonly CheckBox _projected = new() { Text = "Thêm hình chiếu phụ (projected)", Checked = true, AutoSize = true };
    private readonly CheckBox _partsList = new() { Text = "Thêm Parts List (assembly)", Checked = true, AutoSize = true };
    private readonly CheckBox _balloons = new() { Text = "Gợi ý balloon (cần chạy tay nếu template yêu cầu)", AutoSize = true };
    private readonly NumericUpDown _scale = new()
    {
        DecimalPlaces = 3,
        Minimum = 0,
        Maximum = 100,
        Value = 0,
        Increment = 0.1M,
    };

    public CreateDrawingForm(Application app)
    {
        _app = app;
        Text = "Tạo bản vẽ tự động";
        Width = 560;
        Height = 360;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9f);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control c)
        {
            var i = root.RowCount++;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(new Label { Text = label, AutoSize = true }, 0, i);
            c.Dock = DockStyle.Fill;
            root.Controls.Add(c, 1, i);
        }

        Row("Template .idw:", BrowseRow(_template, isFolder: false, filter: "Inventor Drawing (*.idw)|*.idw", save: false));
        Row("File xuất .idw:", BrowseRow(_output, isFolder: false, filter: "Inventor Drawing (*.idw)|*.idw", save: true));
        Row("Tỷ lệ (0 = tự vừa):", _scale);
        Row("", _projected);
        Row("", _partsList);
        Row("", _balloons);

        var hint = new Label
        {
            Text = "Tạo Base View (iso) + projected; scale fit khi tỷ lệ = 0. Để trống template → mẫu mặc định của Inventor.",
            AutoSize = true,
            ForeColor = Color.DimGray,
        };
        var hr = root.RowCount++;
        root.SetColumnSpan(hint, 2);
        root.Controls.Add(hint, 0, hr);

        var go = new Button { Text = "Tạo bản vẽ", AutoSize = true };
        go.Click += (_, _) => DoCreate();
        root.Controls.Add(go, 1, root.RowCount++);

        Controls.Add(root);
    }

    private static Control BrowseRow(TextBox box, bool isFolder, string filter, bool save)
    {
        var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, Dock = DockStyle.Fill };
        box.Width = 280;
        var btn = new Button { Text = "Chọn…", AutoSize = true };
        btn.Click += (_, _) =>
        {
            if (isFolder)
            {
                using var fbd = new FolderBrowserDialog();
                if (fbd.ShowDialog() == DialogResult.OK)
                    box.Text = fbd.SelectedPath;
                return;
            }

            if (save)
            {
                using var sfd = new SaveFileDialog { Filter = filter, FileName = "Drawing.idw" };
                if (sfd.ShowDialog() == DialogResult.OK)
                    box.Text = sfd.FileName;
            }
            else
            {
                using var ofd = new OpenFileDialog { Filter = filter };
                if (ofd.ShowDialog() == DialogResult.OK)
                    box.Text = ofd.FileName;
            }
        };
        panel.Controls.Add(box);
        panel.Controls.Add(btn);
        return panel;
    }

    private void DoCreate()
    {
        try
        {
            var options = new DrawingCreationOptions
            {
                TemplatePath = _template.Text.Trim(),
                OutputPath = _output.Text.Trim(),
                AddProjectedViews = _projected.Checked,
                AddPartsList = _partsList.Checked,
                AddBalloons = _balloons.Checked,
                PreferredScale = (double)_scale.Value,
            };
            var path = new DrawingCreationService(_app).CreateDrawing(options);
            MessageBox.Show(this, "Đã tạo bản vẽ:\n" + path, "Thành công",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
