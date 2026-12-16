#nullable enable

using Fuookami.Ospf.Math;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;
/// <summary>
/// 信息单位 / Information units.
/// </summary>
/// <remarks>
/// **这里修掉了一个真实错误，而它属于最容易被放过的那一类。**
///
/// 对齐核对时发现：**本仓原来的 `Kilobyte` 用的是 1024**，
/// **而`Kilobyte` 是 `Scale.kilo × 8 = 8000`**。**1024 是 `Kibibyte` 的值。**
/// `Megabyte`/`Gigabyte` 同样错了（用了 1024²、1024³）。
///
/// **这个错误不会报错，只会让"1 GB 的磁盘"按二进制解释——差 7.4%。**
/// **而"KB 到底是 1000 还是 1024"在业界本来就被混用，所以谁也不会怀疑代码。**
///
/// **这里修掉这个错误，并把十进制（KB/MB/GB…）与二进制（KiB/MiB/GiB…）两套都建全。**
///
/// ** fixes a real defect, and it belongs to the easiest kind to let through.**
///
/// Checking against its turned up that **this repo's `Kilobyte` used 1024**,
/// **while it is `Scale.kilo × 8 = 8000`**. **1024 is `Kibibyte`'s value.**
/// `Megabyte`/`Gigabyte` were wrong the same way (1024², 1024³).
///
/// **Nothing throws — it only makes "a 1 GB disk" read as binary, off by 7.4%.**
/// **And "is a KB 1000 or 1024" is genuinely mixed in practice, so nobody suspects the implementation.**
///
/// ** fixes that and builds out both families: decimal (KB/MB/GB…) and binary (KiB/MiB/GiB…).**
/// </remarks>
public static class InformationUnits {
    // **基准是 bit**：十进制字节单位是 `10^n × 8`，二进制字节单位是 `1024^n × 8`。
    // **两套的符号也不同**（`KB` 对 `KiB`），所以混用可以从符号上看出来——
    // **前提是两者都建出来了；原来只建了"KB 但值是 KiB"，符号与数值对不上，从外面完全看不出来。**
    //
    // **The base is the bit**: decimal byte units are `10^n × 8`, binary ones are `1024^n × 8`.
    // **The symbols differ too** (`KB` versus `KiB`), so a mix-up shows in the symbol —
    // **provided both exist; the original had "KB holding KiB's value", where symbol and magnitude disagree invisibly.**

    /// <summary>比特 / Bit.</summary>
    public static readonly PhysicalUnit Bit = SIBaseUnits.Bit;

    /// <summary>千比特（10³）/ Kilobit.</summary>
    public static readonly PhysicalUnit Kilobit = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Kilo), "kilobit", "kbit"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology, UnitDomains.Telecommunications));
    /// <summary>兆比特（10⁶）/ Megabit.</summary>
    public static readonly PhysicalUnit Megabit = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Mega), "megabit", "Mbit"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology, UnitDomains.Telecommunications));
    /// <summary>吉比特（10⁹）/ Gigabit.</summary>
    public static readonly PhysicalUnit Gigabit = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Giga), "gigabit", "Gbit"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology, UnitDomains.Telecommunications));
    /// <summary>太比特（10¹²）/ Terabit.</summary>
    public static readonly PhysicalUnit Terabit = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Tera), "terabit", "Tbit"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology, UnitDomains.Telecommunications));
    /// <summary>拍比特（10¹⁵）/ Petabit.</summary>
    public static readonly PhysicalUnit Petabit = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Peta), "petabit", "Pbit"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology, UnitDomains.Telecommunications));
    /// <summary>艾比特（10¹⁸）/ Exabit.</summary>
    public static readonly PhysicalUnit Exabit = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Exa), "exabit", "Ebit"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology, UnitDomains.Telecommunications));

    /// <summary>字节（8 bit）/ Byte.</summary>
    public static readonly PhysicalUnit Byte = UnitTagMetadata.With(
        unit: new DerivedUnit(Bit.ScaleMultiply(Scale.Invoke(8)), "byte", "B"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));

    /// <summary>**千字节（1000 字节，不是 1024）** / Kilobyte, one thousand bytes.</summary>
    /// <remarks>
    /// **1000，不是 1024。** **1024 是 `Kibibyte`。**
    /// **本仓原来这里写的是 1024，而符号写着 `KB`**——**符号与数值对不上，从外面完全看不出来。**
    ///
    /// **One thousand, not 1024.** **1024 is `Kibibyte`.**
    /// **This repo used to say 1024 here while the symbol said `KB`** — **symbol and magnitude disagreed, invisibly.**
    /// </remarks>
    public static readonly PhysicalUnit Kilobyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Kilo), "kilobyte", "KB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>兆字节（10⁶）/ Megabyte.</summary>
    public static readonly PhysicalUnit Megabyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Mega), "megabyte", "MB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>吉字节（10⁹）/ Gigabyte.</summary>
    public static readonly PhysicalUnit Gigabyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Giga), "gigabyte", "GB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>太字节（10¹²）/ Terabyte.</summary>
    public static readonly PhysicalUnit Terabyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Tera), "terabyte", "TB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>拍字节（10¹⁵）/ Petabyte.</summary>
    public static readonly PhysicalUnit Petabyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Peta), "petabyte", "PB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>艾字节（10¹⁸）/ Exabyte.</summary>
    public static readonly PhysicalUnit Exabyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Exa), "exabyte", "EB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));

    /// <summary>**基比字节（1024 字节）** / Kibibyte, 1024 bytes.</summary>
    public static readonly PhysicalUnit Kibibyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Invoke(1024)), "kibibyte", "KiB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>**兆比字节（1024²）** / Mebibyte.</summary>
    public static readonly PhysicalUnit Mebibyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Invoke(1048576)), "mebibyte", "MiB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>**吉比字节（1024³）** / Gibibyte.</summary>
    public static readonly PhysicalUnit Gibibyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Invoke(1073741824)), "gibibyte", "GiB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));
    /// <summary>**太比字节（1024⁴）** / Tebibyte.</summary>
    public static readonly PhysicalUnit Tebibyte = UnitTagMetadata.With(
        unit: new DerivedUnit(Byte.ScaleMultiply(Scale.Invoke(1099511627776)), "tebibyte", "TiB"),
        affiliations: UnitTagSets.Create(UnitAffiliations.IEC),
        applicableDomains: UnitTagSets.Create(UnitDomains.Computing, UnitDomains.InformationTechnology));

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
