// Compile-time stub of Autodesk.Inventor.Interop for Linux/CI builds without Inventor.
// Do NOT deploy this assembly. On Windows, reference the real Interop DLL instead.
#nullable enable
using System.Collections;
using System.Runtime.InteropServices;

namespace Inventor;

public enum DocumentTypeEnum
{
    kUnknownDocumentObject = 127,
    kPartDocumentObject = 12290,
    kAssemblyDocumentObject = 12291,
    kDrawingDocumentObject = 12292,
    kPresentationDocumentObject = 12293,
}

public enum BOMViewTypeEnum
{
    kModelDataBOMViewType = 51969,
    kStructuredBOMViewType = 51970,
    kPartsOnlyBOMViewType = 51971,
}

public enum BOMStructureEnum
{
    kDefaultBOMStructure = 51972,
    kNormalBOMStructure = 51973,
    kPhantomBOMStructure = 51974,
    kReferenceBOMStructure = 51975,
    kInseparableBOMStructure = 51976,
    kPurchasedBOMStructure = 51977,
}

public enum ViewOrientationTypeEnum
{
    kFrontViewOrientation = 10753,
    kTopViewOrientation = 10758,
    kIsoTopRightViewOrientation = 10764,
    kArbitraryViewOrientation = 10770,
}

public enum DrawingViewStyleEnum
{
    kHiddenLineDrawingViewStyle = 39937,
    kHiddenLineRemovedDrawingViewStyle = 39938,
    kShadedDrawingViewStyle = 39939,
}

public enum PropertyTypeEnum
{
    kTextProperty = 33793,
    kNumberProperty = 33794,
    kBooleanProperty = 33795,
    kDateProperty = 33796,
}

public enum CommandTypesEnum
{
    kShapeEditCmdType = 1,
    kQueryOnlyCmdType = 2,
}

public enum ButtonDisplayEnum
{
    kDisplayTextInLearningMode = 1,
    kAlwaysDisplayText = 2,
    kNoText = 3,
}

public enum RibbonPanelControlType
{
    Button = 0,
}

[ComVisible(false)]
public class InventorServerException : Exception
{
    public InventorServerException(string message) : base(message) { }
}

public interface Application
{
    Documents Documents { get; }
    Document ActiveDocument { get; }
    bool SilentOperation { get; set; }
    TransientGeometry TransientGeometry { get; }
    UserInterfaceManager UserInterfaceManager { get; }
    CommandManager CommandManager { get; }
    ApplicationAddInSite ApplicationAddInSite { get; }
    string InstallPath { get; }
    SoftwareVersion SoftwareVersion { get; }
    ApplicationAddIns ApplicationAddIns { get; }
    void CreateFileDialog(out FileDialog dialog);
}

public interface SoftwareVersion
{
    int Major { get; }
    int Minor { get; }
    string DisplayName { get; }
}

public interface ApplicationAddInSite
{
    Application Application { get; }
}

public interface ApplicationAddIns : IEnumerable
{
    ApplicationAddIn this[object index] { get; }
    int Count { get; }
}

public interface ApplicationAddIn
{
    string ClassIdString { get; }
    string DisplayName { get; }
    bool Activated { get; }
    object Automation { get; }
}

public interface FileDialog
{
    string DialogTitle { get; set; }
    string Filter { get; set; }
    string FilterIndex { get; set; }
    string FileName { get; set; }
    bool SuppressOptionsDialog { get; set; }
    void ShowOpen();
    void ShowSave();
}

public interface Documents
{
    int Count { get; }
    Document this[int index] { get; }
    Document Open(string fullDocumentName, bool openVisible = true);
    Document Add(DocumentTypeEnum documentType, string templateFileName = "", bool createVisible = true);
}

public interface Document
{
    DocumentTypeEnum DocumentType { get; }
    string DisplayName { get; }
    string FullFileName { get; }
    string FullDocumentName { get; }
    PropertySets PropertySets { get; }
    ComponentDefinition? ComponentDefinition { get; }
    void Update();
    void Save();
    void SaveAs(string fileName, bool saveCopyAs);
    void Close(bool skipSave = false);
    object Activate();
}

public interface PartDocument : Document
{
    new PartComponentDefinition ComponentDefinition { get; }
}

public interface AssemblyDocument : Document
{
    new AssemblyComponentDefinition ComponentDefinition { get; }
}

public interface DrawingDocument : Document
{
    Sheets Sheets { get; }
    string ActiveSheet { get; }
}

public interface PropertySets : IEnumerable
{
    int Count { get; }
    PropertySet this[object index] { get; }
    PropertySet Add(string name, string? internalName = null);
}

public interface PropertySet : IEnumerable
{
    string Name { get; }
    string InternalName { get; }
    int Count { get; }
    Property this[object index] { get; }
    Property Add(object value, string name, object? propId = null);
}

public interface Property
{
    string Name { get; }
    object Value { get; set; }
    string Expression { get; set; }
}

public interface ComponentDefinition
{
    Document Document { get; }
    Box RangeBox { get; }
    MassProperties MassProperties { get; }
    Material Material { get; }
    ComponentOccurrences Occurrences { get; }
}

public interface PartComponentDefinition : ComponentDefinition
{
    SurfaceBodies SurfaceBodies { get; }
    bool IsSheetMetal { get; }
}

public interface SheetMetalComponentDefinition : PartComponentDefinition
{
    FlatPattern FlatPattern { get; }
    bool HasFlatPattern { get; }
    void Unfold();
}

public interface AssemblyComponentDefinition : ComponentDefinition
{
    BOM BOM { get; }
    new ComponentOccurrences Occurrences { get; }
}

public interface ComponentOccurrences : IEnumerable
{
    int Count { get; }
    ComponentOccurrence this[int index] { get; }
    ComponentOccurrencesEnumerator AllLeafOccurrences { get; }
}

public interface ComponentOccurrencesEnumerator : IEnumerable
{
    int Count { get; }
    ComponentOccurrence this[int index] { get; }
}

public interface ComponentOccurrence
{
    string Name { get; }
    ComponentDefinition Definition { get; }
    bool Suppressed { get; }
    ComponentOccurrences SubOccurrences { get; }
    BOMStructureEnum BOMStructure { get; }
}

public interface BOM
{
    bool StructuredViewEnabled { get; set; }
    bool PartsOnlyViewEnabled { get; set; }
    bool StructuredViewFirstLevelOnly { get; set; }
    BOMViews BOMViews { get; }
}

public interface BOMViews : IEnumerable
{
    int Count { get; }
    BOMView this[object index] { get; }
}

public interface BOMView
{
    string Name { get; }
    BOMViewTypeEnum ViewType { get; }
    BOMRowsEnumerator BOMRows { get; }
}

public interface BOMRowsEnumerator : IEnumerable
{
    int Count { get; }
    BOMRow this[int index] { get; }
}

public interface BOMRow
{
    double ItemQuantity { get; }
    double TotalQuantity { get; }
    ComponentDefinitionsEnumerator ComponentDefinitions { get; }
    BOMRowsEnumerator ChildRows { get; }
    bool Promoted { get; }
}

public interface ComponentDefinitionsEnumerator : IEnumerable
{
    int Count { get; }
    ComponentDefinition this[int index] { get; }
}

public interface MassProperties
{
    double Mass { get; }
    double Area { get; }
    double Volume { get; }
    double Density { get; }
}

public interface Material
{
    string Name { get; }
    double Density { get; }
}

public interface Box
{
    Point MinPoint { get; }
    Point MaxPoint { get; }
}

public interface OrientedBox
{
    Point CornerPoint { get; }
    Vector DirectionOne { get; }
    Vector DirectionTwo { get; }
    Vector DirectionThree { get; }
}

public interface Point
{
    double X { get; set; }
    double Y { get; set; }
    double Z { get; set; }
    double[] Coords { get; }
}

public interface Vector
{
    double X { get; set; }
    double Y { get; set; }
    double Z { get; set; }
    double Length { get; }
}

public interface SurfaceBodies : IEnumerable
{
    int Count { get; }
    SurfaceBody this[int index] { get; }
}

public interface SurfaceBody
{
    OrientedBox OrientedMinimumRangeBox { get; }
    Box RangeBox { get; }
}

public interface FlatPattern
{
    DataIO DataIO { get; }
    Box RangeBox { get; }
}

public interface DataIO
{
    void WriteDataToFile(string format, string fileName);
}

public interface TransientGeometry
{
    Point CreatePoint(double x = 0, double y = 0, double z = 0);
    Vector CreateVector(double x = 0, double y = 0, double z = 0);
    Point2d CreatePoint2d(double x = 0, double y = 0);
}

public interface Point2d
{
    double X { get; set; }
    double Y { get; set; }
}

public interface Sheets : IEnumerable
{
    int Count { get; }
    Sheet this[int index] { get; }
    Sheet Add(string? name = null);
}

public interface Sheet
{
    string Name { get; set; }
    double Width { get; }
    double Height { get; }
    DrawingViews DrawingViews { get; }
    PartsLists PartsLists { get; }
    Balloons Balloons { get; }
    void Activate();
    void AddBorder(object borderDefinition, bool replaceExisting = true);
    void AddTitleBlock(object titleBlockDefinition, object? titleBlockLocation = null, object? promptStrings = null);
}

public interface DrawingViews : IEnumerable
{
    int Count { get; }
    DrawingView this[int index] { get; }
    DrawingView AddBaseView(
        Document model,
        Point2d position,
        double scale,
        ViewOrientationTypeEnum viewOrientation,
        DrawingViewStyleEnum viewStyle,
        string? modelViewName = null,
        object? arbitraryCamera = null,
        bool? additionalOptions = null);
    DrawingView AddProjectedView(
        DrawingView parentView,
        Point2d position,
        DrawingViewStyleEnum viewStyle,
        object? additionalOptions = null);
}

public interface DrawingView
{
    string Name { get; }
    double Scale { get; set; }
    Point2d Center { get; }
    double Width { get; }
    double Height { get; }
    Document ReferencedDocument { get; }
}

public interface PartsLists : IEnumerable
{
    int Count { get; }
    PartsList this[int index] { get; }
    PartsList Add(DrawingView drawingView, Point2d placementPoint, PartsListLevelEnum level = PartsListLevelEnum.kStructuredAllLevels);
}

public enum PartsListLevelEnum
{
    kStructured = 46593,
    kStructuredAllLevels = 46594,
    kPartsOnly = 46595,
}

public interface PartsList
{
    string Title { get; set; }
}

public interface Balloons : IEnumerable
{
    int Count { get; }
    Balloon this[int index] { get; }
    Balloon Add(object leaderPoints);
}

public interface Balloon
{
}

public interface UserInterfaceManager
{
    Ribbons Ribbons { get; }
    bool UserInteractionDisabled { get; set; }
}

public interface Ribbons : IEnumerable
{
    Ribbon this[string name] { get; }
}

public interface Ribbon
{
    RibbonTabs RibbonTabs { get; }
}

public interface RibbonTabs : IEnumerable
{
    RibbonTab this[string internalName] { get; }
    RibbonTab Add(string displayName, string internalName, string clientId, string? targetTabInternalName = null, bool insertBeforeTargetTab = false);
}

public interface RibbonTab
{
    string InternalName { get; }
    string DisplayName { get; }
    RibbonPanels RibbonPanels { get; }
}

public interface RibbonPanels : IEnumerable
{
    RibbonPanel this[string internalName] { get; }
    RibbonPanel Add(string displayName, string internalName, string clientId, string? targetPanelInternalName = null, bool insertBeforeTargetPanel = false);
}

public interface RibbonPanel
{
    string InternalName { get; }
    CommandControls CommandControls { get; }
}

public interface CommandControls : IEnumerable
{
    CommandControl AddButton(ButtonDefinition buttonDefinition, bool promote = false, bool? enable = null);
}

public interface CommandControl
{
}

public interface ButtonDefinition : ControlDefinition
{
    string DisplayName { get; }
    void Execute();
    event ButtonDefinitionSink_OnExecuteEventHandler OnExecute;
}

public delegate void ButtonDefinitionSink_OnExecuteEventHandler(NameValueMap context);

public interface NameValueMap
{
    int Count { get; }
    object this[object index] { get; }
    void Add(string key, object value);
}

public interface ControlDefinitions : IEnumerable
{
    ControlDefinition this[string internalName] { get; }
    ButtonDefinition AddButtonDefinition(
        string displayName,
        string internalName,
        CommandTypesEnum classification,
        string? clientId = null,
        string? descriptionText = null,
        string? toolTipText = null,
        object? standardIcon = null,
        object? largeIcon = null,
        ButtonDisplayEnum buttonDisplayType = ButtonDisplayEnum.kAlwaysDisplayText);
}

public interface ControlDefinition
{
    string InternalName { get; }
    bool Enabled { get; set; }
}

public interface ApplicationAddInServer
{
    void Activate(ApplicationAddInSite addInSiteObject, bool firstTime);
    void Deactivate();
    void ExecuteCommand(int commandID);
    object Automation { get; }
}

public interface CommandManager
{
    ControlDefinitions ControlDefinitions { get; }
}
