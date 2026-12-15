using Inventor;
using InventorAddin.Config;

namespace InventorAddin.Services;

/// <summary>
/// Bounding-box dimensions and blank (phôi) mass estimation.
/// </summary>
/// <remarks>
/// <para><b>Công thức khối lượng phôi (blank/stock mass)</b></para>
/// <para>
/// 1. Lấy hộp bao (ưu tiên OrientedMinimumRangeBox của thân đầu tiên; nếu không có thì RangeBox).
/// 2. Các cạnh hộp (cm trong Inventor API nội bộ; quy đổi mm): L ≥ W ≥ H sau khi sắp xếp.
/// 3. Phôi có gia công:
///    L_phôi = L + 2·a,  W_phôi = W + 2·a,
///    H_phôi = H + 2·a  nếu ApplyAllowanceToThickness; ngược lại H_phôi = H
///    với a = MachiningAllowanceMm.
/// 4. V_phôi (mm³) = L_phôi · W_phôi · H_phôi.
/// 5. m_phôi (kg) = V_phôi · ρ / 1e6, với ρ là mật độ vật liệu (g/cm³ = 10⁻³ g/mm³).
///    ρ lấy từ Material.Density hoặc MassProperties.Density; fallback theo tùy chọn.
/// </para>
/// </remarks>
internal static class BoundingBoxHelper
{
    public readonly record struct BoxDims(double LengthMm, double WidthMm, double HeightMm);

    public readonly record struct BlankMassResult(
        BoxDims ModelBoxMm,
        BoxDims BlankBoxMm,
        double DensityGPerCm3,
        double BlankMassKg,
        string Source);

    /// <summary>Inventor database unit for length is cm.</summary>
    private const double CmToMm = 10.0;

    public static BoxDims? TryGetPartBoxMm(ComponentDefinition def)
    {
        try
        {
            if (def is PartComponentDefinition partDef)
            {
                var bodies = partDef.SurfaceBodies;
                if (bodies.Count >= 1)
                {
                    try
                    {
                        var oriented = bodies[1].OrientedMinimumRangeBox;
                        var d1 = oriented.DirectionOne.Length * CmToMm;
                        var d2 = oriented.DirectionTwo.Length * CmToMm;
                        var d3 = oriented.DirectionThree.Length * CmToMm;
                        return SortDims(d1, d2, d3);
                    }
                    catch
                    {
                        // Fall through to RangeBox.
                    }
                }
            }

            var box = def.RangeBox;
            var dx = Math.Abs(box.MaxPoint.X - box.MinPoint.X) * CmToMm;
            var dy = Math.Abs(box.MaxPoint.Y - box.MinPoint.Y) * CmToMm;
            var dz = Math.Abs(box.MaxPoint.Z - box.MinPoint.Z) * CmToMm;
            return SortDims(dx, dy, dz);
        }
        catch
        {
            return null;
        }
    }

    public static BlankMassResult? TryComputeBlankMass(ComponentDefinition def, BomExportOptions options)
    {
        var dims = TryGetPartBoxMm(def);
        if (dims is null)
            return null;

        var density = TryGetDensityGPerCm3(def) ?? options.FallbackDensityGPerCm3;
        var a = Math.Max(0, options.MachiningAllowanceMm);
        var blank = new BoxDims(
            dims.Value.LengthMm + 2 * a,
            dims.Value.WidthMm + 2 * a,
            options.ApplyAllowanceToThickness
                ? dims.Value.HeightMm + 2 * a
                : dims.Value.HeightMm);

        // mm³ · (g/cm³) / 1e6 = kg  because 1 g/cm³ = 1e-3 g/mm³ and 1 kg = 1000 g
        // V_mm3 * rho_g_per_cm3 * 1e-3 / 1000 = V * rho / 1e6
        var volumeMm3 = blank.LengthMm * blank.WidthMm * blank.HeightMm;
        var massKg = volumeMm3 * density / 1_000_000.0;

        return new BlankMassResult(dims.Value, blank, density, massKg, "oriented/range box + density");
    }

    public static double? TryGetMassKg(ComponentDefinition def)
    {
        try
        {
            // Inventor mass database unit is kg.
            return def.MassProperties.Mass;
        }
        catch
        {
            return null;
        }
    }

    private static double? TryGetDensityGPerCm3(ComponentDefinition def)
    {
        try
        {
            var d = def.Material?.Density ?? 0;
            if (d > 0)
                return d; // Inventor material density is g/cm³
        }
        catch { /* ignore */ }

        try
        {
            var d = def.MassProperties.Density;
            if (d > 0)
                return d;
        }
        catch { /* ignore */ }

        return null;
    }

    private static BoxDims SortDims(double a, double b, double c)
    {
        var arr = new[] { a, b, c };
        Array.Sort(arr);
        // L ≥ W ≥ H
        return new BoxDims(arr[2], arr[1], arr[0]);
    }
}
