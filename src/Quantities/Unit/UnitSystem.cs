#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;
/// <summary>
/// 单位制接口 / Unit system interface.
/// </summary>
public interface IUnitSystem {
    /// <summary>单位制名称 / Unit system name.</summary>
    string Name { get; }

    /// <summary>推导单位保留归属的可选上限；null 表示不增加限制 / Optional affiliation limit for derived units; null adds no restriction.</summary>
    IReadOnlySet<UnitAffiliation>? DerivedUnitAffiliations => null;

    /// <summary>基本单位映射 / Base units by fundamental dimension.</summary>
    IReadOnlyDictionary<IFundamentalQuantityDimension, PhysicalUnit> BaseUnits { get; }

    /// <summary>用户指定的标准单位 / User-specified standard units.</summary>
    IDictionary<DerivedQuantity, PhysicalUnit> StandardUnits { get; }

    /// <summary>导出单位缓存 / Derived units cache.</summary>
    IDictionary<DerivedQuantity, PhysicalUnit> DerivedCache { get; }

    /// <summary>获取指定量纲的标准单位 / Get standard unit for a dimension.</summary>
    PhysicalUnit? GetStandardUnit(DerivedQuantity quantity);
}

/// <summary>具体单位制实现 / Concrete unit system implementation.</summary>
/// <param name="Name">单位制名称 / Unit-system name.</param>
/// <param name="BaseUnits">基本单位映射 / Base units by fundamental dimension.</param>
/// <param name="StandardUnits">显式指定的标准单位 / Explicitly specified standard units.</param>
/// <param name="DerivedCache">已推导单位缓存 / Cache of derived units.</param>
/// <param name="DerivedUnitAffiliations">推导单位的归属上限；null 表示无限制 / Affiliation limit for derived units; null means unrestricted.</param>
public sealed record ConcreteUnitSystem(
    string Name,
    IReadOnlyDictionary<IFundamentalQuantityDimension, PhysicalUnit> BaseUnits,
    IDictionary<DerivedQuantity, PhysicalUnit> StandardUnits,
    IDictionary<DerivedQuantity, PhysicalUnit> DerivedCache,
    IReadOnlySet<UnitAffiliation>? DerivedUnitAffiliations = null) : IUnitSystem {
    public PhysicalUnit? GetStandardUnit(DerivedQuantity quantity) {
        if (StandardUnits.TryGetValue(quantity, out PhysicalUnit? std)) {
            return std;
        }

        return UnitForDimension(quantity);
    }

    private PhysicalUnit? UnitForDimension(DerivedQuantity quantity) {
        if (quantity.Quantities.Count == 1) {
            FundamentalQuantity fq = quantity.Quantities[0];
            if (fq.Index == 1 && BaseUnits.TryGetValue(fq.Dimension, out PhysicalUnit? baseUnit)) {
                return baseUnit;
            }
        }

        if (DerivedCache.TryGetValue(quantity, out PhysicalUnit? cached)) {
            return cached;
        }

        PhysicalUnit? unit = DeriveUnit(quantity);
        if (unit != null) {
            DerivedCache[quantity] = unit;
        }

        return unit;
    }

    private PhysicalUnit? DeriveUnit(DerivedQuantity quantity) {
        var resultScale = Scale.Invoke(1);
        var symbolParts = new List<string>();
        IReadOnlySet<UnitAffiliation>? affiliations = null;
        IReadOnlySet<UnitDomainTag> applicableDomains = UnitTagSets.EmptyDomains;

        foreach (FundamentalQuantity fq in quantity.Quantities) {
            if (!BaseUnits.TryGetValue(fq.Dimension, out PhysicalUnit? baseUnit)) {
                return null;
            }

            int power = fq.Index;
            if (power == 0) {
                continue;
            }

            affiliations = affiliations is null
                ? baseUnit.Affiliations
                : UnitTagSets.Intersect(affiliations, baseUnit.Affiliations);
            applicableDomains = UnitTagSets.Union(applicableDomains, baseUnit.ApplicableDomains);

            Scale unitScale = baseUnit.Scale;
            if (power == 1) {
                resultScale = resultScale * unitScale;
            }
            else if (power == -1) {
                Scale div = resultScale / unitScale;
                if (div == null) {
                    return null;
                }

                resultScale = div;
            }
            else {
                var powScale = Scale.Invoke(1);
                int absPower = System.Math.Abs(power);
                for (int i = 0; i < absPower; i++) {
                    powScale = powScale * unitScale;
                }

                if (power > 0) {
                    resultScale = resultScale * powScale;
                }
                else {
                    Scale div = resultScale / powScale;
                    if (div == null) {
                        return null;
                    }

                    resultScale = div;
                }
            }

            string unitSym = baseUnit.Symbol ?? "";
            if (power == 1) {
                symbolParts.Add(unitSym);
            }
            else if (power == -1) {
                symbolParts.Add($"{unitSym}/");
            }
            else {
                symbolParts.Add($"{unitSym}^{power}");
            }
        }

        string symbol = string.Join("·", symbolParts);
        string name = $"derived_{quantity.DimensionSymbol()}";
        IReadOnlySet<UnitAffiliation> derivedAffiliations = affiliations ?? UnitTagSets.EmptyAffiliations;
        IReadOnlySet<UnitAffiliation>? affiliationLimit = DerivedUnitAffiliations;
        if (affiliationLimit is not null) {
            derivedAffiliations = UnitTagSets.Intersect(derivedAffiliations, affiliationLimit);
        }

        return new AnonymousPhysicalUnit(
            quantity: quantity,
            conversionRule: new UnitConversionRule.Linear(resultScale),
            name: name,
            symbol: symbol,
            affiliations: derivedAffiliations,
            applicableDomains: applicableDomains);
    }
}

/// <summary>单位制构造器 / Fluent builder for custom unit systems.</summary>
public sealed class UnitSystemBuilder {
    private readonly string _name;
    private readonly Dictionary<IFundamentalQuantityDimension, PhysicalUnit> _baseUnits;
    private readonly Dictionary<DerivedQuantity, PhysicalUnit> _derivedUnits;
    private readonly Dictionary<DerivedQuantity, PhysicalUnit> _standardUnits;
    private IReadOnlySet<UnitAffiliation>? _derivedUnitAffiliations;

    public UnitSystemBuilder(string name) {
        _name = name;
        _baseUnits = new Dictionary<IFundamentalQuantityDimension, PhysicalUnit>();
        _derivedUnits = new Dictionary<DerivedQuantity, PhysicalUnit>();
        _standardUnits = new Dictionary<DerivedQuantity, PhysicalUnit>();
        _derivedUnitAffiliations = null;
    }

    public UnitSystemBuilder(string name, IUnitSystem prototype) {
        _name = name;
        _baseUnits = new Dictionary<IFundamentalQuantityDimension, PhysicalUnit>(prototype.BaseUnits);
        _derivedUnits = new Dictionary<DerivedQuantity, PhysicalUnit>();
        _standardUnits = new Dictionary<DerivedQuantity, PhysicalUnit>(prototype.StandardUnits);
        IReadOnlySet<UnitAffiliation>? prototypeAffiliations = prototype.DerivedUnitAffiliations;
        _derivedUnitAffiliations = prototypeAffiliations is null ? null : UnitTagSets.Copy(prototypeAffiliations);
    }

    public UnitSystemBuilder AddBaseUnit(IFundamentalQuantityDimension dim, PhysicalUnit unit) {
        _baseUnits[dim] = unit;
        return this;
    }

    public UnitSystemBuilder SetStandardUnit(DerivedQuantity q, PhysicalUnit unit) {
        _standardUnits[q] = unit;
        return this;
    }

    /// <summary>
    /// 限定自动推导单位可保留的归属。
    /// Limit affiliations retained by automatically derived units.
    /// </summary>
    /// <param name="affiliations">归属上限；null 表示取消限制，空集合表示清除归属 / Affiliation limit; null removes the limit and an empty set clears affiliations.</param>
    /// <returns>当前构建器 / This builder.</returns>
    public UnitSystemBuilder WithDerivedUnitAffiliations(IEnumerable<UnitAffiliation>? affiliations) {
        _derivedUnitAffiliations = affiliations is null ? null : UnitTagSets.Copy(affiliations);
        return this;
    }

    public IUnitSystem Build() {
        return new ConcreteUnitSystem(
            Name: _name,
            BaseUnits: new Dictionary<IFundamentalQuantityDimension, PhysicalUnit>(_baseUnits),
            StandardUnits: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(_standardUnits),
            DerivedCache: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(_derivedUnits),
            DerivedUnitAffiliations: _derivedUnitAffiliations);
    }
}

// ============================================================================
// SI / MKS / CGS 单位制 / Unit systems
// ============================================================================

/// <summary>
/// SI 单位制 / SI unit system singleton.
/// </summary>
public static class SI {
    public static readonly IUnitSystem Instance = new ConcreteUnitSystem(
        "SI",
        BaseUnits: new Dictionary<IFundamentalQuantityDimension, PhysicalUnit> {
            [Dims.L] = SIBaseUnits.Meter,
            [Dims.M] = SIBaseUnits.Kilogram,
            [Dims.T] = SIBaseUnits.Second,
            [Dims.I] = SIBaseUnits.Ampere,
            [Dims.Theta] = SIBaseUnits.Kelvin,
            [Dims.N] = SIBaseUnits.Mole,
            [Dims.J] = SIBaseUnits.Candela,
            [Dims.B] = SIBaseUnits.Bit,
            [Dims.rad] = SIBaseUnits.Radian,
            [Dims.sr] = SIBaseUnits.Steradian,
        },
        StandardUnits: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit> {
            // 基础量纲标准单位 / Base dimension standard units
            [Dimensions.Length] = SIBaseUnits.Meter,
            [Dimensions.Mass] = SIBaseUnits.Kilogram,
            [Dimensions.Time] = SIBaseUnits.Second,
            [Dimensions.Current] = SIBaseUnits.Ampere,
            [Dimensions.AmountOfSubstance] = SIBaseUnits.Mole,
            [Dimensions.PlaneAngle] = SIBaseUnits.Radian,

            // 导出量纲标准单位 / Derived dimension standard units
            [Dimensions.Area] = AreaUnits.SquareMeter,
            [Dimensions.Volume] = VolumeUnits.CubicMeter,
            [Dimensions.Frequency] = FrequencyUnits.Hertz,
            [Dimensions.Force] = ForceUnits.Newton,
            [Dimensions.Pressure] = PressureUnits.Pascal,
            [Dimensions.Energy] = EnergyUnits.Joule,
            [Dimensions.Voltage] = VoltageUnits.Volt,
            [Dimensions.ElectricCharge] = ElectricChargeUnits.Coulomb,
            [Dimensions.Capacitance] = CapacitanceUnits.Farad,
            [Dimensions.Resistance] = ResistanceUnits.Ohm,
        },
        DerivedCache: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(),
        DerivedUnitAffiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.SI));
}

/// <summary>MKS 单位制 / MKS unit system singleton.</summary>
public static class MKS {
    public static readonly IUnitSystem Instance = new ConcreteUnitSystem(
        "MKS",
        BaseUnits: new Dictionary<IFundamentalQuantityDimension, PhysicalUnit> {
            [Dims.L] = SIBaseUnits.Meter,
            [Dims.M] = SIBaseUnits.Kilogram,
            [Dims.T] = SIBaseUnits.Second,
        },
        StandardUnits: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(),
        DerivedCache: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(),
        DerivedUnitAffiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.SI, UnitAffiliations.MKS));
}

/// <summary>CGS 单位制 / CGS unit system singleton.</summary>
public static class CGS {
    public static readonly IUnitSystem Instance = new ConcreteUnitSystem(
        "CGS",
        BaseUnits: new Dictionary<IFundamentalQuantityDimension, PhysicalUnit> {
            [Dims.L] = LengthUnits.Centimeter,
            [Dims.M] = MassUnits.Gram,
            [Dims.T] = SIBaseUnits.Second,
        },
        StandardUnits: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(),
        DerivedCache: new ConcurrentDictionary<DerivedQuantity, PhysicalUnit>(),
        DerivedUnitAffiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.CGS));
}
