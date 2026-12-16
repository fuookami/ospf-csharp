# Quantities

[简体中文](README_ch.md)

`Fuookami.Ospf.Quantities` provides typed physical quantities, unit conversion, dimensional analysis and unit systems.

## Namespaces

| Namespace | Contents |
| --- | --- |
| `Fuookami.Ospf.Quantities.Dimension` | `Dimensions`, `Dims`, `DerivedQuantity`, `QuantityDomain` |
| `Fuookami.Ospf.Quantities.Quantity` | `Quantity<V>`, `QuantityOperators`, `DurationExtensions` |
| `Fuookami.Ospf.Quantities.Symbol` | `SymbolQuantity`, `DimensionedSymbol`, `SymbolDimensionRegistry` |
| `Fuookami.Ospf.Quantities.Geometry` | `QuantityBox2`, `QuantityBox3`, `QuantityCuboid3`, `QuantityCylinder3`, `QuantityPlacement3` |
| `Fuookami.Ospf.Quantities.Unit` | `PhysicalUnit`, `UnitAffiliation`, `UnitDomainTag`, `IUnitSystem`, `UnitSystemBuilder`, predefined units |

## Unit affiliation and applicable-domain tags

A unit can carry two descriptive tag sets. `PhysicalUnit.Affiliations` records the unit families a unit belongs to. `PhysicalUnit.ApplicableDomains` records the fields where the unit is common.

Tags are descriptive. They do not change conversion results, unit equality, dimensions or numeric values. Unit multiplication and division combine the tags as described below.

### Tag types

| Type | Property | Built-in example |
| --- | --- | --- |
| `UnitAffiliation(string Id)` | `PhysicalUnit.Affiliations` | `UnitAffiliations.Metric` |
| `UnitDomainTag(string Id)` | `PhysicalUnit.ApplicableDomains` | `UnitDomains.Nautical` |

Both types are sealed records with a `string Id`. Both properties are `IReadOnlySet<T>` and return an empty set by default.

An empty set means nothing is recorded for that unit. It does not prove that no affiliation or domain exists.

`PhysicalUnit.Domain` is a different property. It is the value domain, `QuantityDomain.Continuous` or `QuantityDomain.Discrete`, not an applicable-domain tag.

Custom identifiers are allowed. Two tags with the same `Id` are equal, and the comparison is ordinal and case sensitive. Namespace local identifiers, such as `my-org:laboratory-standard`, to avoid collisions.

### Descriptive only

`PhysicalUnit.Equals` compares `Quantity`, `ConversionRule` and `Domain`. `QuantityUnit` is the exception: it compares `Name` and `Symbol`. Affiliations and applicable domains take no part in either comparison. Conversion uses dimension, scale and, for affine units, offset. Two units with different tags convert the same way, and two units with equal tags can still differ in scale.

### Composition rules

| Operation | Affiliations | Applicable domains |
| --- | --- | --- |
| `ScaleMultiply`, `ScaleDivide`, `Multiply(int)`, `Multiply(double)` | preserved | preserved |
| `Multiply(PhysicalUnit)`, `Divide(PhysicalUnit)` | intersection | union |
| `Pow(int)` with a positive index | preserved | preserved |
| `Pow(0)` | empty, the result is `NoneUnit.Instance` | empty |
| `Pow(int)` with a negative index, `Reciprocal()` | preserved | preserved |

The scale operations and the unit operators throw `InvalidOperationException` when an operand is affine, for example `TemperatureUnits.Celsius`. Convert affine units with `PhysicalUnit.ConvertValue` or `Quantity<V>.To` instead.

### Temperature points and temperature differences

A unit carries a role besides its conversion rule. `PhysicalUnit.IsPoint` is `true` for a measurement point and `false` for a difference. The default is `IsAffine`, so an affine unit is a point unless it overrides the property. Celsius, Fahrenheit, Kelvin and Rankine are all points: the first two are affine, and the last two are linear points that override `IsPoint`.

`unit.LinearDifferenceUnit()` removes the offset and returns a **separate** linear difference unit with `IsPoint = false`. It keeps the scale, dimension, value domain and both tag sets, and names the result `delta(original symbol)`. An already-linear difference unit is returned unchanged. `TemperatureUnits` exposes `DeltaKelvin`, `DeltaCelsius`, `DeltaFahrenheit` and `DeltaRankine`; all four are independent difference units, including the previously aliased Kelvin and Rankine entries. A difference of 1 °C equals 1 ΔK; a difference of 1 °F equals 5/9 ΔK.

A point converts only to another point, and a difference only to another difference. `Quantity<V>.To`, `PhysicalUnit.CanConvertTo`, `ConvertValue` and `PhysicalUnit.To` all reject a role mismatch, so `300 K → ΔK` and `20 Δ°C → °C` both return `Failed` or `null`. Kelvin and Rankine points convert to each other, and all four difference units convert to each other.

Quantity arithmetic follows the role rules below for `Flt64`, `FltX`, `Int64`, `UInt64`, `IntX` and `UIntX`:

| Operation | Result |
| --- | --- |
| Point − point | Difference unit in the left operand's scale, with its tags |
| Point + difference, difference + point, point − difference | Point |
| Difference + difference, difference − difference | Difference |
| Point + point, difference − point | `Failed` |

For example, 30 °C − 10 °C produces the difference 20 Δ°C, which converts to 36 Δ°F. Adding that difference to 10 °C produces 30 °C. Comparing or taking the min/max of a point and a difference also fails (`AreEqual` returns `false`, `PartialCompare`, `LessThan` and the other relational helpers return `null`, and `QuantityMinMax` returns `Failed`).

`Quantity<V>.Multiply`, `MultiplyScalar`, `Divide` and `DivideScalar` keep their infallible signatures and are not role-aware yet. A temperature point is meaningless in a product, so callers must not multiply or divide point quantities; the unit-level `IsAffine` restriction still rejects affine units, but linear points such as Kelvin and Rankine still pass it.

### Exact integer conversion and arithmetic

Integer-valued quantities never convert through floating point. `Int64`, `UInt64`, `IntX` and `UIntX` use exact `BigInteger` rationals for the unit scale and offset, so `1000 m → 1 km` succeeds while `1 m → km` fails: an integer quantity only converts when the result is exactly an integer of the same type, and it never truncates or overflows. `long.MaxValue m → nm` and `5 UInt64 − 7 UInt64` both return `Failed` instead of wrapping.

A scale whose exponent leaves the supported range, or whose factor cannot be read exactly, makes the conversion fail rather than throw. The exact path also trusts only `RtnX` parts that are integral and within 2^53−1, because the C# `RtnX` is double-backed.

The affine offsets carry an exact rational through `UnitConversionRule.Affine.ExactOffset`, so `0 °C → 32 °F` is exact for the integer family as well. `Int64` and `UInt64` mirror the floating rules for point and difference arithmetic; the arithmetic keeps the left operand's scale and never silently loses a fractional difference.

Integer comparison compares standard-unit values instead of converting into one unit, so `1 Δ°F` is correctly less than `1 Δ°C` even though 1 °F is not an integer number of degrees Celsius.

### `NoneUnit` neutrality

`NoneUnit.Instance` is the dimensionless unit, and both of its tag sets are empty. In `Multiply` and `Divide` the singleton is the neutral element for affiliations. A pair that contains `NoneUnit.Instance` keeps the other unit's affiliations. Applicable domains union as usual, so the singleton adds nothing.

Only the singleton is neutral, and the check is by reference. A dimensionless `AnonymousPhysicalUnit` or `QuantityUnit` is an ordinary unit, so it takes part in the intersection.

`Pow(0)` returns `NoneUnit.Instance`. The result carries no tags.

### Inheritance and overrides

`DerivedPhysicalUnit` copies the tags of the unit it is built on. Pass `affiliations` or `applicableDomains` to the constructor to replace a set, and pass `null` to inherit. An override replaces the set and does not merge into it.

`AnonymousPhysicalUnit` and `QuantityUnit` start with empty tags unless you pass a set.

```csharp
using System.Collections.Generic;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Quantities.Dimension;
using Fuookami.Ospf.Quantities.Unit;

bool isMetric = SIBaseUnits.Meter.Affiliations.Contains(UnitAffiliations.Metric);
bool isNautical = LengthUnits.NauticalMile.ApplicableDomains.Contains(UnitDomains.Nautical);

var customAffiliation = new UnitAffiliation("my-org:laboratory-standard");
var customDomain = new UnitDomainTag("my-org:quality-control");

PhysicalUnit surveyFoot = new AnonymousPhysicalUnit(
    quantity: Dimensions.Length,
    conversionRule: new UnitConversionRule.Linear(Scale.Invoke(0.3048)),
    name: "survey foot",
    symbol: "ft_survey",
    affiliations: new HashSet<UnitAffiliation> { UnitAffiliations.USSurvey },
    applicableDomains: new HashSet<UnitDomainTag> { UnitDomains.Surveying });
```

Built-in units show both tag sets in use. `SIBaseUnits.Bit` carries `IEC` and no other affiliation. `SIBaseUnits.Meter` carries `Metric`, `SI`, `MKS` and `MTS`. `LengthUnits.NauticalMile` carries no affiliation and four domains, `Nautical`, `Maritime`, `Navigation` and `Aviation`.

```csharp
PhysicalUnit centimeter = SIBaseUnits.Meter.ScaleMultiply(Scale.Centi);
// Affiliations: Metric, SI, MKS, MTS. Scaling preserves both tag sets.

PhysicalUnit nauticalMilePerHour = LengthUnits.NauticalMile.Divide(TimeUnits.Hour);
// Affiliations: empty, because NauticalMile has no affiliation in common with Hour.
// Applicable domains: Nautical, Maritime, Navigation, Aviation.
```

### Unit-system affiliation limits

`IUnitSystem.DerivedUnitAffiliations` limits the affiliations that a unit system keeps on units it derives itself. `null` means no limit. A set intersects the shared base-unit affiliations. An empty set clears the derived affiliations.

`GetStandardUnit` returns an entry from `StandardUnits` unchanged when one exists, so an explicitly supplied unit keeps its own tags and is never limited. A base dimension returns its configured base unit unchanged. Otherwise the system derives the unit: it intersects the base units' affiliations, unions their applicable domains, and applies `DerivedUnitAffiliations` last. The derived unit is an `AnonymousPhysicalUnit`, and the system caches it in `DerivedCache`.

`SI.Instance.StandardUnits` contains the same explicit entries as Kotlin: six base dimensions (length, mass, time, current, amount of substance and plane angle), plus area, volume, frequency, force, pressure, energy, voltage, electric charge, capacitance and resistance. For these entries, lookup returns the named built-in unit and its tags rather than an anonymous derived unit.

```csharp
IUnitSystem system = new UnitSystemBuilder("metric-only")
    .AddBaseUnit(Dims.L, SIBaseUnits.Meter)
    .AddBaseUnit(Dims.M, SIBaseUnits.Kilogram)
    .AddBaseUnit(Dims.T, SIBaseUnits.Second)
    .WithDerivedUnitAffiliations(new HashSet<UnitAffiliation> { UnitAffiliations.Metric })
    .Build();
```

`WithDerivedUnitAffiliations` takes the same three states. `null` removes the limit, and an empty set clears the derived affiliations.

Predefined systems set the limit explicitly.

| System | `DerivedUnitAffiliations` |
| --- | --- |
| `SI.Instance` | `Metric`, `SI` |
| `MKS.Instance` | `Metric`, `SI`, `MKS` |
| `CGS.Instance` | `Metric`, `CGS` |

The CGS limit matters for derived units, not for conversions. `LengthUnits.Centimeter` and `MassUnits.Gram` carry `Metric`, `SI` and `CGS`, and `SIBaseUnits.Second` carries `Metric`, `SI`, `MKS`, `CGS` and `MTS`. A force unit that the CGS system derives from those three shares `Metric`, `SI` and `CGS`, and the limit reduces the result to `Metric` and `CGS`. The unit never gets an `SI` label from the SI prefix on centimeter and gram.

### Kotlin and C# unit definitions

Both implementations use `Horsepower` for mechanical horsepower (745.69987158 W, `hp`) and `MetricHorsepower` for metric horsepower (735.49875 W, `PS`). `UKHorsepower` is an equivalent entry for mechanical horsepower. The previous Kotlin values of 735 W and 550 W have been corrected; callers relying on those values must account for the change. Mach uses `Ma` and the existing reference speed of 340.3 m/s. Temperature symbols are `°C`, `°F` and `°R` in both implementations.

### Built-in registries

`UnitAffiliations` holds 27 affiliations.

| `UnitAffiliations` | `Id` | `UnitAffiliations` | `Id` |
| --- | --- | --- | --- |
| `Metric` | `metric` | `SI` | `si` |
| `IEC` | `iec` | `MKS` | `mks` |
| `MKSA` | `mksa` | `CGS` | `cgs` |
| `MTS` | `mts` | `FPS` | `fps` |
| `TechnicalMetric` | `technical-metric` | `GravitationalMetric` | `gravitational-metric` |
| `Imperial` | `imperial` | `USCustomary` | `us-customary` |
| `USSurvey` | `us-survey` | `Avoirdupois` | `avoirdupois` |
| `Troy` | `troy` | `SICompatible` | `si-compatible` |
| `Natural` | `natural` | `Atomic` | `atomic` |
| `Planck` | `planck` | `Stoney` | `stoney` |
| `Hartree` | `hartree` | `Rydberg` | `rydberg` |
| `Gaussian` | `gaussian` | `CGSElectrostatic` | `cgs-electrostatic` |
| `CGSElectromagnetic` | `cgs-electromagnetic` | `HeavisideLorentz` | `heaviside-lorentz` |
| `Traditional` | `traditional` | | |

`UnitDomains` holds 45 domains.

| `UnitDomains` | `Id` | `UnitDomains` | `Id` |
| --- | --- | --- | --- |
| `Nautical` | `nautical` | `Maritime` | `maritime` |
| `Navigation` | `navigation` | `Aviation` | `aviation` |
| `Surveying` | `surveying` | `Geodesy` | `geodesy` |
| `Cartography` | `cartography` | `Astronomy` | `astronomy` |
| `Astrophysics` | `astrophysics` | `Spaceflight` | `spaceflight` |
| `Jewelry` | `jewelry` | `Cooking` | `cooking` |
| `FoodIndustry` | `food-industry` | `Nutrition` | `nutrition` |
| `Agriculture` | `agriculture` | `Commerce` | `commerce` |
| `InformationTechnology` | `information-technology` | `Telecommunications` | `telecommunications` |
| `ElectricalEngineering` | `electrical-engineering` | `MechanicalEngineering` | `mechanical-engineering` |
| `CivilEngineering` | `civil-engineering` | `Construction` | `construction` |
| `Manufacturing` | `manufacturing` | `Mining` | `mining` |
| `Transportation` | `transportation` | `Automotive` | `automotive` |
| `Chemistry` | `chemistry` | `Medicine` | `medicine` |
| `Pharmacology` | `pharmacology` | `Meteorology` | `meteorology` |
| `Hydrology` | `hydrology` | `Geophysics` | `geophysics` |
| `Physics` | `physics` | `Laboratory` | `laboratory` |
| `Optics` | `optics` | `Photometry` | `photometry` |
| `Acoustics` | `acoustics` | `Energy` | `energy` |
| `Thermodynamics` | `thermodynamics` | `Textile` | `textile` |
| `Printing` | `printing` | `Sports` | `sports` |
| `Photography` | `photography` | `Computing` | `computing` |
| `Historical` | `historical` | | |

`SICompatible` covers non-SI units accepted for use with SI and their combinations. It does not mark an SI unit. A decimal prefix, or the ability to convert to an SI unit, does not establish SI membership either. Information units carry `IEC` even though this package selects `SIBaseUnits.Bit` as the standard information unit.

## Verification

```bash
dotnet test tests/Quantities.Tests/Quantities.Tests.csproj -c Release
```

The existing tests in `tests/Quantities.Tests` cover dimension checks and unit conversion. The command above runs them; this migration was verified by compilation without executing tests.
