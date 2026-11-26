#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;

namespace Fuookami.Ospf.Framework.Plugin.Persistence.DuckDB;

/// <summary>
/// DuckDB 客户端键 / DuckDB client key.
/// </summary>
/// <param name="Name">客户端名称 / Client name</param>
public sealed record DuckDbClientKey(string Name);

/// <summary>
/// DuckDB 配置 / DuckDB configuration.
/// </summary>
/// <remarks>
/// <see cref="Url"/> 可以是数据库文件路径、内存库标识或完整的 <c>jdbc:duckdb:</c> URL；
/// 实际 JDBC URL 由 <see cref="ResolveJdbcUrl"/> 按客户端名称规范化。
/// <see cref="Url"/> may be a database file path, a memory marker or a full <c>jdbc:duckdb:</c> URL;
/// <see cref="ResolveJdbcUrl"/> normalizes it against the client name.
/// </remarks>
public sealed record DuckDbConfig {
    private static readonly IReadOnlyDictionary<string, string> EmptyProperties =
        new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// 构造 DuckDB 配置 / Construct a DuckDB configuration.
    /// </summary>
    /// <param name="url">数据库路径、内存标识或 JDBC URL / Database path, memory marker or JDBC URL</param>
    /// <param name="name">客户端名称 / Client name</param>
    /// <param name="properties">额外连接属性 / Additional connection properties</param>
    /// <param name="maxTotal">最大连接数 / Maximum total connections</param>
    /// <param name="maxIdle">最大空闲连接数 / Maximum idle connections</param>
    /// <param name="maxOpenPreparedStatements">最大预编译语句数 / Maximum open prepared statements</param>
    public DuckDbConfig(
        string url,
        string name,
        IReadOnlyDictionary<string, string>? properties = null,
        int maxTotal = 20,
        int maxIdle = 10,
        int maxOpenPreparedStatements = 100) {
        Url = url;
        Name = name;
        Properties = properties ?? EmptyProperties;
        MaxTotal = maxTotal;
        MaxIdle = maxIdle;
        MaxOpenPreparedStatements = maxOpenPreparedStatements;
    }

    /// <summary>数据库路径、内存标识或 JDBC URL / Database path, memory marker or JDBC URL.</summary>
    public string Url { get; init; }

    /// <summary>客户端名称 / Client name.</summary>
    public string Name { get; init; }

    /// <summary>额外连接属性 / Additional connection properties.</summary>
    public IReadOnlyDictionary<string, string> Properties { get; init; }

    /// <summary>最大连接数 / Maximum total connections.</summary>
    public int MaxTotal { get; init; }

    /// <summary>最大空闲连接数 / Maximum idle connections.</summary>
    public int MaxIdle { get; init; }

    /// <summary>最大预编译语句数 / Maximum open prepared statements.</summary>
    public int MaxOpenPreparedStatements { get; init; }

    /// <summary>客户端键 / Client key.</summary>
    [JsonIgnore]
    public DuckDbClientKey Key => new(Name);

    /// <summary>
    /// 解析为可连接的 JDBC URL / Resolve the connectable JDBC URL.
    /// </summary>
    /// <returns>JDBC URL 或结构化错误 / JDBC URL or structured failure</returns>
    public Result<string, ErrorCode, Error<ErrorCode>> ResolveJdbcUrl() =>
        DuckDbUrl.Normalize(Url, Name);

    /// <summary>
    /// 序列化为 JSON / Serialize to JSON.
    /// </summary>
    /// <returns>JSON 文本 / JSON text</returns>
    public string ToJson() => JsonSerializer.Serialize(this);

    /// <summary>
    /// 从 JSON 反序列化 / Deserialize from JSON.
    /// </summary>
    /// <param name="json">JSON 文本 / JSON text</param>
    /// <returns>配置实例；输入为空时为 null / The configuration, or null when the input is empty</returns>
    public static DuckDbConfig? FromJson(string json) =>
        string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<DuckDbConfig>(json);
}

/// <summary>
/// DuckDB 配置构建器 / DuckDB configuration builder.
/// </summary>
public sealed class DuckDbConfigBuilder {
    /// <summary>数据库路径、内存标识或 JDBC URL / Database path, memory marker or JDBC URL.</summary>
    public string? Url { get; set; }

    /// <summary>客户端名称 / Client name.</summary>
    public string? Name { get; set; }

    /// <summary>额外连接属性 / Additional connection properties.</summary>
    public Dictionary<string, string> Properties { get; } = new(StringComparer.Ordinal);

    /// <summary>最大连接数 / Maximum total connections.</summary>
    public int MaxTotal { get; set; } = 20;

    /// <summary>最大空闲连接数 / Maximum idle connections.</summary>
    public int MaxIdle { get; set; } = 10;

    /// <summary>最大预编译语句数 / Maximum open prepared statements.</summary>
    public int MaxOpenPreparedStatements { get; set; } = 100;

    /// <summary>
    /// 构建并校验 DuckDB 配置 / Build and validate a DuckDB configuration.
    /// </summary>
    /// <returns>配置结果 / Configuration result</returns>
    public Result<DuckDbConfig, ErrorCode, Error<ErrorCode>> Build() {
        if (string.IsNullOrWhiteSpace(Url)) {
            return new Failed<DuckDbConfig, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "DuckDB 路径或 URL 未设置 / DuckDB path or URL is not set");
        }
        if (string.IsNullOrWhiteSpace(Name)) {
            return new Failed<DuckDbConfig, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "DuckDB 客户端名称未设置 / DuckDB client name is not set");
        }
        if (MaxTotal <= 0 ||
            MaxIdle < 0 ||
            MaxIdle > MaxTotal ||
            MaxOpenPreparedStatements < 0) {
            return new Failed<DuckDbConfig, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "DuckDB 连接池配置无效 / DuckDB connection pool settings are invalid");
        }

        return Results.Ok(
            new DuckDbConfig(
                url: Url,
                name: Name,
                properties: new Dictionary<string, string>(Properties, StringComparer.Ordinal),
                maxTotal: MaxTotal,
                maxIdle: MaxIdle,
                maxOpenPreparedStatements: MaxOpenPreparedStatements
            )
        );
    }
}
