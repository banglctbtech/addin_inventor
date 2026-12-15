using Inventor;
using InventorAddin.Config;
using InventorAddin.Services;

namespace InventorAddin.UI;

internal sealed class SetIPropertiesForm : Form
{
    private readonly Application _app;
    private readonly TextBox _partNumber = new();
    private readonly TextBox _description = new();
    private readonly TextBox _title = new();
    private readonly TextBox _author = new();
    private readonly TextBox _project = new();
    private readonly TextBox _customJson = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 100 };
    private readonly CheckBox _overwrite = new() { Text = "Ghi đè giá trị đã có", Checked = true, AutoSize = true };
    private readonly TextBox _templatePath = new();

    public SetIPropertiesForm(Application app)
    {
        _app = app;
        Text = "Thiết lập iProperties";
        Width = 560;
        Height = 560;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9f);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12),
            AutoSize = true,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddRow(string label, Control control)
        {
            var row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, 1, row);
        }

        AddRow("Part Number:", _partNumber);
        AddRow("Description:", _description);
        AddRow("Title:", _title);
        AddRow("Author:", _author);
        AddRow("Project:", _project);
        AddRow("Custom (JSON):", _customJson);
        AddRow("", _overwrite);
        AddRow("File mẫu JSON:", _templatePath);

        var btnRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnLoad = new Button { Text = "Tải mẫu…", AutoSize = true };
        var btnSave = new Button { Text = "Lưu mẫu…", AutoSize = true };
        var btnOne = new Button { Text = "Áp dụng tài liệu hiện tại", AutoSize = true };
        var btnBatch = new Button { Text = "Áp dụng hàng loạt (Assembly)", AutoSize = true };
        btnLoad.Click += (_, _) => LoadTemplateDialog();
        btnSave.Click += (_, _) => SaveTemplateDialog();
        btnOne.Click += (_, _) => Run(batch: false);
        btnBatch.Click += (_, _) => Run(batch: true);
        btnRow.Controls.AddRange(new Control[] { btnLoad, btnSave, btnOne, btnBatch });

        var rowBtn = layout.RowCount++;
        layout.SetColumnSpan(btnRow, 2);
        layout.Controls.Add(btnRow, 0, rowBtn);

        Controls.Add(layout);

        var svc = new IPropertyService(_app);
        ApplyTemplateToUi(svc.LoadTemplate());
        _templatePath.Text = IPropertyService.DefaultTemplatePath;
    }

    private void ApplyTemplateToUi(IPropertyTemplate t)
    {
        _partNumber.Text = t.PartNumber ?? "";
        _description.Text = t.Description ?? "";
        _title.Text = t.Title ?? "";
        _author.Text = t.Author ?? "";
        _project.Text = t.Project ?? "";
        _overwrite.Checked = t.OverwriteExisting;
        _customJson.Text = t.CustomProperties is null
            ? "{\n  \"MaVatTu\": \"\",\n  \"VatLieu\": \"{MATERIAL}\"\n}"
            : System.Text.Json.JsonSerializer.Serialize(t.CustomProperties, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    private IPropertyTemplate ReadUi()
    {
        Dictionary<string, string>? custom = null;
        try
        {
            custom = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(_customJson.Text);
        }
        catch
        {
            MessageBox.Show(this, "JSON thuộc tính tùy chỉnh không hợp lệ.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        return new IPropertyTemplate
        {
            PartNumber = _partNumber.Text,
            Description = _description.Text,
            Title = _title.Text,
            Author = _author.Text,
            Project = _project.Text,
            CustomProperties = custom,
            OverwriteExisting = _overwrite.Checked,
            ApplyToReferencedDocuments = true,
        };
    }

    private void LoadTemplateDialog()
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "JSON (*.json)|*.json",
            FileName = _templatePath.Text,
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;
        var svc = new IPropertyService(_app);
        ApplyTemplateToUi(svc.LoadTemplate(ofd.FileName));
        _templatePath.Text = ofd.FileName;
    }

    private void SaveTemplateDialog()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "JSON (*.json)|*.json",
            FileName = string.IsNullOrWhiteSpace(_templatePath.Text) ? "iproperties.json" : _templatePath.Text,
        };
        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;
        new IPropertyService(_app).SaveTemplate(ReadUi(), sfd.FileName);
        _templatePath.Text = sfd.FileName;
        MessageBox.Show(this, "Đã lưu mẫu.", "iProperties", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void Run(bool batch)
    {
        try
        {
            var svc = new IPropertyService(_app);
            var template = ReadUi();
            var n = batch ? svc.ApplyToAssemblyBatch(template) : svc.ApplyToActiveDocument(template);
            MessageBox.Show(this, $"Đã áp dụng iProperties cho {n} tài liệu.", "Thành công",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
