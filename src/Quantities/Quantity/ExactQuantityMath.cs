#nullable enable

using System;
using System.Numerics;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Math.Algebra.Number;
using Fuookami.Ospf.Quantities.Unit;
using Fuookami.Ospf.Utils.Functional;
using Int64 = Fuookami.Ospf.Math.Algebra.Number.Int64;
using UInt64 = Fuookami.Ospf.Math.Algebra.Number.UInt64;

namespace Fuookami.Ospf.Quantities.Quantity;

/// <summary>
/// 精确有理数 / An exact rational number.
/// 用于整数物理量的换算与比较；分母恒为规范化后的正数。
/// Used by integer quantity conversion and comparison; the denominator is always normalised positive.
/// </summary>
internal readonly record struct ExactRational(BigInteger Numerator, BigInteger Denominator) {
    internal static readonly ExactRational Zero = new(BigInteger.Zero, BigInteger.One);

    internal static readonly ExactRational One = new(BigInteger.One, BigInteger.One);

    /// <summary>约分并把符号归到分子 / Reduce and move the sign to the numerator.</summary>
    internal ExactRational Normalized() {
        if (Denominator.IsZero) {
            return this;
        }

        var gcd = BigInteger.GreatestCommonDivisor(Numerator, Denominator);
        BigInteger num = Numerator / gcd;
        BigInteger den = Denominator / gcd;
        return den.Sign < 0 ? new ExactRational(-num, -den) : new ExactRational(num, den);
    }

    internal ExactRational Add(ExactRational rhs) => new ExactRational(
        (Numerator * rhs.Denominator) + (rhs.Numerator * Denominator),
        Denominator * rhs.Denominator
    ).Normalized();

    internal ExactRational Subtract(ExactRational rhs) => Add(rhs.Negate());

    internal ExactRational Multiply(ExactRational rhs) => new ExactRational(
        Numerator * rhs.Numerator,
        Denominator * rhs.Denominator
    ).Normalized();

    /// <summary>除法；除数为零返回自身以让调用方失败 / Division; a zero divisor yields itself so callers fail.</summary>
    internal ExactRational Divide(ExactRational rhs) => new ExactRational(
        Numerator * rhs.Denominator,
        Denominator * rhs.Numerator
    ).Normalized();

    internal ExactRational Negate() => new ExactRational(-Numerator, Denominator);

    internal int CompareTo(ExactRational rhs) =>
        (Numerator * rhs.Denominator).CompareTo(rhs.Numerator * Denominator);

    internal bool IsInteger => !Denominator.IsZero && (Numerator % Denominator).IsZero;

    internal BigInteger ToBigInteger() => Numerator / Denominator;
}

/// <summary>
/// 整数物理量的精确换算 / Exact conversion for integer-valued quantities.
/// 单位比例和偏移量用 BigInteger 有理数表示；只有结果恰好是可表示的整数时才成功，
/// 绝不静默截断或溢出。 / Unit scales and offsets are exact BigInteger rationals; a conversion succeeds only
/// when the result is exactly a representable integer, and it never truncates or overflows silently.
/// </summary>
internal static class ExactQuantityMath {
    /// <summary>读取整数物理量取值；浮点与其它类型返回 false / Read an integer value; floating and other types return false.</summary>
    internal static bool TryReadInteger(object? value, out ExactRational exact) {
        switch (value) {
            case Int64 i64:
                exact = new ExactRational(new BigInteger(i64.ToLong()), BigInteger.One);
                return true;
            case UInt64 u64:
                exact = new ExactRational(new BigInteger(u64.ToULong()), BigInteger.One);
                return true;
            case IntX ix:
                exact = new ExactRational(ix.ToBigInteger(), BigInteger.One);
                return true;
            case UIntX ux:
                exact = new ExactRational(ux.ToBigInteger(), BigInteger.One);
                return true;
            default:
                exact = default;
                return false;
        }
    }

    /// <summary>
    /// 把单位换算比例折叠成精确有理数 / Fold a unit's scale into an exact rational.
    /// 比例无法精确读取或指数过大时返回 null，让调用方失败而不是抛异常。
    /// Returns null when the scale cannot be read exactly or the exponent is too large, so callers fail instead
    /// of throwing.
    /// </summary>
    internal static ExactRational? ScaleOf(PhysicalUnit unit) {
        try {
            ExactRational result = ExactRational.One;
            foreach ((Either<FltX, RtnX> scaleBase, FltX index) in unit.Scale.Scales) {
                decimal exponent = index.ToDecimal();
                if (exponent != decimal.Truncate(exponent) || exponent < -MaxScaleExponent || exponent > MaxScaleExponent) {
                    return null;
                }

                ExactRational? factor = scaleBase.Match(
                    left => FromDecimal(left.ToDecimal()),
                    FromIntegralRational
                );
                if (factor is not ExactRational resolved) {
                    return null;
                }

                result = result.Multiply(Power(value: resolved, power: (int)exponent));
            }

            return result.Normalized();
        }
        catch (Exception) {
            return null;
        }
    }

    /// <summary>比例指数上限；超出后精确幂次没有实用价值且代价过大 / Scale exponent bound; beyond it an exact power has no practical value and costs too much.</summary>
    private const int MaxScaleExponent = 64;

    private static ExactRational Power(ExactRational value, int power) {
        ExactRational result = ExactRational.One;
        for (int i = 0; i < power; i++) {
            result = result.Multiply(value);
        }

        for (int i = 0; i > power; i--) {
            result = result.Divide(value);
        }

        return result;
    }

    /// <summary>读取仿射偏移量；点单位才带偏移 / Read the affine offset; only point units carry one.</summary>
    internal static ExactRational? OffsetOf(PhysicalUnit unit) {
        try {
            if (unit.ConversionRule is not UnitConversionRule.Affine affine) {
                return ExactRational.Zero;
            }

            if (affine.ExactOffset is RtnX exact) {
                return FromIntegralRational(exact);
            }

            return FromDecimal(affine.Offset.ToDecimal());
        }
        catch (Exception) {
            return null;
        }
    }

    /// <summary>把值换算到标准单位 / Convert a value to the standard unit.</summary>
    internal static bool TryStandardValue(object? value, PhysicalUnit unit, out ExactRational standard) {
        standard = default;
        if (!TryReadInteger(value: value, exact: out ExactRational exact) ||
            ScaleOf(unit) is not ExactRational scale ||
            OffsetOf(unit) is not ExactRational offset) {
            return false;
        }

        try {
            standard = exact.Multiply(scale).Add(offset).Normalized();
            return true;
        }
        catch (Exception) {
            return false;
        }
    }

    /// <summary>把标准单位值换回目标单位 / Convert a standard-unit value back into the target unit.</summary>
    internal static bool TryValueFromStandard(ExactRational standard, PhysicalUnit unit, out ExactRational value) {
        value = default;
        if (ScaleOf(unit) is not ExactRational scale ||
            scale.Numerator.IsZero ||
            OffsetOf(unit) is not ExactRational offset) {
            return false;
        }

        try {
            value = standard.Subtract(offset).Divide(scale).Normalized();
            return !value.Denominator.IsZero;
        }
        catch (Exception) {
            return false;
        }
    }

    /// <summary>
    /// 把整数物理量精确换算到目标单位 / Convert an integer quantity exactly into the target unit.
    /// 结果必须是恰好可表示的整数，否则返回 false。
    /// The result must be exactly a representable integer; otherwise false.
    /// </summary>
    internal static bool TryConvertInteger(object? value, PhysicalUnit source, PhysicalUnit target, out object? result) {
        result = null;
        if (value is null ||
            !TryStandardValue(value: value, unit: source, standard: out ExactRational standard) ||
            !TryValueFromStandard(standard: standard, unit: target, value: out ExactRational converted) ||
            !converted.IsInteger) {
            return false;
        }

        try {
            return TryWrapInteger(sample: value, value: converted.ToBigInteger(), result: out result);
        }
        catch (Exception) {
            return false;
        }
    }

    /// <summary>同类型整数的精确加减 / Exact addition or subtraction of same-typed integers.</summary>
    internal static bool TryIntegerSum(object? lhs, object? rhs, bool subtract, out object? result) {
        result = null;
        if (lhs is null || !TryReadInteger(value: lhs, exact: out ExactRational left) ||
            !TryReadInteger(value: rhs, exact: out ExactRational right)) {
            return false;
        }

        try {
            ExactRational sum = (subtract ? left.Subtract(right) : left.Add(right)).Normalized();
            return sum.IsInteger &&
                TryWrapInteger(sample: lhs, value: sum.ToBigInteger(), result: out result);
        }
        catch (Exception) {
            return false;
        }
    }

    /// <summary>
    /// 两个整数物理量的精确比较 / Exact comparison of two integer quantities.
    /// 按标准单位值比较，不先换算到目标单位，因此 1 Δ°F 与 1 Δ°C 也能精确比较。
    /// Compares standard-unit values instead of converting to the target unit, so 1 Δ°F and 1 Δ°C compare exactly.
    /// </summary>
    internal static bool TryCompareInteger(object? lhs, PhysicalUnit lhsUnit, object? rhs, PhysicalUnit rhsUnit, out int result) {
        result = 0;
        if (lhs is null || rhs is null ||
            !TryStandardValue(value: lhs, unit: lhsUnit, standard: out ExactRational left) ||
            !TryStandardValue(value: rhs, unit: rhsUnit, standard: out ExactRational right)) {
            return false;
        }

        try {
            result = left.CompareTo(right);
            return true;
        }
        catch (Exception) {
            return false;
        }
    }

    /// <summary>把精确整数写回原泛型数值类型；越界返回 false / Wrap an exact integer back into the original type; false when out of range.</summary>
    internal static bool TryWrapInteger(object? sample, BigInteger value, out object? result) {
        switch (sample) {
            case Int64:
                if (value >= long.MinValue && value <= long.MaxValue) {
                    result = new Int64((long)value);
                    return true;
                }
                break;
            case UInt64:
                if (value.Sign >= 0 && value <= ulong.MaxValue) {
                    result = new UInt64((ulong)value);
                    return true;
                }
                break;
            case IntX:
                result = new IntX(value);
                return true;
            case UIntX:
                if (value.Sign >= 0) {
                    result = new UIntX(value);
                    return true;
                }
                break;
        }

        result = null;
        return false;
    }

    /// <summary>decimal 是有限小数，可精确转为有理数 / A decimal is a finite fraction, so it converts exactly.</summary>
    internal static ExactRational? FromDecimal(decimal value) {
        int[] bits = decimal.GetBits(value);
        BigInteger integer = new BigInteger((uint)bits[0])
            | new BigInteger((uint)bits[1]) << 32
            | new BigInteger((uint)bits[2]) << 64;
        int scale = (bits[3] >> 16) & 0xFF;
        bool negative = bits[3] < 0;

        ExactRational result = new ExactRational(
            negative ? -integer : integer,
            BigInteger.Pow(10, scale)
        ).Normalized();
        return result;
    }

    /// <summary>
    /// 只在分子分母都能安全表示整数时才构造有理数 / Build a rational only when both parts are exactly integral.
    /// RtnX 在 C# 里是简化的 double 分子分母，非整数部分不能当作精确值使用；超过 2^53−1 的整数部分也不再可靠。
    /// In C#, RtnX is a simplified double numerator/denominator; a non-integral part cannot be used as an exact
    /// value, and an integer part beyond 2^53−1 is no longer reliable either.
    /// </summary>
    internal static ExactRational? FromIntegralRational(RtnX value) {
        (double numerator, double denominator) = value.ToParts();
        if (IsReliableInteger(numerator) && IsReliableInteger(denominator) && denominator != 0) {
            return new ExactRational(
                new BigInteger(numerator),
                new BigInteger(denominator)
            ).Normalized();
        }

        return null;
    }

    /// <summary>double 能精确表示的最大连续整数 / The largest consecutive integer a double represents exactly.</summary>
    private const double MaxReliableInteger = 9007199254740991.0;

    private static bool IsReliableInteger(double value) =>
        !double.IsNaN(value) &&
        !double.IsInfinity(value) &&
        global::System.Math.Floor(value) == value &&
        global::System.Math.Abs(value) <= MaxReliableInteger;
}
