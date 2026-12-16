#nullable enable

using System.Collections.Generic;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Math.Algebra.Number;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;
/// <summary>
/// 温度单位 / Temperature units.
/// </summary>
public static class TemperatureUnits {
    private static readonly FltX FahrenheitLinearScaleValue = new FltX(5) / new FltX(9);
    private static readonly Scale FahrenheitLinearScale = Scale.Invoke(new RtnX(5, 9));
    private static readonly FltX FahrenheitAffineOffset = new FltX(273.15) - new FltX(32) * FahrenheitLinearScaleValue;

    /// <summary>开尔文 / Kelvin (SI base unit).</summary>
    public static readonly PhysicalUnit Kelvin = SIBaseUnits.Kelvin;

    /// <summary>摄氏度 / Celsius (affine: standard = value * 1 + 273.15).</summary>
    public static readonly PhysicalUnit Celsius = new CelsiusUnit();

    /// <summary>华氏度 / Fahrenheit (affine: standard = value * 5/9 + 255.3722...).</summary>
    public static readonly PhysicalUnit Fahrenheit = new FahrenheitUnit();

    /// <summary>兰氏度 / Rankine (linear: standard = value * 5/9).</summary>
    public static readonly PhysicalUnit Rankine = new RankineUnit();

    /// <summary>
    /// 开尔文温差 / Kelvin temperature difference; a separate non-point linear unit.
    /// 区别于表示温度点的开尔文单位。 / Distinct from Kelvin as an absolute temperature point.
    /// </summary>
    public static readonly PhysicalUnit DeltaKelvin = Kelvin.LinearDifferenceUnit();

    /// <summary>摄氏度温差 / Celsius temperature difference, symbol delta(°C).</summary>
    public static readonly PhysicalUnit DeltaCelsius = Celsius.LinearDifferenceUnit();

    /// <summary>华氏度温差 / Fahrenheit temperature difference, symbol delta(°F).</summary>
    public static readonly PhysicalUnit DeltaFahrenheit = Fahrenheit.LinearDifferenceUnit();

    /// <summary>
    /// 兰氏度温差 / Rankine temperature difference; a separate non-point linear unit.
    /// 区别于表示温度点的兰氏度单位。 / Distinct from Rankine as an absolute temperature point.
    /// </summary>
    public static readonly PhysicalUnit DeltaRankine = Rankine.LinearDifferenceUnit();

    private sealed class CelsiusUnit : PhysicalUnit {
        public override string Name => "celsius";
        public override string Symbol => "°C";
        public override DerivedQuantity Quantity => Dimensions.Temperature;
        public override IReadOnlySet<UnitAffiliation> Affiliations => UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.SI);
        public override UnitConversionRule ConversionRule => new UnitConversionRule.Affine(
            Scale.Invoke(1),
            new FltX(273.15),
            exactOffset: new RtnX(5463, 20));
    }

    private sealed class FahrenheitUnit : PhysicalUnit {
        public override string Name => "fahrenheit";
        public override string Symbol => "°F";
        public override DerivedQuantity Quantity => Dimensions.Temperature;
        public override IReadOnlySet<UnitAffiliation> Affiliations => UnitTagSets.Create(UnitAffiliations.Imperial, UnitAffiliations.USCustomary);
        public override UnitConversionRule ConversionRule => new UnitConversionRule.Affine(
            FahrenheitLinearScale,
            FahrenheitAffineOffset,
            exactOffset: new RtnX(45967, 180));
    }

    private sealed class RankineUnit : PhysicalUnit {
        public override string Name => "rankine";
        public override string Symbol => "°R";
        public override DerivedQuantity Quantity => Dimensions.Temperature;
        public override bool IsPoint => true;
        public override IReadOnlySet<UnitAffiliation> Affiliations => UnitTagSets.Create(UnitAffiliations.Imperial, UnitAffiliations.USCustomary);
        public override UnitConversionRule ConversionRule => new UnitConversionRule.Linear(FahrenheitLinearScale);
    }
}
