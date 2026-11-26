#nullable enable

using System;
using System.Text;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;

namespace Fuookami.Ospf.Framework.Plugin.Persistence.DuckDB;

/// <summary>
/// DuckDB URL 规范化 / DuckDB URL normalization.
/// </summary>
/// <remarks>
/// 内存库必须带客户端名称，否则连接池里的每个连接会得到各自独立的内存数据库。
/// A memory database must carry the client name, otherwise every pooled connection receives its own
/// independent in-memory database.
/// </remarks>
public static class DuckDbUrl {
    private const string Prefix = "jdbc:duckdb:";

    /// <summary>
    /// 规范化 DuckDB 路径或 JDBC URL / Normalize a DuckDB path or JDBC URL.
    /// </summary>
    /// <remarks>
    /// 规则：
    /// 1. 文件路径转换为 <c>jdbc:duckdb:路径</c>，反斜杠统一为正斜杠；
    /// 2. <c>:memory:</c>、<c>memory:</c>、<c>jdbc:duckdb</c> 和空数据库名的 URL 转为按名称命名的内存库；
    /// 3. 已带数据库名的 URL 原样返回，包含 <c>;key=value</c> 选项。
    ///
    /// Rules: a file path becomes <c>jdbc:duckdb:path</c> with backslashes normalized to slashes; the
    /// memory markers and URLs without a database name become a name-scoped memory database; a URL that
    /// already carries a database name is returned unchanged, including <c>;key=value</c> options.
    /// </remarks>
    /// <param name="location">数据库路径、内存标识或 JDBC URL / Database path, memory marker or JDBC URL</param>
    /// <param name="name">客户端名称 / Client name</param>
    /// <returns>JDBC URL 或结构化错误 / JDBC URL or structured failure</returns>
    public static Result<string, ErrorCode, Error<ErrorCode>> Normalize(string location, string name) {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(name);

        string trimmed = location.Trim();
        if (trimmed.Length == 0) {
            return new Failed<string, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "DuckDB 路径或 URL 未设置 / DuckDB path or URL is not set");
        }
        if (string.IsNullOrWhiteSpace(name)) {
            return new Failed<string, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "DuckDB 客户端名称未设置 / DuckDB client name is not set");
        }

        if (trimmed == ":memory:" ||
            trimmed == "memory:" ||
            trimmed.Equals("jdbc:duckdb", StringComparison.OrdinalIgnoreCase)) {
            return Results.Ok(MemoryUrl(name));
        }
        if (!trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) {
            return Results.Ok(Prefix + trimmed.Replace('\\', '/'));
        }

        string suffix = trimmed[Prefix.Length..];
        int optionIndex = suffix.IndexOf(';', StringComparison.Ordinal);
        string database = (optionIndex >= 0 ? suffix[..optionIndex] : suffix).Trim();
        string options = optionIndex >= 0 ? suffix[(optionIndex + 1)..] : "";
        if (database.Length == 0 || database == ":memory:" || database == "memory:") {
            return Results.Ok(options.Length == 0
                ? MemoryUrl(name)
                : $"{MemoryUrl(name)};{options}");
        }
        return Results.Ok(trimmed);
    }

    private static string MemoryUrl(string name) =>
        Prefix + ":memory:" + MemoryLabel(name);

    private static string MemoryLabel(string name) {
        var label = new StringBuilder(name.Length);
        foreach (char character in name) {
            label.Append(char.IsLetterOrDigit(character) ||
                character == '_' ||
                character == '-' ||
                character == '.'
                    ? character
                    : '_');
        }
        return label.ToString();
    }
}
