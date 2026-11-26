#nullable enable

using System;
using System.Collections.Generic;
using Fuookami.Ospf.Framework.Persistence.Expression;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;

namespace Fuookami.Ospf.Framework.Plugin.Persistence.H2;

/// <summary>
/// H2 SQL 方言 / H2 SQL dialect.
/// </summary>
/// <remarks>
/// 覆盖标识符引用、参数化分页与空值排序；不连接数据库，也不依赖具体驱动。
/// This covers identifier quoting, parameterized pagination and null ordering without connecting to a
/// database or depending on a driver.
/// </remarks>
public static class H2SqlDialect {
    /// <summary>方言名称 / Dialect name.</summary>
    public const string Name = "h2";

    /// <summary>
    /// 引用标识符 / Quote an identifier.
    /// </summary>
    /// <remarks>
    /// 标识符整体用双引号包裹，内部双引号加倍。空白或控制字符输入被拒绝。
    /// The identifier is wrapped in double quotes and any internal double quote is doubled. Blank input
    /// and control characters are rejected.
    /// </remarks>
    /// <param name="identifier">标识符 / Identifier</param>
    /// <returns>引用结果 / Quoting result</returns>
    public static Result<string, ErrorCode, Error<ErrorCode>> QuoteIdentifier(string identifier) {
        ArgumentNullException.ThrowIfNull(identifier);
        if (string.IsNullOrWhiteSpace(identifier) || ContainsControlCharacter(identifier)) {
            return new Failed<string, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "H2 标识符无效 / H2 identifier is invalid");
        }
        return Results.Ok("\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"");
    }

    /// <summary>
    /// 生成参数化分页子句 / Build a parameterized pagination clause.
    /// </summary>
    /// <param name="limit">每页数量；null 表示不限制 / Page size; null means unlimited</param>
    /// <param name="offset">偏移量；null 表示不偏移 / Offset; null means no offset</param>
    /// <returns>SQL 片段或结构化错误 / SQL fragment or structured failure</returns>
    public static Result<SqlFragment, ErrorCode, Error<ErrorCode>> Pagination(int? limit, int? offset) {
        if ((limit is < 0) || (offset is < 0)) {
            return new Failed<SqlFragment, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "分页参数不能为负数 / Pagination values must not be negative");
        }

        var clauses = new List<string>();
        var parameters = new List<object?>();
        if (limit is not null) {
            clauses.Add("LIMIT ?");
            parameters.Add(limit.Value);
        }
        if (offset is not null) {
            clauses.Add("OFFSET ?");
            parameters.Add(offset.Value);
        }
        return Results.Ok(new SqlFragment(string.Join(" ", clauses), parameters));
    }

    /// <summary>
    /// 生成空值排序子句 / Build a null-ordering clause.
    /// </summary>
    /// <param name="expressionSql">排序表达式 / Sort expression</param>
    /// <param name="direction">排序方向 / Sort direction</param>
    /// <param name="nulls">空值位置；null 表示使用数据库默认 / Null placement; null uses the database default</param>
    /// <returns>SQL 片段或结构化错误 / SQL fragment or structured failure</returns>
    public static Result<SqlFragment, ErrorCode, Error<ErrorCode>> OrderByNulls(
        string expressionSql,
        SortDirection direction,
        NullsOrder? nulls) {
        ArgumentNullException.ThrowIfNull(expressionSql);
        if (string.IsNullOrWhiteSpace(expressionSql)) {
            return new Failed<SqlFragment, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "排序表达式不能为空 / Sort expression must not be blank");
        }

        string directionSql = direction == SortDirection.Desc ? "DESC" : "ASC";
        string nullsSql = nulls switch {
            NullsOrder.First => " NULLS FIRST",
            NullsOrder.Last => " NULLS LAST",
            _ => "",
        };
        return Results.Ok(new SqlFragment(
            $"{expressionSql} {directionSql}{nullsSql}",
            Array.Empty<object?>()
        ));
    }

    private static bool ContainsControlCharacter(string value) {
        foreach (char character in value) {
            if (char.IsControl(character)) {
                return true;
            }
        }
        return false;
    }
}
