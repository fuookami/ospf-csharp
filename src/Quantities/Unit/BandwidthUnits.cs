#nullable enable

using Fuookami.Ospf.Math;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;
/// <summary>
/// 带宽/数据速率单位 / Bandwidth/data rate units.
/// </summary>
public static class BandwidthUnits {
    /// <summary>比特每秒 / Bits per second.</summary>
    public static readonly PhysicalUnit BitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(SIBaseUnits.Bit.Divide(SIBaseUnits.Second), "bits per second", "bit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC));
    /// <summary>千比特每秒 / Kilobits per second.</summary>
    public static readonly PhysicalUnit KilobitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Kilobit.Divide(SIBaseUnits.Second), "kilobits per second", "kbit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>兆比特每秒 / Megabits per second.</summary>
    public static readonly PhysicalUnit MegabitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Megabit.Divide(SIBaseUnits.Second), "megabits per second", "Mbit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>吉比特每秒 / Gigabits per second.</summary>
    public static readonly PhysicalUnit GigabitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Gigabit.Divide(SIBaseUnits.Second), "gigabits per second", "Gbit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>字节每秒 / Bytes per second.</summary>
    public static readonly PhysicalUnit BytesPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Byte.Divide(SIBaseUnits.Second), "bytes per second", "B/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC));

    // 以下 5 个按补齐（现存 5 个 → 10 个）。
    //
    // **带宽单位延续了 `Information` 的十进制/二进制之分**：
    // **`KilobytesPerSecond` 是 1000 B/s，`KibibytesPerSecond` 才是 1024 B/s。**
    // **定义到十进制那一套，所以这里也只有十进制。**
    //
 // The five below were added Bandwidth.kt (five existing, ten total).
    //
    // **Bandwidth keeps the decimal/binary split from `Information`**.
    // **`KilobytesPerSecond` is 1000 B/s and `KibibytesPerSecond` would be 1024.**
 // **The implementation defines only the decimal family, and so does this.**

    /// <summary>太比特每秒（10¹² bit/s）/ Terabit per second.</summary>
    public static readonly PhysicalUnit TerabitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Terabit.Divide(SIBaseUnits.Second), "terabit-per-second", "Tbit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>拍比特每秒（10¹⁵）/ Petabit per second.</summary>
    public static readonly PhysicalUnit PetabitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Petabit.Divide(SIBaseUnits.Second), "petabit-per-second", "Pbit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>艾比特每秒（10¹⁸）/ Exabit per second.</summary>
    public static readonly PhysicalUnit ExabitsPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Exabit.Divide(SIBaseUnits.Second), "exabit-per-second", "Ebit/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>**千字节每秒（1000 B/s，不是 1024）** / Kilobyte per second.</summary>
    public static readonly PhysicalUnit KilobytesPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Kilobyte.Divide(SIBaseUnits.Second), "kilobyte-per-second", "KB/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));
    /// <summary>兆字节每秒（10⁶ B/s）/ Megabyte per second.</summary>
    public static readonly PhysicalUnit MegabytesPerSecond = UnitTagMetadata.With(
        unit: new DerivedUnit(InformationUnits.Megabyte.Divide(SIBaseUnits.Second), "megabyte-per-second", "MB/s"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC));

    private sealed class DerivedUnit : DerivedPhysicalUnit {
        private readonly PhysicalUnit _inner;
        private readonly string _name;
        private readonly string _symbol;
        public DerivedUnit(PhysicalUnit inner, string name, string symbol) : base(inner) { _inner = inner; _name = name; _symbol = symbol; }
        public override string Name => _name;
        public override string Symbol => _symbol;
        public override DerivedQuantity Quantity => _inner.Quantity;
        public override UnitConversionRule ConversionRule => _inner.ConversionRule;
    }
}
