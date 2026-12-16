#nullable enable

using Fuookami.Ospf.Math;
using Fuookami.Ospf.Math.Algebra.Number;
using Fuookami.Ospf.Quantities.Quantity;
using Fuookami.Ospf.Quantities.Unit;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;
using Xunit;
using Int64 = Fuookami.Ospf.Math.Algebra.Number.Int64;
using UInt64 = Fuookami.Ospf.Math.Algebra.Number.UInt64;

namespace Fuookami.Ospf.Quantities.Tests;

/// <summary>
/// 温度点与温差的角色、仿射运算与整数精确换算回归 / Point-vs-difference roles, point arithmetic and exact integer conversion.
/// </summary>
/// <remarks>
/// 这些判据钉住三件事：
/// **1. 温度点是独立于 `IsAffine` 的角色**：Kelvin/Rankine 是线性单位但仍是点，DeltaK/DeltaR 是独立的差值单位；
/// **2. 点与差值不能互转、不能互相比较**，加减按点/差规则组合；
/// **3. 整数换算只接受恰好可表示的整数结果**，不截断、不溢出。
///
/// These criteria pin three things:
/// **1. A temperature point is a role of its own, separate from `IsAffine`**: Kelvin/Rankine are linear units but
/// still points, and DeltaK/DeltaR are separate difference units;
/// **2. a point and a difference can be neither converted nor compared across roles**, and arithmetic follows the
/// point/difference rules;
/// **3. integer conversion accepts only exactly representable integer results**, never truncating or overflowing.
/// </remarks>
public class TemperaturePointDeltaTest {
    // ---- 角色 / Roles ----

    /// <summary>**四支温度点都是点，四个 delta 都不是点** / All four temperature points are points and no delta is one.</summary>
    [Fact]
    public void TemperaturePoints_ShouldBePointsAndDeltasShouldNot() {
        Assert.True(TemperatureUnits.Celsius.IsPoint, "Celsius is affine and therefore a point");
        Assert.True(TemperatureUnits.Fahrenheit.IsPoint, "Fahrenheit is affine and therefore a point");
        Assert.True(TemperatureUnits.Kelvin.IsPoint, "Kelvin is linear but still an absolute temperature point");
        Assert.True(TemperatureUnits.Rankine.IsPoint, "Rankine is linear but still an absolute temperature point");

        Assert.False(TemperatureUnits.DeltaKelvin.IsPoint, "DeltaKelvin is a difference, not a point");
        Assert.False(TemperatureUnits.DeltaCelsius.IsPoint, "DeltaCelsius is a difference, not a point");
        Assert.False(TemperatureUnits.DeltaFahrenheit.IsPoint, "DeltaFahrenheit is a difference, not a point");
        Assert.False(TemperatureUnits.DeltaRankine.IsPoint, "DeltaRankine is a difference, not a point");
    }

    /// <summary>**Kelvin/Rankine 的差值单位不是源单位本身** / The Kelvin and Rankine difference units are not the source units.</summary>
    [Fact]
    public void LinearPointDifferenceUnits_ShouldBeDistinctObjects() {
        Assert.False(
            ReferenceEquals(TemperatureUnits.Kelvin, TemperatureUnits.DeltaKelvin),
            "a Kelvin point and a Kelvin difference must be different unit objects");
        Assert.False(
            ReferenceEquals(TemperatureUnits.Rankine, TemperatureUnits.DeltaRankine),
            "a Rankine point and a Rankine difference must be different unit objects");
    }

    // ---- 转换 / Conversion ----

    /// <summary>**点与点可互转，差值与差值也可互转** / Points convert to points and differences to differences.</summary>
    [Fact]
    public void SameRoleUnits_ShouldConvert() {
        var kelvinPoint = new Quantity<Flt64>(new Flt64(300.0), TemperatureUnits.Kelvin);
        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> rankinePoint = kelvinPoint.To(TemperatureUnits.Rankine);
        Assert.True(rankinePoint.IsOk, "Kelvin and Rankine are both temperature points");
        Assert.True(System.Math.Abs(rankinePoint.Value.Value.ToDouble() - 540.0) < 1e-9, "300 K is 540 °R");

        var deltaCelsius = new Quantity<Flt64>(new Flt64(1.0), TemperatureUnits.DeltaCelsius);
        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> deltaFahrenheit = deltaCelsius.To(TemperatureUnits.DeltaFahrenheit);
        Assert.True(deltaFahrenheit.IsOk, "Δ°C and Δ°F are both differences");
        Assert.True(System.Math.Abs(deltaFahrenheit.Value.Value.ToDouble() - 1.8) < 1e-9, "1 Δ°C is 1.8 Δ°F");

        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> deltaKelvin = deltaCelsius.To(TemperatureUnits.DeltaKelvin);
        Assert.True(deltaKelvin.IsOk, "Δ°C and ΔK are both differences");
        Assert.True(System.Math.Abs(deltaKelvin.Value.Value.ToDouble() - 1.0) < 1e-12, "1 Δ°C is 1 ΔK");
    }

    /// <summary>**点与差值不能互转** / A point and a difference never convert into each other.</summary>
    [Fact]
    public void PointAndDifference_ShouldNotConvertAcrossRoles() {
        var kelvinPoint = new Quantity<Flt64>(new Flt64(300.0), TemperatureUnits.Kelvin);
        Assert.True(
            kelvinPoint.To(TemperatureUnits.DeltaKelvin).IsFailed,
            "an absolute Kelvin value is not a Kelvin interval");

        var deltaCelsius = new Quantity<Flt64>(new Flt64(20.0), TemperatureUnits.DeltaCelsius);
        Assert.True(
            deltaCelsius.To(TemperatureUnits.Celsius).IsFailed,
            "a temperature difference is not an absolute Celsius value");

        Assert.False(TemperatureUnits.Kelvin.CanConvertTo(TemperatureUnits.DeltaKelvin));
        Assert.False(TemperatureUnits.DeltaCelsius.CanConvertTo(TemperatureUnits.Celsius));
    }

    // ---- 加减 / Addition and subtraction ----

    /// <summary>**点 − 点得到左侧比例下的温差** / Point - point yields the difference in the left operand's scale.</summary>
    [Fact]
    public void PointMinusPoint_ShouldYieldLeftScaleDifference() {
        var celsius30 = new Quantity<Flt64>(new Flt64(30.0), TemperatureUnits.Celsius);
        var celsius10 = new Quantity<Flt64>(new Flt64(10.0), TemperatureUnits.Celsius);
        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> difference = celsius30.Subtract(celsius10);
        Assert.True(difference.IsOk);
        Assert.False(difference.Value.Unit.IsPoint, "the result of a point difference is a difference unit");
        Assert.True(
            difference.Value.Unit.Symbol == "delta(°C)",
            "the difference keeps the left scale and is symbolised as delta(°C)");
        Assert.True(System.Math.Abs(difference.Value.Value.ToDouble() - 20.0) < 1e-12);

        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> converted = difference.Value.To(TemperatureUnits.DeltaFahrenheit);
        Assert.True(converted.IsOk);
        Assert.True(System.Math.Abs(converted.Value.Value.ToDouble() - 36.0) < 1e-9, "20 Δ°C is 36 Δ°F");
    }

    /// <summary>**点 ± 温差与温差 + 点都得到点** / Point ± difference and difference + point all yield a point.</summary>
    [Fact]
    public void PointPlusDifference_ShouldYieldPoint() {
        var celsius10 = new Quantity<Flt64>(new Flt64(10.0), TemperatureUnits.Celsius);
        var deltaCelsius = new Quantity<Flt64>(new Flt64(20.0), TemperatureUnits.DeltaCelsius);

        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> sum = celsius10.Add(deltaCelsius);
        Assert.True(sum.IsOk);
        Assert.True(sum.Value.Unit.IsPoint);
        Assert.Equal(TemperatureUnits.Celsius, sum.Value.Unit);
        Assert.True(System.Math.Abs(sum.Value.Value.ToDouble() - 30.0) < 1e-12);

        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> reversed = deltaCelsius.Add(celsius10);
        Assert.True(reversed.IsOk);
        Assert.True(reversed.Value.Unit.IsPoint);
        Assert.True(System.Math.Abs(reversed.Value.Value.ToDouble() - 30.0) < 1e-12);

        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> removed = celsius10.Subtract(deltaCelsius);
        Assert.True(removed.IsOk);
        Assert.True(removed.Value.Unit.IsPoint);
        Assert.True(System.Math.Abs(removed.Value.Value.ToDouble() + 10.0) < 1e-12);
    }

    /// <summary>**点 + 点、温差 − 点失败；温差 + 温差仍是温差** / Point + point and difference - point fail; difference + difference stays a difference.</summary>
    [Fact]
    public void InvalidPointArithmetic_ShouldFail() {
        var celsius0 = new Quantity<Flt64>(new Flt64(0.0), TemperatureUnits.Celsius);
        var kelvin300 = new Quantity<Flt64>(new Flt64(300.0), TemperatureUnits.Kelvin);
        Assert.True(celsius0.Add(kelvin300).IsFailed, "adding two temperature points has no physical meaning");

        var deltaCelsius = new Quantity<Flt64>(new Flt64(5.0), TemperatureUnits.DeltaCelsius);
        Assert.True(deltaCelsius.Subtract(celsius0).IsFailed, "a difference cannot subtract a point");

        var deltaKelvin = new Quantity<Flt64>(new Flt64(3.0), TemperatureUnits.DeltaKelvin);
        Result<Quantity<Flt64>, ErrorCode, Error<ErrorCode>> deltaSum = deltaCelsius.Add(deltaKelvin);
        Assert.True(deltaSum.IsOk);
        Assert.False(deltaSum.Value.Unit.IsPoint);
        Assert.True(System.Math.Abs(deltaSum.Value.Value.ToDouble() - 8.0) < 1e-12);
    }

    // ---- 比较 / Comparison ----

    /// <summary>**点与差值不能互相比较** / A point and a difference never compare across roles.</summary>
    [Fact]
    public void PointAndDifference_ShouldNotCompare() {
        var celsiusPoint = new Quantity<Flt64>(new Flt64(20.0), TemperatureUnits.Celsius);
        var deltaCelsius = new Quantity<Flt64>(new Flt64(20.0), TemperatureUnits.DeltaCelsius);

        Assert.False(celsiusPoint.AreEqual(deltaCelsius));
        Assert.Null(celsiusPoint.PartialCompare(deltaCelsius));
        Assert.Null(celsiusPoint.LessThan(deltaCelsius));

        Assert.True(QuantityMinMax.Min(celsiusPoint, deltaCelsius).IsFailed);
        Assert.True(QuantityMinMax.Max(celsiusPoint, deltaCelsius).IsFailed);
    }

    /// <summary>**线性点仍可比较；不同温标的差也可比较** / Linear points still compare, and differences across scales compare too.</summary>
    [Fact]
    public void SameRoleQuantities_ShouldStillCompare() {
        var kelvin300 = new Quantity<Flt64>(new Flt64(300.0), TemperatureUnits.Kelvin);
        var rankine540 = new Quantity<Flt64>(new Flt64(540.0), TemperatureUnits.Rankine);
        Assert.True(kelvin300.AreEqual(rankine540), "300 K equals 540 °R");

        var deltaFahrenheit1 = new Quantity<Flt64>(new Flt64(1.0), TemperatureUnits.DeltaFahrenheit);
        var deltaCelsius1 = new Quantity<Flt64>(new Flt64(1.0), TemperatureUnits.DeltaCelsius);
        Assert.True(deltaFahrenheit1.LessThan(deltaCelsius1), "1 Δ°F is 5/9 Δ°C");
    }

    // ---- 整数精确换算 / Exact integer conversion ----

    /// <summary>**整数换算精确：只有整除才成功** / Integer conversion is exact and only succeeds on exact results.</summary>
    [Fact]
    public void IntegerConversion_ShouldRequireExactRepresentableResult() {
        var metres = new Quantity<Int64>(new Int64(1000), SIBaseUnits.Meter);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> kilometres = metres.To(LengthUnits.Kilometer);
        Assert.True(kilometres.IsOk);
        Assert.Equal(new Int64(1), kilometres.Value.Value);

        var oneMetre = new Quantity<Int64>(new Int64(1), SIBaseUnits.Meter);
        Assert.True(
            oneMetre.To(LengthUnits.Kilometer).IsFailed,
            "0.001 km is not an integer, and an integer quantity must not silently truncate");
    }

    /// <summary>**整数换算不溢出：越界或负数返回失败** / Integer conversion never overflows: out of range or negative fails.</summary>
    [Fact]
    public void IntegerConversion_ShouldRejectOverflowAndNegativeUnsigned() {
        var huge = new Quantity<Int64>(new Int64(long.MaxValue), SIBaseUnits.Meter);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> nanometres = huge.To(
            SIBaseUnits.Meter.ScaleMultiply(Scale.Nano));
        Assert.True(
            nanometres.IsFailed,
            "long.MaxValue metres is long.MaxValue * 1e9 nanometres, which overflows Int64");

        var unsignedSmall = new Quantity<UInt64>(new UInt64(5UL), SIBaseUnits.Second);
        var unsignedLarge = new Quantity<UInt64>(new UInt64(7UL), SIBaseUnits.Second);
        Assert.True(
            unsignedSmall.Subtract(unsignedLarge).IsFailed,
            "UInt64 has no negatives, so the difference must fail instead of wrapping");
    }

    /// <summary>**整数点遵循同样的点/差规则** / Integer points follow the same point/difference rules.</summary>
    [Fact]
    public void IntegerPoints_ShouldFollowPointRules() {
        var kelvin300 = new Quantity<Int64>(new Int64(300), TemperatureUnits.Kelvin);
        var kelvin100 = new Quantity<Int64>(new Int64(100), TemperatureUnits.Kelvin);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> difference = kelvin300.Subtract(kelvin100);
        Assert.True(difference.IsOk);
        Assert.False(difference.Value.Unit.IsPoint);
        Assert.Equal(new Int64(200), difference.Value.Value);

        Assert.True(
            kelvin300.To(TemperatureUnits.DeltaKelvin).IsFailed,
            "an integer Kelvin point is not a Kelvin difference");

        var celsius100 = new Quantity<Int64>(new Int64(100), TemperatureUnits.Celsius);
        var celsius0 = new Quantity<Int64>(new Int64(0), TemperatureUnits.Celsius);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> celsiusDifference = celsius100.Subtract(celsius0);
        Assert.True(celsiusDifference.IsOk, "100 °C - 0 °C is exactly 100 Δ°C");
        Assert.False(celsiusDifference.Value.Unit.IsPoint);
        Assert.Equal(new Int64(100), celsiusDifference.Value.Value);
    }

    /// <summary>**整数差值按标准值精确比较，不必先换算成整数** / Integer differences compare by exact standard value, without an integer conversion.</summary>
    [Fact]
    public void IntegerDifferenceComparison_ShouldUseExactStandardValue() {
        var oneDeltaFahrenheit = new Quantity<Int64>(new Int64(1), TemperatureUnits.DeltaFahrenheit);
        var oneDeltaCelsius = new Quantity<Int64>(new Int64(1), TemperatureUnits.DeltaCelsius);

        Assert.True(
            oneDeltaFahrenheit.LessThan(oneDeltaCelsius),
            "1 Δ°F is 5/9 Δ°C, which is smaller than 1 Δ°C");
        Assert.False(oneDeltaFahrenheit.AreEqual(oneDeltaCelsius));

        var oneDeltaFahrenheitX = new Quantity<IntX>(new IntX(1), TemperatureUnits.DeltaFahrenheit);
        var oneDeltaCelsiusX = new Quantity<IntX>(new IntX(1), TemperatureUnits.DeltaCelsius);
        Assert.True(oneDeltaFahrenheitX.LessThan(oneDeltaCelsiusX));
    }

    /// <summary>**整数仿射换算走精确偏移量** / Integer affine conversion uses the exact offset.</summary>
    /// <remarks>
    /// **`0 °C → 32 °F` 与 `212 °F → 100 °C` 只在偏移量精确时才成立**：C# 的 `FltX` 华氏偏移是有限小数近似，
    /// 走浮点中转会得到 31.999…，整数结果就判成失败。
    ///
    /// **`0 °C → 32 °F` and `212 °F → 100 °C` only hold when the offset is exact**: the C# `FltX` Fahrenheit offset
    /// is a finite-decimal approximation, so a floating round trip yields 31.999… and the integer result fails.
    /// </remarks>
    [Fact]
    public void IntegerAffineConversion_ShouldUseExactOffset() {
        var celsius100 = new Quantity<Int64>(new Int64(100), TemperatureUnits.Celsius);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> fahrenheit = celsius100.To(TemperatureUnits.Fahrenheit);
        Assert.True(fahrenheit.IsOk, "100 °C is exactly 212 °F");
        Assert.Equal(new Int64(212), fahrenheit.Value.Value);

        var fahrenheit32 = new Quantity<Int64>(new Int64(32), TemperatureUnits.Fahrenheit);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> celsius = fahrenheit32.To(TemperatureUnits.Celsius);
        Assert.True(celsius.IsOk, "32 °F is exactly 0 °C");
        Assert.Equal(new Int64(0), celsius.Value.Value);
    }

    /// <summary>**整数点跨 °C/°F 相减得到左侧温差** / Integer point subtraction across °C and °F yields the left difference.</summary>
    [Fact]
    public void IntegerPointSubtractionAcrossScales_ShouldYieldLeftDifference() {
        var celsius100 = new Quantity<Int64>(new Int64(100), TemperatureUnits.Celsius);
        var fahrenheit32 = new Quantity<Int64>(new Int64(32), TemperatureUnits.Fahrenheit);
        Result<Quantity<Int64>, ErrorCode, Error<ErrorCode>> difference = celsius100.Subtract(fahrenheit32);
        Assert.True(difference.IsOk, "100 °C is 373.15 K and 32 °F is 273.15 K, a difference of exactly 100 K");
        Assert.False(difference.Value.Unit.IsPoint);
        Assert.True(difference.Value.Unit.Symbol == "delta(°C)", "the difference keeps the left operand's scale");
        Assert.Equal(new Int64(100), difference.Value.Value);
    }
}
