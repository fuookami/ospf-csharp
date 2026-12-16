#nullable enable

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;

/// <summary>
/// 单位归属标识 / Unit affiliation identifier.
/// 归属描述单位所属或常用于的单位体系，不代表其换算能力。 / Affiliation describes unit-system membership or common use, not convertibility.
/// </summary>
/// <param name="Id">稳定标识符 / Stable identifier.</param>
public sealed record UnitAffiliation(string Id);

/// <summary>
/// 内置单位归属注册表 / Registry of built-in unit affiliations.
/// </summary>
public static class UnitAffiliations {
    public static readonly UnitAffiliation Metric = new("metric");
    public static readonly UnitAffiliation SI = new("si");
    public static readonly UnitAffiliation IEC = new("iec");
    public static readonly UnitAffiliation MKS = new("mks");
    public static readonly UnitAffiliation MKSA = new("mksa");
    public static readonly UnitAffiliation CGS = new("cgs");
    public static readonly UnitAffiliation MTS = new("mts");
    public static readonly UnitAffiliation FPS = new("fps");
    public static readonly UnitAffiliation TechnicalMetric = new("technical-metric");
    public static readonly UnitAffiliation GravitationalMetric = new("gravitational-metric");
    /// <summary>英国英制 / British Imperial system.</summary>
    public static readonly UnitAffiliation Imperial = new("imperial");
    public static readonly UnitAffiliation USCustomary = new("us-customary");
    public static readonly UnitAffiliation USSurvey = new("us-survey");
    public static readonly UnitAffiliation Avoirdupois = new("avoirdupois");
    public static readonly UnitAffiliation Troy = new("troy");
    public static readonly UnitAffiliation SICompatible = new("si-compatible");
    public static readonly UnitAffiliation Natural = new("natural");
    public static readonly UnitAffiliation Atomic = new("atomic");
    public static readonly UnitAffiliation Planck = new("planck");
    public static readonly UnitAffiliation Stoney = new("stoney");
    public static readonly UnitAffiliation Hartree = new("hartree");
    public static readonly UnitAffiliation Rydberg = new("rydberg");
    public static readonly UnitAffiliation Gaussian = new("gaussian");
    public static readonly UnitAffiliation CGSElectrostatic = new("cgs-electrostatic");
    public static readonly UnitAffiliation CGSElectromagnetic = new("cgs-electromagnetic");
    public static readonly UnitAffiliation HeavisideLorentz = new("heaviside-lorentz");
    public static readonly UnitAffiliation Traditional = new("traditional");
}

/// <summary>
/// 单位适用领域标识 / Unit applicable-domain identifier.
/// 领域描述单位的常见用途，不限制物理量纲或换算。 / A domain describes common use without restricting dimension or conversion.
/// </summary>
/// <param name="Id">稳定标识符 / Stable identifier.</param>
public sealed record UnitDomainTag(string Id);

/// <summary>内置单位适用领域注册表 / Registry of built-in unit applicable domains.</summary>
public static class UnitDomains {
    public static readonly UnitDomainTag Nautical = new("nautical");
    public static readonly UnitDomainTag Maritime = new("maritime");
    public static readonly UnitDomainTag Navigation = new("navigation");
    public static readonly UnitDomainTag Aviation = new("aviation");
    public static readonly UnitDomainTag Surveying = new("surveying");
    public static readonly UnitDomainTag Geodesy = new("geodesy");
    public static readonly UnitDomainTag Cartography = new("cartography");
    public static readonly UnitDomainTag Astronomy = new("astronomy");
    public static readonly UnitDomainTag Astrophysics = new("astrophysics");
    public static readonly UnitDomainTag Spaceflight = new("spaceflight");
    public static readonly UnitDomainTag Jewelry = new("jewelry");
    public static readonly UnitDomainTag Cooking = new("cooking");
    public static readonly UnitDomainTag FoodIndustry = new("food-industry");
    public static readonly UnitDomainTag Nutrition = new("nutrition");
    public static readonly UnitDomainTag Agriculture = new("agriculture");
    public static readonly UnitDomainTag Commerce = new("commerce");
    public static readonly UnitDomainTag InformationTechnology = new("information-technology");
    public static readonly UnitDomainTag Telecommunications = new("telecommunications");
    public static readonly UnitDomainTag ElectricalEngineering = new("electrical-engineering");
    public static readonly UnitDomainTag MechanicalEngineering = new("mechanical-engineering");
    public static readonly UnitDomainTag CivilEngineering = new("civil-engineering");
    public static readonly UnitDomainTag Construction = new("construction");
    public static readonly UnitDomainTag Manufacturing = new("manufacturing");
    public static readonly UnitDomainTag Mining = new("mining");
    public static readonly UnitDomainTag Transportation = new("transportation");
    public static readonly UnitDomainTag Automotive = new("automotive");
    public static readonly UnitDomainTag Chemistry = new("chemistry");
    public static readonly UnitDomainTag Medicine = new("medicine");
    public static readonly UnitDomainTag Pharmacology = new("pharmacology");
    public static readonly UnitDomainTag Meteorology = new("meteorology");
    public static readonly UnitDomainTag Hydrology = new("hydrology");
    public static readonly UnitDomainTag Geophysics = new("geophysics");
    public static readonly UnitDomainTag Physics = new("physics");
    public static readonly UnitDomainTag Laboratory = new("laboratory");
    public static readonly UnitDomainTag Optics = new("optics");
    public static readonly UnitDomainTag Photometry = new("photometry");
    public static readonly UnitDomainTag Acoustics = new("acoustics");
    public static readonly UnitDomainTag Energy = new("energy");
    public static readonly UnitDomainTag Thermodynamics = new("thermodynamics");
    public static readonly UnitDomainTag Textile = new("textile");
    public static readonly UnitDomainTag Printing = new("printing");
    public static readonly UnitDomainTag Sports = new("sports");
    public static readonly UnitDomainTag Photography = new("photography");
    public static readonly UnitDomainTag Computing = new("computing");
    public static readonly UnitDomainTag Historical = new("historical");
}

internal static class UnitTagSets {
    internal static readonly IReadOnlySet<UnitAffiliation> EmptyAffiliations = Array.Empty<UnitAffiliation>().ToFrozenSet();
    internal static readonly IReadOnlySet<UnitDomainTag> EmptyDomains = Array.Empty<UnitDomainTag>().ToFrozenSet();

    internal static IReadOnlySet<T> Copy<T>(IEnumerable<T> values) where T : notnull => values.ToFrozenSet();

    internal static IReadOnlySet<T> Create<T>(params T[] values) where T : notnull => values.ToFrozenSet();

    internal static IReadOnlySet<T> Union<T>(IReadOnlySet<T> left, IReadOnlySet<T> right) where T : notnull =>
        left.Concat(right).ToFrozenSet();

    internal static IReadOnlySet<T> Intersect<T>(IReadOnlySet<T> left, IReadOnlySet<T> right) where T : notnull =>
        left.Where(right.Contains).ToFrozenSet();
}

internal static class UnitTagMetadata {
    internal static PhysicalUnit With(
        PhysicalUnit unit,
        IReadOnlySet<UnitAffiliation>? affiliations = null,
        IReadOnlySet<UnitDomainTag>? applicableDomains = null) =>
        new TaggedPhysicalUnit(unit, affiliations, applicableDomains);

    private sealed class TaggedPhysicalUnit : PhysicalUnit {
        private readonly PhysicalUnit _unit;
        private readonly IReadOnlySet<UnitAffiliation> _affiliations;
        private readonly IReadOnlySet<UnitDomainTag> _applicableDomains;

        internal TaggedPhysicalUnit(
            PhysicalUnit unit,
            IReadOnlySet<UnitAffiliation>? affiliations,
            IReadOnlySet<UnitDomainTag>? applicableDomains) {
            _unit = unit;
            _affiliations = affiliations is null ? unit.Affiliations : UnitTagSets.Copy(affiliations);
            _applicableDomains = applicableDomains is null ? unit.ApplicableDomains : UnitTagSets.Copy(applicableDomains);
        }

        public override string? Name => _unit.Name;
        public override string? Symbol => _unit.Symbol;
        public override DerivedQuantity Quantity => _unit.Quantity;
        public override QuantityDomain Domain => _unit.Domain;
        public override bool IsPoint => _unit.IsPoint;
        public override UnitConversionRule ConversionRule => _unit.ConversionRule;
        public override IReadOnlySet<UnitAffiliation> Affiliations => _affiliations;
        public override IReadOnlySet<UnitDomainTag> ApplicableDomains => _applicableDomains;
    }
}
