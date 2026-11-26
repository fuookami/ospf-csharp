#nullable enable

using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using DuckDB.EFCore.Extensions;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;

namespace Fuookami.Ospf.Framework.Plugin.Persistence.DuckDB;

/// <summary>
/// DuckDB EF Core 接入 / DuckDB EF Core wiring.
/// </summary>
/// <remarks>
/// <see cref="DuckDbConfig"/> 沿用 Kotlin 侧的资源口径（路径、内存标识、<c>jdbc:duckdb:</c> URL），
/// 这里负责把它翻译成 DuckDB.NET 的连接串。内存库在 DuckDB.NET 里没有按名字共享的入口，
/// 因此命名内存库统一落到 <c>:memory:</c>；EF Core 需要在上下文生命周期内保持连接打开，
/// 否则每个命令都会拿到各自独立的内存数据库。
///
/// <see cref="DuckDbConfig"/> keeps the Kotlin-side resource vocabulary (path, memory marker,
/// <c>jdbc:duckdb:</c> URL); this class translates it into a DuckDB.NET connection string. DuckDB.NET exposes no
/// name-scoped in-memory database, so named memory databases collapse to <c>:memory:</c>. EF Core must keep the
/// connection open for the lifetime of the context, otherwise every command receives its own in-memory database.
/// </remarks>
public static class DuckDbEfCore {
    private const string JdbcPrefix = "jdbc:duckdb:";
    private const string MemoryPrefix = ":memory:";

    /// <summary>
    /// 将 DuckDB 配置翻译为 DuckDB.NET 连接串 / Translate a DuckDB configuration into a DuckDB.NET connection string.
    /// </summary>
    /// <param name="config">DuckDB 配置 / DuckDB configuration</param>
    /// <returns>连接串或结构化错误 / Connection string or structured failure</returns>
    public static Result<string, ErrorCode, Error<ErrorCode>> ToConnectionString(DuckDbConfig config) {
        ArgumentNullException.ThrowIfNull(config);

        Result<string, ErrorCode, Error<ErrorCode>> jdbc = config.ResolveJdbcUrl();
        if (jdbc is Failed<string, ErrorCode, Error<ErrorCode>> failed) {
            return new Failed<string, ErrorCode, Error<ErrorCode>>(failed.Error);
        }

        string body = jdbc.Value[JdbcPrefix.Length..];
        int optionIndex = body.IndexOf(';', StringComparison.Ordinal);
        string database = (optionIndex >= 0 ? body[..optionIndex] : body).Trim();
        string rawOptions = optionIndex >= 0 ? body[(optionIndex + 1)..] : "";
        if (database.StartsWith(MemoryPrefix, StringComparison.OrdinalIgnoreCase)) {
            database = MemoryPrefix;
        }

        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string option in rawOptions.Split(';', StringSplitOptions.RemoveEmptyEntries)) {
            int separator = option.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0) {
                options[option[..separator].Trim()] = option[(separator + 1)..].Trim();
            }
            else if (option.Trim().Length > 0) {
                options[option.Trim()] = "true";
            }
        }
        foreach (KeyValuePair<string, string> property in config.Properties) {
            if (property.Key.Length == 0 ||
                property.Key.Contains(';', StringComparison.Ordinal) ||
                property.Key.Contains('=', StringComparison.Ordinal) ||
                property.Value.Contains(';', StringComparison.Ordinal)) {
                return new Failed<string, ErrorCode, Error<ErrorCode>>(
                    ErrorCode.IllegalArgument,
                    $"DuckDB 连接属性无效 / Invalid DuckDB connection property: {property.Key}"
                );
            }
            options[property.Key] = property.Value;
        }

        var builder = new StringBuilder();
        builder.Append("Data Source=").Append(database);
        foreach (KeyValuePair<string, string> option in options) {
            builder.Append(';').Append(option.Key).Append('=').Append(option.Value);
        }
        return Results.Ok(builder.ToString());
    }

    /// <summary>
    /// 在 EF Core 选项上启用 DuckDB / Enable DuckDB on EF Core options.
    /// </summary>
    /// <param name="optionsBuilder">EF Core 选项构建器 / EF Core options builder</param>
    /// <param name="config">DuckDB 配置 / DuckDB configuration</param>
    /// <returns>成功标记或结构化错误 / Success marker or structured failure</returns>
    public static Result<Success, ErrorCode, Error<ErrorCode>> Configure(
        DbContextOptionsBuilder optionsBuilder,
        DuckDbConfig config) {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentNullException.ThrowIfNull(config);

        Result<string, ErrorCode, Error<ErrorCode>> connectionString = ToConnectionString(config);
        if (connectionString is Failed<string, ErrorCode, Error<ErrorCode>> failed) {
            return new Failed<Success, ErrorCode, Error<ErrorCode>>(failed.Error);
        }

        try {
            optionsBuilder.UseDuckDB(connectionString.Value);
            return Results.OkInstance;
        }
        catch (Exception exception) {
            return new Failed<Success, ErrorCode, Error<ErrorCode>>(
                ErrorCode.ApplicationFailed,
                $"DuckDB EF Core 配置失败 / DuckDB EF Core configuration failed: {exception.Message}"
            );
        }
    }
}
