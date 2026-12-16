#nullable enable

using System;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Math.Algebra.Concept;
using Fuookami.Ospf.Math.Algebra.Number;
using Fuookami.Ospf.Quantities.Dimension;
using Fuookami.Ospf.Quantities.Unit;
using Int64 = Fuookami.Ospf.Math.Algebra.Number.Int64;
using UInt64 = Fuookami.Ospf.Math.Algebra.Number.UInt64;

namespace Fuookami.Ospf.Quantities.Quantity;
/// <summary>
/// 量纲不匹配异常 / Dimension mismatch exception.
/// Used as Error payload; not thrown from arithmetic path.
/// </summary>
public sealed class DimensionMismatchException : Exception {
    public DerivedQuantity Expected { get; }
    public DerivedQuantity Actual { get; }

    public DimensionMismatchException(DerivedQuantity expected, DerivedQuantity actual)
        : base($"Dimension mismatch: expected {expected.DimensionSymbol()}, got {actual.DimensionSymbol()}.") {
        Expected = expected;
        Actual = actual;
    }
}

/// <summary>
/// 单位转换异常 / Unit conversion exception.
/// </summary>
public sealed class UnitConversionException : Exception {
    public UnitConversionException(string message) : base(message) { }
}

/// <summary>
/// 物理量 / A physical quantity (value + unit).
/// data class -> record. Arithmetic returns Failed on dimension mismatch, never throws.
/// 点量与温差量的角色必须一致才能换算或比较；加减按点/差规则组合。
/// Point and difference quantities can only be converted or compared when their roles agree;
/// addition and subtraction follow the point/difference rules.
/// </summary>
public sealed record Quantity<V>(V Value, PhysicalUnit Unit) {
    /// <summary>
    /// 转换到目标单位 / Convert to target unit.
    /// 量纲或点/温差角色不匹配 -> Failed；整数类型只在结果恰为可表示整数时成功。
    /// Dimension or point/difference role mismatch -> Failed; integer types succeed only when the result is
    /// exactly a representable integer.
    /// </summary>
    /// <param name="target">目标单位 / Target unit.</param>
    /// <returns>转换结果或失败信息 / Converted quantity or failure.</returns>
    public Result<Quantity<V>, ErrorCode, Error<ErrorCode>> To(PhysicalUnit target) {
        if (!Unit.Quantity.Equals(target.Quantity) || Unit.IsPoint != target.IsPoint) {
            return QuantityOperators.Failure<V>(
                "量纲或温度点/温差角色不匹配。 / Dimension or point/difference role mismatch.");
        }

        if (Unit.Equals(target)) {
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(this with { Unit = target });
        }

        if (Value is Flt64 f64) {
            return QuantityOperators.ConvertFloat<V>(f64.ToFltX(), Unit, target);
        }

        if (Value is FltX fx) {
            return QuantityOperators.ConvertFloat<V>(fx, Unit, target);
        }

        if (ExactQuantityMath.TryConvertInteger(value: Value, source: Unit, target: target, out object? converted)) {
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)converted!, target));
        }

        return QuantityOperators.Failure<V>(
            "整数结果不是精确整数或超出表示范围。 / The integer result is not exact or exceeds the representable range.");
    }

    /// <summary>别名 / Alias for To.</summary>
    /// <param name="target">目标单位 / Target unit.</param>
    /// <returns>转换结果或失败信息 / Converted quantity or failure.</returns>
    public Result<Quantity<V>, ErrorCode, Error<ErrorCode>> ConvertTo(PhysicalUnit target) => To(target);
}

/// <summary>
/// Quantity 运算扩展 / Quantity operator extensions.
/// 所有失败路径返回 Failed，不抛异常。 / Every failure path returns Failed and never throws.
/// </summary>
public static class QuantityOperators {
    /// <summary>创建物理量 / Create a quantity.</summary>
    /// <param name="unit">物理单位 / Physical unit.</param>
    /// <param name="value">物理量值 / Quantity value.</param>
    /// <returns>包含给定值和单位的物理量 / Quantity containing the given value and unit.</returns>
    public static Quantity<V> Of<V>(this PhysicalUnit unit, V value) => new(value, unit);

    /// <summary>
    /// 加法 / Addition; dimension mismatch -> Failed.
    /// 点 + 点失败；点 + 温差、温差 + 点得到点；温差 + 温差得到温差。
    /// Point + point fails; point + difference and difference + point yield a point; difference + difference yields a difference.
    /// </summary>
    /// <param name="lhs">左侧物理量 / Left quantity.</param>
    /// <param name="rhs">右侧物理量 / Right quantity.</param>
    /// <returns>相加结果或失败信息 / Sum or failure.</returns>
    public static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> Add<V>(this Quantity<V> lhs, Quantity<V> rhs) {
        if (!lhs.Unit.Quantity.Equals(rhs.Unit.Quantity)) {
            return new Failed<Quantity<V>, ErrorCode, Error<ErrorCode>>(
                new Err<ErrorCode>(ErrorCode.IllegalArgument, new DimensionMismatchException(lhs.Unit.Quantity, rhs.Unit.Quantity).Message));
        }

        if (lhs.Unit.IsPoint || rhs.Unit.IsPoint) {
            return AddPointAware(lhs, rhs);
        }

        Result<Quantity<V>, ErrorCode, Error<ErrorCode>> converted = rhs.To(lhs.Unit);
        if (converted.IsFailed) {
            return converted;
        }

        return AddValues(lhs, converted.Value);
    }

    /// <summary>
    /// 减法 / Subtraction; dimension mismatch -> Failed.
    /// 点 − 点得到左侧比例下的温差；点 − 温差得到点；温差 − 点失败；温差 − 温差得到温差。
    /// Point - point yields the left operand's difference unit; point - difference yields a point;
    /// difference - point fails; difference - difference yields a difference.
    /// </summary>
    /// <param name="lhs">左侧物理量 / Left quantity.</param>
    /// <param name="rhs">右侧物理量 / Right quantity.</param>
    /// <returns>相减结果或失败信息 / Difference or failure.</returns>
    public static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> Subtract<V>(this Quantity<V> lhs, Quantity<V> rhs) {
        if (!lhs.Unit.Quantity.Equals(rhs.Unit.Quantity)) {
            return new Failed<Quantity<V>, ErrorCode, Error<ErrorCode>>(
                new Err<ErrorCode>(ErrorCode.IllegalArgument, new DimensionMismatchException(lhs.Unit.Quantity, rhs.Unit.Quantity).Message));
        }

        if (lhs.Unit.IsPoint || rhs.Unit.IsPoint) {
            return SubtractPointAware(lhs, rhs);
        }

        Result<Quantity<V>, ErrorCode, Error<ErrorCode>> converted = rhs.To(lhs.Unit);
        if (converted.IsFailed) {
            return converted;
        }

        return SubtractValues(lhs, converted.Value);
    }

    /// <summary>乘法（物理量之间）/ Multiplication between quantities.</summary>
    /// <param name="lhs">左侧物理量 / Left quantity.</param>
    /// <param name="rhs">右侧物理量 / Right quantity.</param>
    /// <returns>乘积及其组合单位 / Product with the composed unit.</returns>
    public static Quantity<V> Multiply<V>(this Quantity<V> lhs, Quantity<V> rhs)
        where V : struct, IRealNumber<V>, INumberField<V> => new Quantity<V>(lhs.Value.Times(rhs.Value), lhs.Unit.Multiply(rhs.Unit));

    /// <summary>乘以标量 / Multiply by scalar.</summary>
    /// <param name="lhs">物理量 / Quantity.</param>
    /// <param name="scalar">标量 / Scalar.</param>
    /// <returns>保留单位的乘积 / Product with the original unit.</returns>
    public static Quantity<V> MultiplyScalar<V>(this Quantity<V> lhs, V scalar)
        where V : struct, IRealNumber<V>, INumberField<V> => new Quantity<V>(lhs.Value.Times(scalar), lhs.Unit);

    /// <summary>除法（物理量之间）/ Division between quantities.</summary>
    /// <param name="lhs">被除数 / Dividend quantity.</param>
    /// <param name="rhs">除数 / Divisor quantity.</param>
    /// <returns>商及其组合单位 / Quotient with the composed unit.</returns>
    public static Quantity<V> Divide<V>(this Quantity<V> lhs, Quantity<V> rhs)
        where V : struct, IRealNumber<V>, INumberField<V> => new Quantity<V>(lhs.Value.Div(rhs.Value), lhs.Unit.Divide(rhs.Unit));

    /// <summary>除以标量 / Divide by scalar.</summary>
    /// <param name="lhs">物理量 / Quantity.</param>
    /// <param name="scalar">标量 / Scalar.</param>
    /// <returns>保留单位的商 / Quotient with the original unit.</returns>
    public static Quantity<V> DivideScalar<V>(this Quantity<V> lhs, V scalar)
        where V : struct, IRealNumber<V>, INumberField<V> => new Quantity<V>(lhs.Value.Div(scalar), lhs.Unit);

    /// <summary>构造失败结果 / Build a failed result.</summary>
    internal static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> Failure<V>(string message) {
        return new Failed<Quantity<V>, ErrorCode, Error<ErrorCode>>(
            new Err<ErrorCode>(ErrorCode.IllegalArgument, message));
    }

    /// <summary>浮点换算 / Floating-point conversion.</summary>
    internal static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> ConvertFloat<V>(FltX value, PhysicalUnit source, PhysicalUnit target) {
        try {
            FltX? converted = source.ConvertValue(value, target);
            if (converted is not FltX resolved) {
                return Failure<V>("单位换算失败。 / Unit conversion failed.");
            }

            if (typeof(V) == typeof(Flt64)) {
                return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(
                    new Quantity<V>((V)(object)resolved.ToFlt64(), target));
            }

            if (typeof(V) == typeof(FltX)) {
                return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(
                    new Quantity<V>((V)(object)resolved, target));
            }

            return Failure<V>("不支持的浮点数值类型。 / Unsupported floating value type.");
        }
        catch (Exception) {
            return Failure<V>("数值换算超出表示范围。 / The converted value exceeds the representable range.");
        }
    }

    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> AddValues<V>(Quantity<V> lhs, Quantity<V> rhs) {
        if (lhs.Value is Flt64 f64lhs && rhs.Value is Flt64 f64rhs) {
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)(object)(f64lhs + f64rhs), lhs.Unit));
        }

        if (lhs.Value is FltX fxlhs && rhs.Value is FltX fxrhs) {
            try {
                return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)(object)fxlhs.Plus(fxrhs), lhs.Unit));
            }
            catch (Exception) {
                return Failure<V>("数值加法超出表示范围。 / Addition exceeded the numeric range.");
            }
        }

        if (ExactQuantityMath.TryIntegerSum(lhs: lhs.Value, rhs: rhs.Value, subtract: false, result: out object? integerSum)) {
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)integerSum!, lhs.Unit));
        }

        return Failure<V>("不支持的数值类型或不精确的整数运算。 / Unsupported value type or inexact integer arithmetic.");
    }

    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> SubtractValues<V>(Quantity<V> lhs, Quantity<V> rhs) {
        if (lhs.Value is Flt64 f64lhs && rhs.Value is Flt64 f64rhs) {
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)(object)(f64lhs - f64rhs), lhs.Unit));
        }

        if (lhs.Value is FltX fxlhs && rhs.Value is FltX fxrhs) {
            try {
                return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)(object)fxlhs.Minus(fxrhs), lhs.Unit));
            }
            catch (Exception) {
                return Failure<V>("数值减法超出表示范围。 / Subtraction exceeded the numeric range.");
            }
        }

        if (ExactQuantityMath.TryIntegerSum(lhs: lhs.Value, rhs: rhs.Value, subtract: true, result: out object? integerDifference)) {
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)integerDifference!, lhs.Unit));
        }

        return Failure<V>("不支持的数值类型或不精确的整数运算。 / Unsupported value type or inexact integer arithmetic.");
    }

    /// <summary>
    /// 点感知加法 / Point-aware addition.
    /// 两个点相加失败；点 + 温差、温差 + 点得到以点单位表示的点。
    /// Adding two points fails; point + difference and difference + point yield a point in the point's unit.
    /// </summary>
    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> AddPointAware<V>(Quantity<V> lhs, Quantity<V> rhs) {
        if (lhs.Unit.IsPoint && rhs.Unit.IsPoint) {
            return Failure<V>("两个温度点相加没有物理意义。 / Adding two temperature points has no physical meaning.");
        }

        Quantity<V> point = lhs.Unit.IsPoint ? lhs : rhs;
        Quantity<V> difference = lhs.Unit.IsPoint ? rhs : lhs;
        return PointPlusDifference(point, difference, subtract: false);
    }

    /// <summary>
    /// 点感知减法 / Point-aware subtraction.
    /// 点 − 点得到左侧比例下的温差；点 − 温差得到点；温差 − 点失败。
    /// Point - point yields the left operand's difference unit; point - difference yields a point;
    /// difference - point fails.
    /// </summary>
    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> SubtractPointAware<V>(Quantity<V> lhs, Quantity<V> rhs) {
        if (lhs.Unit.IsPoint && rhs.Unit.IsPoint) {
            return PointDifference(lhs, rhs);
        }

        if (!lhs.Unit.IsPoint) {
            return Failure<V>("温差量不能减去温度点。 / A difference quantity cannot subtract a temperature point.");
        }

        return PointPlusDifference(lhs, rhs, subtract: true);
    }

    /// <summary>点与温差相加减 / Add or subtract a difference to a point.</summary>
    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> PointPlusDifference<V>(
        Quantity<V> point, Quantity<V> difference, bool subtract) {
        if (point.Value is Flt64 || point.Value is FltX) {
            try {
                if (AsFltX(point.Value) is FltX pointValue &&
                    AsFltX(difference.Value) is FltX differenceValue &&
                    TryFloatDifferenceInPointScale(
                        value: differenceValue,
                        source: difference.Unit,
                        point: point.Unit,
                        converted: out FltX delta)) {
                    FltX sum = subtract ? pointValue - delta : pointValue + delta;
                    return TryAsValueType(sample: point.Value, value: sum, out V written)
                        ? new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>(written, point.Unit))
                        : Failure<V>("结果超出数值类型范围。 / The result exceeds the numeric range.");
                }

                return Failure<V>("点与温差的数值类型或单位比例不兼容。 / Incompatible numeric types or unit scales between point and difference.");
            }
            catch (Exception) {
                return Failure<V>("数值运算超出表示范围。 / The arithmetic exceeded the representable range.");
            }
        }

        return TryIntegerPointPlusDifference(point, difference, subtract);
    }

    /// <summary>整数点与整数温差相加减 / Integer point plus or minus an integer difference.</summary>
    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> TryIntegerPointPlusDifference<V>(
        Quantity<V> point, Quantity<V> difference, bool subtract) {
        if (!ExactQuantityMath.TryReadInteger(value: point.Value, exact: out ExactRational pointExact) ||
            !ExactQuantityMath.TryReadInteger(value: difference.Value, exact: out ExactRational differenceExact) ||
            ExactQuantityMath.ScaleOf(difference.Unit) is not ExactRational differenceScale ||
            ExactQuantityMath.ScaleOf(point.Unit) is not ExactRational pointScale) {
            return Failure<V>("不支持的数值类型。 / Unsupported numeric type.");
        }

        ExactRational delta = differenceExact.Multiply(differenceScale).Divide(pointScale).Normalized();
        ExactRational result = (subtract ? pointExact.Subtract(delta) : pointExact.Add(delta)).Normalized();
        if (!result.IsInteger) {
            return Failure<V>("整数温差换算结果不是整数。 / The difference does not convert to an integer in the point's unit.");
        }

        return ExactQuantityMath.TryWrapInteger(sample: point.Value, value: result.ToBigInteger(), result: out object? wrapped)
            ? new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)wrapped!, point.Unit))
            : Failure<V>("整数结果超出原数值类型范围。 / The integer result exceeds the original numeric type's range.");
    }

    /// <summary>两点相减 / Subtract one point from another.</summary>
    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> PointDifference<V>(Quantity<V> lhs, Quantity<V> rhs) {
        PhysicalUnit differenceUnit = lhs.Unit.LinearDifferenceUnit();
        if (lhs.Value is Flt64 || lhs.Value is FltX) {
            try {
                if (!TryFloatStandardValue(lhs.Value, lhs.Unit, out FltX lhsStandard) ||
                    !TryFloatStandardValue(rhs.Value, rhs.Unit, out FltX rhsStandard)) {
                    return Failure<V>("温度点减法需要同类的浮点数值。 / Point subtraction requires compatible floating values.");
                }

                FltX standardDifference = lhsStandard - rhsStandard;
                if (!TryFloatDifferenceInUnit(value: standardDifference, scale: differenceUnit, out FltX difference)) {
                    return Failure<V>("温差单位比例不可表示。 / The difference unit scale is not representable.");
                }

                return TryAsValueType(sample: lhs.Value, value: difference, out V written)
                    ? new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>(written, differenceUnit))
                    : Failure<V>("结果超出数值类型范围。 / The result exceeds the numeric range.");
            }
            catch (Exception) {
                return Failure<V>("数值运算超出表示范围。 / The arithmetic exceeded the representable range.");
            }
        }

        if (!ExactQuantityMath.TryStandardValue(value: lhs.Value, unit: lhs.Unit, standard: out ExactRational lhsStandard2) ||
            !ExactQuantityMath.TryStandardValue(value: rhs.Value, unit: rhs.Unit, standard: out ExactRational rhsStandard2)) {
            return Failure<V>("不支持的数值类型。 / Unsupported numeric type.");
        }

        if (ExactQuantityMath.ScaleOf(differenceUnit) is not ExactRational differenceScale) {
            return Failure<V>("温差单位比例不可表示。 / The difference unit scale is not representable.");
        }

        ExactRational differenceValue = lhsStandard2.Subtract(rhsStandard2).Divide(differenceScale).Normalized();
        if (!differenceValue.IsInteger) {
            return Failure<V>("整数温差结果不是整数。 / The integer difference is not integral.");
        }

        return ExactQuantityMath.TryWrapInteger(sample: lhs.Value, value: differenceValue.ToBigInteger(), result: out object? wrapped)
            ? new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(new Quantity<V>((V)wrapped!, differenceUnit))
            : Failure<V>("整数结果超出原数值类型范围。 / The integer result exceeds the original numeric type's range.");
    }

    /// <summary>把标准单位的差值折回指定单位比例 / Scale a standard-unit difference back into a unit's scale.</summary>
    /// <param name="value">标准单位差值 / Standard-unit difference.</param>
    /// <param name="scale">提供比例的单位 / Unit that supplies the scale.</param>
    /// <param name="converted">换算结果 / Converted value.</param>
    /// <returns>比例可表示时返回 true / True when the scale is representable.</returns>
    private static bool TryFloatDifferenceInUnit(FltX value, PhysicalUnit scale, out FltX converted) {
        converted = default;
        if (scale.Scale.Value is not FltX divisor || divisor.Eq(FltX.Zero)) {
            return false;
        }

        converted = value / divisor;
        return true;
    }

    /// <summary>把温差按比例换算到点单位 / Convert a difference into the point unit's scale.</summary>
    private static bool TryFloatDifferenceInPointScale(
        FltX value, PhysicalUnit source, PhysicalUnit point, out FltX converted) {
        converted = default;
        if (source.Scale.Value is not FltX sourceScale ||
            point.Scale.Value is not FltX pointScale ||
            pointScale.Eq(FltX.Zero)) {
            return false;
        }

        converted = value * sourceScale / pointScale;
        return true;
    }

    /// <summary>把值按单位换算规则换算到标准单位 / Convert a value to the standard unit.</summary>
    private static bool TryFloatStandardValue<V>(V value, PhysicalUnit unit, out FltX standard) {
        standard = default;
        if (AsFltX(value) is not FltX numeric) {
            return false;
        }

        switch (unit.ConversionRule) {
            case UnitConversionRule.Linear linear when linear.Scale.Value is FltX scale:
                standard = numeric * scale;
                return true;
            case UnitConversionRule.Affine affine when affine.Scale.Value is FltX scale:
                standard = numeric * scale + affine.Offset;
                return true;
            default:
                return false;
        }
    }

    /// <summary>取出浮点数值；整数类型返回 null / Extract a floating value; integers return null.</summary>
    private static FltX? AsFltX<V>(V value) {
        if (value is Flt64 f64) {
            return f64.ToFltX();
        }

        if (value is FltX fx) {
            return fx;
        }

        return null;
    }

    /// <summary>按泛型参数的实际浮点类型写回计算结果 / Write a result back in the generic parameter's floating type.</summary>
    private static bool TryAsValueType<V>(V sample, FltX value, out V result) {
        if (typeof(V) == typeof(Flt64)) {
            result = (V)(object)value.ToFlt64();
            return true;
        }

        if (typeof(V) == typeof(FltX)) {
            result = (V)(object)value;
            return true;
        }

        result = sample;
        return false;
    }
}
