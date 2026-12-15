using System.Runtime.InteropServices;
using Inventor;
using InventorAddin.AddInUi;

namespace InventorAddin;

/// <summary>
/// COM entry point for Autodesk Inventor. ClassId must match the .addin manifest.
/// </summary>
[ComVisible(true)]
[Guid(AddInGuids.ClassId)]
public sealed class StandardAddInServer : ApplicationAddInServer
{
    private Application? _inventor;
    private RibbonBuilder? _ribbon;

    public void Activate(ApplicationAddInSite addInSiteObject, bool firstTime)
    {
        _inventor = addInSiteObject.Application
                    ?? throw new InvalidOperationException("Không lấy được Application của Inventor.");

        _ribbon = new RibbonBuilder(_inventor);
        _ribbon.Create(firstTime);
    }

    public void Deactivate()
    {
        _ribbon?.Dispose();
        _ribbon = null;

        if (_inventor is not null)
        {
            Marshal.ReleaseComObject(_inventor);
            _inventor = null;
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public void ExecuteCommand(int commandID)
    {
        // Legacy — unused for ribbon-based commands.
    }

    public object Automation => this!;
}
