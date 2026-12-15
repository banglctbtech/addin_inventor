using Inventor;
using InventorAddin.UI;
using InvRibbon = Inventor.Ribbon;

namespace InventorAddin.AddInUi;

internal sealed class RibbonBuilder
{
    private readonly Application _app;
    private readonly List<(ButtonDefinition Button, ButtonDefinitionSink_OnExecuteEventHandler Handler)> _buttons = new();

    public const string TabInternalName = "id_Tab_KickstartInventor";
    public const string PanelInternalName = "id_Panel_KickstartTools";

    public RibbonBuilder(Application app) => _app = app;

    public void Create(bool firstTime)
    {
        var defs = _app.CommandManager.ControlDefinitions;

        var btnIProp = AddButton(defs,
            "Thiết lập iProperties",
            "Kickstart_SetIProperties",
            "Gán Part Number, Description, Title, Author, Project và thuộc tính tùy chỉnh (đơn / hàng loạt).",
            () => Show(() => new SetIPropertiesForm(_app)));

        var btnBom = AddButton(defs,
            "Xuất BOM Excel",
            "Kickstart_ExportBom",
            "Xuất BOM assembly ra .xlsx kèm kích thước hộp bao, khối lượng và khối lượng phôi.",
            () => Show(() => new ExportBomForm(_app)));

        var btnDxf = AddButton(defs,
            "Xuất DXF hàng loạt",
            "Kickstart_ExportDxf",
            "Xuất flat pattern sheet metal và bản vẽ sang DXF theo Part Number.",
            () => Show(() => new ExportDxfForm(_app)));

        var btnDraw = AddButton(defs,
            "Tạo bản vẽ tự động",
            "Kickstart_CreateDrawing",
            "Tạo .idw từ Part/Assembly với base view, projected views và Parts List.",
            () => Show(() => new CreateDrawingForm(_app)));

        if (!firstTime)
            return;

        try
        {
            foreach (var ribbonName in new[] { "ZeroDoc", "Part", "Assembly", "Drawing" })
            {
                InvRibbon ribbon;
                try { ribbon = _app.UserInterfaceManager.Ribbons[ribbonName]; }
                catch { continue; }

                RibbonTab tab;
                try { tab = ribbon.RibbonTabs[TabInternalName]; }
                catch
                {
                    tab = ribbon.RibbonTabs.Add("Kickstart", TabInternalName, AddInGuids.ClientId);
                }

                RibbonPanel panel;
                try { panel = tab.RibbonPanels[PanelInternalName]; }
                catch
                {
                    panel = tab.RibbonPanels.Add("Công cụ", PanelInternalName, AddInGuids.ClientId);
                }

                TryAdd(panel, btnIProp);
                TryAdd(panel, btnBom);
                TryAdd(panel, btnDxf);
                TryAdd(panel, btnDraw);
            }
        }
        catch
        {
            // Ribbon customization can fail if UI is locked; commands remain in ControlDefinitions.
        }
    }

    public void Dispose()
    {
        foreach (var (button, handler) in _buttons)
        {
            try { button.OnExecute -= handler; }
            catch { /* COM teardown */ }
        }
        _buttons.Clear();
    }

    private ButtonDefinition AddButton(
        ControlDefinitions defs,
        string displayName,
        string internalName,
        string tooltip,
        Action onExecute)
    {
        ButtonDefinition button;
        try
        {
            button = (ButtonDefinition)defs[internalName];
        }
        catch
        {
            button = defs.AddButtonDefinition(
                displayName,
                internalName,
                CommandTypesEnum.kQueryOnlyCmdType,
                AddInGuids.ClientId,
                tooltip,
                tooltip,
                buttonDisplayType: ButtonDisplayEnum.kAlwaysDisplayText);
        }

        ButtonDefinitionSink_OnExecuteEventHandler handler = _ => onExecute();
        button.OnExecute += handler;
        _buttons.Add((button, handler));
        return button;
    }

    private static void TryAdd(RibbonPanel panel, ButtonDefinition button)
    {
        try { panel.CommandControls.AddButton(button, promote: true); }
        catch { /* already present */ }
    }

    private static void Show(Func<Form> factory)
    {
        try
        {
            using var form = factory();
            form.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Kickstart Inventor Add-in", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
