#nullable enable

using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;
using Fuookami.Ospf.Math.Algebra.Number;
using System;
using Int64 = Fuookami.Ospf.Math.Algebra.Number.Int64;
using UInt64 = Fuookami.Ospf.Math.Algebra.Number.UInt64;

namespace Fuookami.Ospf.Quantities.Quantity;
/// <summary>
/// MinMax 扩展 / MinMax extensions on Quantity.
/// 优先把右侧换算到左侧单位比较，无法换算为整数时退回标准单位值精确比较。
/// Prefers converting the right-hand quantity into the left-hand unit; when an integer conversion is not exact,
/// it falls back to an exact standard-unit comparison.
/// </summary>
public static class QuantityMinMax {
    /// <summary>取两个物理量的较小值 / Get the minimum of two quantities.</summary>
    /// <param name="lhs">左侧物理量 / Left quantity.</param>
    /// <param name="rhs">右侧物理量 / Right quantity.</param>
    /// <returns>较小值或失败信息 / The smaller quantity or a failure.</returns>
    public static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> Min<V>(Quantity<V> lhs, Quantity<V> rhs) =>
        Pick(lhs: lhs, rhs: rhs, keepGreater: false);

    /// <summary>取两个物理量的较大值 / Get the maximum of two quantities.</summary>
    /// <param name="lhs">左侧物理量 / Left quantity.</param>
    /// <param name="rhs">右侧物理量 / Right quantity.</param>
    /// <returns>较大值或失败信息 / The larger quantity or a failure.</returns>
    public static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> Max<V>(Quantity<V> lhs, Quantity<V> rhs) =>
        Pick(lhs: lhs, rhs: rhs, keepGreater: true);

    private static Result<Quantity<V>, ErrorCode, Error<ErrorCode>> Pick<V>(
        Quantity<V> lhs, Quantity<V> rhs, bool keepGreater) {
        if (!lhs.Unit.Quantity.Equals(rhs.Unit.Quantity) || lhs.Unit.IsPoint != rhs.Unit.IsPoint) {
            return QuantityOperators.Failure<V>(
                "量纲或温度点/温差角色不匹配。 / Dimension or point/difference role mismatch.");
        }

        Result<Quantity<V>, ErrorCode, Error<ErrorCode>> converted = rhs.To(lhs.Unit);
        if (converted.IsOk) {
            int compare = CompareValues(lhs.Value, converted.Value.Value);
            bool preferLhs = keepGreater ? compare >= 0 : compare <= 0;
            return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(
                preferLhs ? lhs : converted.Value with { Unit = lhs.Unit });
        }

        Order? order = lhs.PartialCompare(rhs);
        if (order is null) {
            return QuantityOperators.Failure<V>("两个物理量无法比较。 / The two quantities are not comparable.");
        }

        bool keepLeft = keepGreater ? order is Order.Greater or Order.Equal : order is Order.Less or Order.Equal;
        return new Ok<Quantity<V>, ErrorCode, Error<ErrorCode>>(keepLeft ? lhs : rhs);
    }

    private static int CompareValues<V>(V lhs, V rhs) {
        if (lhs is Flt64 f64l && rhs is Flt64 f64r) {
            return f64l.CompareTo(f64r);
        }

        if (lhs is FltX fxl && rhs is FltX fxr) {
            return fxl.CompareTo(fxr);
        }

        if (lhs is Int64 i64l && rhs is Int64 i64r) {
            return i64l.CompareTo(i64r);
        }

        if (lhs is IntX ixl && rhs is IntX ixr) {
            return ixl.CompareTo(ixr);
        }

        if (lhs is UInt64 u64l && rhs is UInt64 u64r) {
            return u64l.CompareTo(u64r);
        }

        return lhs is IComparable<V> comparable
            ? comparable.CompareTo(rhs)
            : 0;
    }
}
