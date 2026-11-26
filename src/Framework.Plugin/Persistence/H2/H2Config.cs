#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;

namespace Fuookami.Ospf.Framework.Plugin.Persistence.H2;

/// <summary>
/// H2 客户端键 / H2 client key.
/// </summary>
/// <param name="Name">客户端名称 / Client name</param>
public sealed record H2ClientKey(string Name);

/// <summary>
/// H2 配置 / H2 configuration.
/// </summary>
/// <remarks>
/// JDBC URL 必须使用 <c>jdbc:h2:</c> 前缀。配置类只描述连接参数，不持有连接池或驱动对象。
/// The JDBC URL must use the <c>jdbc:h2:</c> prefix. This type describes connection settings only and
/// owns neither a pool nor a driver object.
/// </remarks>
public sealed record H2Config {
    private static readonly IReadOnlyDictionary<string, string> EmptyProperties =
        new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// 构造 H2 配置 / Construct an H2 configuration.
    /// </summary>
    /// <param name="url">H2 JDBC URL / H2 JDBC URL</param>
    /// <param name="name">客户端名称 / Client name</param>
    /// <param name="userName">用户名 / Username</param>
    /// <param name="password">密码 / Password</param>
    /// <param name="properties">额外连接属性 / Additional connection properties</param>
    /// <param name="maxTotal">最大连接数 / Maximum total connections</param>
    /// <param name="maxIdle">最大空闲连接数 / Maximum idle connections</param>
    /// <param name="maxOpenPreparedStatements">最大预编译语句数 / Maximum open prepared statements</param>
    public H2Config(
        string url,
        string name,
        string userName = "sa",
        string password = "",
        IReadOnlyDictionary<string, string>? properties = null,
        int maxTotal = 20,
        int maxIdle = 10,
        int maxOpenPreparedStatements = 100) {
        Url = url;
        Name = name;
        UserName = userName;
        Password = password;
        Properties = properties ?? EmptyProperties;
        MaxTotal = maxTotal;
        MaxIdle = maxIdle;
        MaxOpenPreparedStatements = maxOpenPreparedStatements;
    }

    /// <summary>H2 JDBC URL / H2 JDBC URL.</summary>
    public string Url { get; init; }

    /// <summary>客户端名称 / Client name.</summary>
    public string Name { get; init; }

    /// <summary>用户名 / Username.</summary>
    public string UserName { get; init; }

    /// <summary>密码 / Password.</summary>
    public string Password { get; init; }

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
    public H2ClientKey Key => new(Name);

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
    public static H2Config? FromJson(string json) =>
        string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<H2Config>(json);
}

/// <summary>
/// H2 配置构建器 / H2 configuration builder.
/// </summary>
public sealed class H2ConfigBuilder {
    /// <summary>H2 JDBC URL / H2 JDBC URL.</summary>
    public string? Url { get; set; }

    /// <summary>客户端名称 / Client name.</summary>
    public string? Name { get; set; }

    /// <summary>用户名 / Username.</summary>
    public string UserName { get; set; } = "sa";

    /// <summary>密码 / Password.</summary>
    public string Password { get; set; } = "";

    /// <summary>额外连接属性 / Additional connection properties.</summary>
    public Dictionary<string, string> Properties { get; } = new(StringComparer.Ordinal);

    /// <summary>最大连接数 / Maximum total connections.</summary>
    public int MaxTotal { get; set; } = 20;

    /// <summary>最大空闲连接数 / Maximum idle connections.</summary>
    public int MaxIdle { get; set; } = 10;

    /// <summary>最大预编译语句数 / Maximum open prepared statements.</summary>
    public int MaxOpenPreparedStatements { get; set; } = 100;

    /// <summary>
    /// 构建并校验 H2 配置 / Build and validate an H2 configuration.
    /// </summary>
    /// <returns>配置结果 / Configuration result</returns>
    public Result<H2Config, ErrorCode, Error<ErrorCode>> Build() {
        if (string.IsNullOrWhiteSpace(Url) ||
            !Url.StartsWith("jdbc:h2:", StringComparison.OrdinalIgnoreCase)) {
            return new Failed<H2Config, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "H2 JDBC URL 未设置或无效 / H2 JDBC URL is missing or invalid");
        }
        if (string.IsNullOrWhiteSpace(Name)) {
            return new Failed<H2Config, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "H2 客户端名称未设置 / H2 client name is not set");
        }
        if (MaxTotal <= 0 ||
            MaxIdle < 0 ||
            MaxIdle > MaxTotal ||
            MaxOpenPreparedStatements < 0) {
            return new Failed<H2Config, ErrorCode, Error<ErrorCode>>(
                ErrorCode.IllegalArgument,
                "H2 连接池配置无效 / H2 connection pool settings are invalid");
        }

        return Results.Ok(
            new H2Config(
                url: Url,
                name: Name,
                userName: UserName,
                password: Password,
                properties: new Dictionary<string, string>(Properties, StringComparer.Ordinal),
                maxTotal: MaxTotal,
                maxIdle: MaxIdle,
                maxOpenPreparedStatements: MaxOpenPreparedStatements
            )
        );
    }
}
