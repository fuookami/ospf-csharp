#nullable enable

using System;
using System.Collections.Generic;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Math.Algebra.Number;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;
/// <summary>
/// 单位转换规则 / Unit conversion rule.
/// sealed interface -> abstract record + sealed subtypes.
/// </summary>
public abstract record UnitConversionRule {
    /// <summary>线性比例因子 / Linear scale factor.</summary>
    public abstract Scale Scale { get; init; }

    /// <summary>是否为仿射转换 / Whether this is an affine conversion.</summary>
    public bool IsAffine => this is Affine;

    /// <summary>
    /// 线性转换规则 / Linear conversion rule.
    /// standard = value * scale.
    /// </summary>
    public sealed record Linear : UnitConversionRule {
        public override Scale Scale { get; init; }

        /// <summary>构造线性转换规则 / Create a linear conversion rule.</summary>
        /// <param name="scale">比例因子 / Scale factor.</param>
        public Linear(Scale scale) { Scale = scale; }
    }

    /// <summary>
    /// 仿射转换规则 / Affine conversion rule.
    /// standard = value * scale + offset.
    /// </summary>
    public sealed record Affine : UnitConversionRule {
        public override Scale Scale { get; init; }
        public FltX Offset { get; init; }
        /// <summary>精确有理偏移量；用于要求整数结果的精确换算 / Exact rational offset for conversions that require integer results.</summary>
        public RtnX? ExactOffset { get; init; }

        /// <summary>构造仿射转换规则 / Create an affine conversion rule.</summary>
        /// <param name="scale">比例因子 / Scale factor.</param>
        /// <param name="offset">给浮点换算使用的偏移量 / Offset used by floating-point conversion.</param>
        /// <param name="exactOffset">可选精确有理偏移量；null 表示只有浮点偏移 / Optional exact rational offset; null keeps the floating offset only.</param>
        public Affine(Scale scale, FltX offset, RtnX? exactOffset = null) {
            Scale = scale;
            Offset = offset;
            ExactOffset = exactOffset;
        }
    }
}

/// <summary>
/// 物理单位抽象类 / Abstract physical unit.
/// </summary>
public abstract class PhysicalUnit {
    /// <summary>单位名称 / Unit name.</summary>
    public abstract string? Name { get; }

    /// <summary>单位符号 / Unit symbol.</summary>
    public abstract string? Symbol { get; }

    /// <summary>单位量纲 / Unit dimension.</summary>
    public abstract DerivedQuantity Quantity { get; }

    /// <summary>单位归属标签；空集合表示尚未记录归属 / Unit affiliations; an empty set means no affiliation is recorded.</summary>
    public virtual IReadOnlySet<UnitAffiliation> Affiliations => UnitTagSets.EmptyAffiliations;

    /// <summary>单位的常见用途标签，不限制量纲或换算 / Common-use tags that do not restrict dimension or conversion.</summary>
    public virtual IReadOnlySet<UnitDomainTag> ApplicableDomains => UnitTagSets.EmptyDomains;

    /// <summary>取值域 / Value domain.</summary>
    public virtual QuantityDomain Domain => Quantity.Domain;

    /// <summary>转换规则 / Conversion rule to standard unit.</summary>
    public abstract UnitConversionRule ConversionRule { get; }

    /// <summary>比例 / Scale.</summary>
    public Scale Scale => ConversionRule.Scale;

    /// <summary>是否为仿射单位 / Whether affine.</summary>
    public bool IsAffine => ConversionRule.IsAffine;

    /// <summary>是否表示测量点而非差值 / Whether the unit represents a measurement point rather than a difference.</summary>
    public virtual bool IsPoint => IsAffine;

    /// <summary>检查量纲是否相同 / Check if dimensions match.</summary>
    /// <param name="other">待比较的单位 / Unit to compare.</param>
    /// <returns>量纲相同时为 true / True when the dimensions match.</returns>
    public bool SameDimension(PhysicalUnit other) => Quantity.Equals(other.Quantity);

    /// <summary>
    /// 线性转换比例因子 / Linear conversion scale factor.
    /// 量纲或点/差角色不匹配，或任一端为仿射单位时返回 null。
    /// Returns null when dimensions or point/difference roles differ, or either unit is affine.
    /// </summary>
    /// <param name="unit">目标单位 / Target unit.</param>
    /// <returns>线性比例因子；无法表示时为 null / Linear scale factor, or null when unavailable.</returns>
    public Scale? To(PhysicalUnit unit) {
        if (!Quantity.Equals(unit.Quantity) || IsPoint != unit.IsPoint) {
            return null;
        }

        if (IsAffine || unit.IsAffine) {
            return null;
        }

        return Scale / unit.Scale;
    }

    /// <summary>从另一个单位转换过来 / Convert from another unit.</summary>
    /// <param name="unit">源单位 / Source unit.</param>
    /// <returns>线性比例因子；无法表示时为 null / Linear scale factor, or null when unavailable.</returns>
    public Scale? From(PhysicalUnit unit) => unit.To(this);

    /// <summary>
    /// 将值从此单位转换到目标单位 / Convert a value from this unit to target.
    /// 支持线性与仿射转换，但要求量纲和点/差角色相同。
    /// Supports linear and affine conversions when dimensions and point/difference roles match.
    /// </summary>
    /// <param name="value">源单位下的数值 / Value in the source unit.</param>
    /// <param name="unit">目标单位 / Target unit.</param>
    /// <returns>换算后的数值；量纲或角色不匹配、比例不可用时为 null / Converted value, or null for mismatched dimensions or roles or unavailable scale.</returns>
    public FltX? ConvertValue(FltX value, PhysicalUnit unit) {
        if (!Quantity.Equals(unit.Quantity) || IsPoint != unit.IsPoint) {
            return null;
        }

        UnitConversionRule thisRule = ConversionRule;
        UnitConversionRule targetRule = unit.ConversionRule;

        if (thisRule is UnitConversionRule.Linear srcLin && targetRule is UnitConversionRule.Linear tgtLin) {
            FltX? factor = (srcLin.Scale / tgtLin.Scale)?.Value;
            if (factor == null) {
                return null;
            }

            return value * factor;
        }
        if (thisRule is UnitConversionRule.Linear srcLin2 && targetRule is UnitConversionRule.Affine tgtAff) {
            FltX? srcScale = srcLin2.Scale.Value;
            FltX? tgtScale = tgtAff.Scale.Value;
            if (srcScale == null || tgtScale == null) {
                return null;
            }

            return (value * srcScale - tgtAff.Offset) / tgtScale;
        }
        if (thisRule is UnitConversionRule.Affine srcAff && targetRule is UnitConversionRule.Linear tgtLin2) {
            FltX? srcScale = srcAff.Scale.Value;
            FltX? tgtScale = tgtLin2.Scale.Value;
            if (srcScale == null || tgtScale == null) {
                return null;
            }

            return (value * srcScale + srcAff.Offset) / tgtScale;
        }
        if (thisRule is UnitConversionRule.Affine srcAff2 && targetRule is UnitConversionRule.Affine tgtAff2) {
            FltX? srcScale = srcAff2.Scale.Value;
            FltX? tgtScale = tgtAff2.Scale.Value;
            if (srcScale == null || tgtScale == null) {
                return null;
            }

            return (value * srcScale + srcAff2.Offset - tgtAff2.Offset) / tgtScale;
        }
        return null;
    }

    /// <summary>检查是否可以转换 / Check if convertible.</summary>
    /// <param name="unit">目标单位 / Target unit.</param>
    /// <returns>量纲和点/差角色一致时为 true / True when dimensions and point/difference roles match.</returns>
    public bool CanConvertTo(PhysicalUnit unit) => Quantity.Equals(unit.Quantity) && IsPoint == unit.IsPoint;

    /// <inheritdoc/>
    public override bool Equals(object? obj) {
        if (obj is not PhysicalUnit other) {
            return false;
        }

        if (ReferenceEquals(this, other)) {
            return true;
        }

        return Quantity.Equals(other.Quantity)
            && ConversionRule.Equals(other.ConversionRule)
            && IsPoint == other.IsPoint
            && Domain == other.Domain;
    }

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Quantity, ConversionRule, IsPoint, Domain);

    /// <inheritdoc/>
    public override string ToString() => Symbol ?? Name ?? $"{Quantity.DimensionSymbol()}({Scale})";
}

/// <summary>
/// 导出物理单位抽象类 / Derived physical unit abstract class.
/// </summary>
public abstract class DerivedPhysicalUnit : PhysicalUnit {
    private readonly PhysicalUnit _unit;
    private readonly IReadOnlySet<UnitAffiliation> _affiliations;
    private readonly IReadOnlySet<UnitDomainTag> _applicableDomains;

    /// <summary>
    /// 基于已有单位定义导出单位，并默认继承其描述性标签。
    /// Creates a derived unit and inherits its descriptive tags by default.
    /// </summary>
    /// <param name="unit">用于导出量纲和比例的基础单位 / Unit used to derive dimension and scale.</param>
    /// <param name="affiliations">可选归属覆写；null 表示继承 / Optional affiliation override; null inherits.</param>
    /// <param name="applicableDomains">可选领域覆写；null 表示继承 / Optional domain override; null inherits.</param>
    protected DerivedPhysicalUnit(
        PhysicalUnit unit,
        IEnumerable<UnitAffiliation>? affiliations = null,
        IEnumerable<UnitDomainTag>? applicableDomains = null) {
        _unit = unit;
        _affiliations = affiliations is null ? unit.Affiliations : UnitTagSets.Copy(affiliations);
        _applicableDomains = applicableDomains is null ? unit.ApplicableDomains : UnitTagSets.Copy(applicableDomains);
    }

    /// <inheritdoc/>
    public override IReadOnlySet<UnitAffiliation> Affiliations => _affiliations;

    /// <inheritdoc/>
    public override IReadOnlySet<UnitDomainTag> ApplicableDomains => _applicableDomains;

    /// <inheritdoc/>
    public override DerivedQuantity Quantity => _unit.Quantity;

    /// <inheritdoc/>
    public override QuantityDomain Domain => _unit.Domain;

    /// <inheritdoc/>
    public override bool IsPoint => _unit.IsPoint;

    /// <inheritdoc/>
    public override UnitConversionRule ConversionRule => _unit.ConversionRule;
}

/// <summary>
/// 匿名物理单位 / Anonymous physical unit.
/// Used for dynamically created unit instances (e.g. unit arithmetic).
/// </summary>
public sealed class AnonymousPhysicalUnit : PhysicalUnit {
    /// <summary>构造匿名单位 / Create an anonymous unit.</summary>
    /// <param name="quantity">单位量纲 / Unit dimension.</param>
    /// <param name="conversionRule">到标准单位的转换规则 / Conversion rule to the standard unit.</param>
    /// <param name="name">可选单位名称 / Optional unit name.</param>
    /// <param name="symbol">可选单位符号 / Optional unit symbol.</param>
    /// <param name="domain">可选取值域 / Optional value domain.</param>
    /// <param name="isPoint">是否为温度点；null 表示沿用转换规则（仿射即点）/ Whether the unit is a temperature point; null follows the conversion rule, where affine means point.</param>
    /// <param name="affiliations">单位归属标签；默认空集合 / Unit affiliations; defaults to an empty set.</param>
    /// <param name="applicableDomains">适用领域标签；默认空集合 / Applicable domains; defaults to an empty set.</param>
    public AnonymousPhysicalUnit(
        DerivedQuantity quantity,
        UnitConversionRule conversionRule,
        string? name = null,
        string? symbol = null,
        QuantityDomain? domain = null,
        bool? isPoint = null,
        IEnumerable<UnitAffiliation>? affiliations = null,
        IEnumerable<UnitDomainTag>? applicableDomains = null) {
        _quantity = quantity;
        _conversionRule = conversionRule;
        _name = name;
        _symbol = symbol;
        _domain = domain ?? quantity.Domain;
        _isPoint = isPoint ?? conversionRule.IsAffine;
        _affiliations = affiliations is null ? UnitTagSets.EmptyAffiliations : UnitTagSets.Copy(affiliations);
        _applicableDomains = applicableDomains is null ? UnitTagSets.EmptyDomains : UnitTagSets.Copy(applicableDomains);
    }

    private readonly DerivedQuantity _quantity;
    private readonly UnitConversionRule _conversionRule;
    private readonly string? _name;
    private readonly string? _symbol;
    private readonly QuantityDomain _domain;
    private readonly bool _isPoint;
    private readonly IReadOnlySet<UnitAffiliation> _affiliations;
    private readonly IReadOnlySet<UnitDomainTag> _applicableDomains;

    public override string? Name => _name;
    public override string? Symbol => _symbol;
    public override DerivedQuantity Quantity => _quantity;
    public override QuantityDomain Domain => _domain;
    public override bool IsPoint => _isPoint;
    public override UnitConversionRule ConversionRule => _conversionRule;
    public override IReadOnlySet<UnitAffiliation> Affiliations => _affiliations;
    public override IReadOnlySet<UnitDomainTag> ApplicableDomains => _applicableDomains;

    public override bool Equals(object? obj) {
        if (obj is not PhysicalUnit other) {
            return false;
        }

        if (ReferenceEquals(this, other)) {
            return true;
        }

        return Quantity.Equals(other.Quantity)
            && ConversionRule.Equals(other.ConversionRule)
            && IsPoint == other.IsPoint
            && Domain == other.Domain;
    }

    public override int GetHashCode() => HashCode.Combine(Quantity, ConversionRule, IsPoint, Domain);

    public override string ToString() => Symbol ?? "";
}

/// <summary>
/// 无单位（无量纲）/ No unit (dimensionless).
/// </summary>
public sealed class NoneUnit : PhysicalUnit {
    public static readonly NoneUnit Instance = new();
    private NoneUnit() { }

    public override string? Name => null;
    public override string? Symbol => null;
    public override DerivedQuantity Quantity => DerivedQuantity.Dimensionless;
    public override UnitConversionRule ConversionRule => new UnitConversionRule.Linear(Scale.Invoke(1));
}

/// <summary>
/// 量纲单位（无量纲）/ Quantity unit (dimensionless).
/// </summary>
public sealed class QuantityUnit : PhysicalUnit {
    /// <summary>构造无量纲量纲单位 / Create a dimensionless quantity unit.</summary>
    /// <param name="name">可选单位名称 / Optional unit name.</param>
    /// <param name="symbol">可选单位符号 / Optional unit symbol.</param>
    /// <param name="affiliations">单位归属标签；默认空集合 / Unit affiliations; defaults to an empty set.</param>
    /// <param name="applicableDomains">适用领域标签；默认空集合 / Applicable domains; defaults to an empty set.</param>
    public QuantityUnit(
        string? name = null,
        string? symbol = null,
        IEnumerable<UnitAffiliation>? affiliations = null,
        IEnumerable<UnitDomainTag>? applicableDomains = null) {
        _name = name;
        _symbol = symbol;
        _affiliations = affiliations is null ? UnitTagSets.EmptyAffiliations : UnitTagSets.Copy(affiliations);
        _applicableDomains = applicableDomains is null ? UnitTagSets.EmptyDomains : UnitTagSets.Copy(applicableDomains);
    }

    private readonly string? _name;
    private readonly string? _symbol;
    private readonly IReadOnlySet<UnitAffiliation> _affiliations;
    private readonly IReadOnlySet<UnitDomainTag> _applicableDomains;

    public override string? Name => _name;
    public override string? Symbol => _symbol;
    public override DerivedQuantity Quantity => DerivedQuantity.Dimensionless;
    public override UnitConversionRule ConversionRule => new UnitConversionRule.Linear(Scale.Invoke(1));
    public override IReadOnlySet<UnitAffiliation> Affiliations => _affiliations;
    public override IReadOnlySet<UnitDomainTag> ApplicableDomains => _applicableDomains;

    /// <summary>量纲单位按名称和符号比较，标签不参与相等性 / Quantity units compare by name and symbol; tags never participate.</summary>
    public override bool Equals(object? obj) {
        if (ReferenceEquals(this, obj)) {
            return true;
        }

        if (obj is not QuantityUnit other) {
            return false;
        }

        return Name == other.Name && Symbol == other.Symbol;
    }

    public override int GetHashCode() => HashCode.Combine(Name, Symbol);
}

// ============================================================================
// 单位运算符 / Unit Operators
// ============================================================================

/// <summary>
/// PhysicalUnit 运算扩展 / PhysicalUnit operator extensions.
/// </summary>
public static class PhysicalUnitOperators {
    private static void RequireLinear(PhysicalUnit unit, string operation) {
        if (unit.IsAffine) {
            throw new InvalidOperationException($"Cannot {operation} affine unit '{unit}'. Use a linear difference unit instead.");
        }
    }

    /// <summary>单位与 Scale 相乘 / Multiply unit by Scale.</summary>
    public static PhysicalUnit ScaleMultiply(this PhysicalUnit unit, Scale scale) {
        RequireLinear(unit, "scale");
        return new AnonymousPhysicalUnit(
            quantity: unit.Quantity,
            conversionRule: new UnitConversionRule.Linear(unit.Scale * scale),
            domain: unit.Domain,
            isPoint: unit.IsPoint,
            affiliations: unit.Affiliations,
            applicableDomains: unit.ApplicableDomains);
    }

    /// <summary>单位与 Scale 相除 / Divide unit by Scale.</summary>
    public static PhysicalUnit ScaleDivide(this PhysicalUnit unit, Scale scale) {
        RequireLinear(unit, "scale");
        Scale divResult = unit.Scale / scale;
        return new AnonymousPhysicalUnit(
            quantity: unit.Quantity,
            conversionRule: new UnitConversionRule.Linear(divResult ?? throw new DivideByZeroException()),
            domain: unit.Domain,
            isPoint: unit.IsPoint,
            affiliations: unit.Affiliations,
            applicableDomains: unit.ApplicableDomains);
    }

    /// <summary>单位与整数相乘 / Multiply unit by int.</summary>
    public static PhysicalUnit Multiply(this PhysicalUnit unit, int scale) {
        RequireLinear(unit, "scale");
        return new AnonymousPhysicalUnit(
            quantity: unit.Quantity,
            conversionRule: new UnitConversionRule.Linear(unit.Scale * Scale.Invoke(scale)),
            domain: unit.Domain,
            isPoint: unit.IsPoint,
            affiliations: unit.Affiliations,
            applicableDomains: unit.ApplicableDomains);
    }

    /// <summary>单位与 double 相乘 / Multiply unit by double.</summary>
    public static PhysicalUnit Multiply(this PhysicalUnit unit, double scale) {
        RequireLinear(unit, "scale");
        return new AnonymousPhysicalUnit(
            quantity: unit.Quantity,
            conversionRule: new UnitConversionRule.Linear(unit.Scale * Scale.Invoke(scale)),
            domain: unit.Domain,
            isPoint: unit.IsPoint,
            affiliations: unit.Affiliations,
            applicableDomains: unit.ApplicableDomains);
    }

    /// <summary>两个单位相乘 / Multiply two units.</summary>
    public static PhysicalUnit Multiply(this PhysicalUnit lhs, PhysicalUnit rhs) {
        RequireLinear(lhs, "multiply");
        RequireLinear(rhs, "multiply");
        return new AnonymousPhysicalUnit(
            quantity: lhs.Quantity * rhs.Quantity,
            conversionRule: new UnitConversionRule.Linear(lhs.Scale * rhs.Scale),
            domain: QuantityDomainOps.Multiply(lhs.Domain, rhs.Domain),
            affiliations: IntersectAffiliationsWithNoneUnitNeutral(lhs, rhs),
            applicableDomains: UnitTagSets.Union(lhs.ApplicableDomains, rhs.ApplicableDomains));
    }

    /// <summary>两个单位相除 / Divide two units.</summary>
    public static PhysicalUnit Divide(this PhysicalUnit lhs, PhysicalUnit rhs) {
        RequireLinear(lhs, "divide");
        RequireLinear(rhs, "divide");
        return new AnonymousPhysicalUnit(
            quantity: lhs.Quantity / rhs.Quantity,
            conversionRule: new UnitConversionRule.Linear(lhs.Scale / rhs.Scale),
            domain: QuantityDomainOps.Divide(lhs.Domain, rhs.Domain),
            affiliations: IntersectAffiliationsWithNoneUnitNeutral(lhs, rhs),
            applicableDomains: UnitTagSets.Union(lhs.ApplicableDomains, rhs.ApplicableDomains));
    }

    private static IReadOnlySet<UnitAffiliation> IntersectAffiliationsWithNoneUnitNeutral(PhysicalUnit lhs, PhysicalUnit rhs) {
        if (ReferenceEquals(lhs, NoneUnit.Instance)) {
            return rhs.Affiliations;
        }
        if (ReferenceEquals(rhs, NoneUnit.Instance)) {
            return lhs.Affiliations;
        }

        return UnitTagSets.Intersect(lhs.Affiliations, rhs.Affiliations);
    }

    /// <summary>单位的幂运算 / Power operation on unit.</summary>
    public static PhysicalUnit Pow(this PhysicalUnit unit, int index) {
        RequireLinear(unit, "raise");
        if (index == 0) {
            return NoneUnit.Instance;
        }

        if (index > 0) {
            PhysicalUnit result = unit;
            for (int i = 1; i < index; i++) {
                result = result.Multiply(unit);
            }

            return result;
        }
        else {
            PhysicalUnit result = NoneUnit.Instance.Divide(unit);
            for (int i = 1; i < -index; i++) {
                result = result.Divide(unit);
            }

            return result;
        }
    }

    /// <summary>单位的倒数 / Reciprocal of unit.</summary>
    public static PhysicalUnit Reciprocal(this PhysicalUnit unit) => NoneUnit.Instance.Divide(unit);

    /// <summary>
    /// 获取单位的线性差值单位 / Get the linear difference unit of a unit.
    /// 仿射单位或点单位丢弃偏移量并转为线性差值单位；差值单位符号写成 `delta(原符号)`。
    /// Affine or point units become linear difference units whose symbol is `delta(original symbol)`.
    /// 已经是差值的线性单位原样返回。 / Already-linear difference units are returned unchanged.
    /// 差值单位保留量纲、取值域与两组描述性标签。 / The difference unit keeps the quantity, value domain and both tag sets.
    /// </summary>
    /// <param name="unit">源单位 / Source unit.</param>
    /// <returns>线性差值单位 / Linear difference unit.</returns>
    public static PhysicalUnit LinearDifferenceUnit(this PhysicalUnit unit) {
        if (!unit.IsAffine && !unit.IsPoint) {
            return unit;
        }

        return new AnonymousPhysicalUnit(
            quantity: unit.Quantity,
            conversionRule: new UnitConversionRule.Linear(unit.Scale),
            name: unit.Name is null ? null : $"{unit.Name} difference",
            symbol: unit.Symbol is null ? null : $"delta({unit.Symbol})",
            domain: unit.Domain,
            isPoint: false,
            affiliations: unit.Affiliations,
            applicableDomains: unit.ApplicableDomains);
    }
}
