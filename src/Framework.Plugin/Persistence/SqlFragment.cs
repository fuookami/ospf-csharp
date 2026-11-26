#nullable enable

using System.Collections.Generic;

namespace Fuookami.Ospf.Framework.Plugin.Persistence;

/// <summary>
/// 参数化 SQL 片段 / Parameterized SQL fragment.
/// </summary>
/// <remarks>
/// 标量值通过 <paramref name="Parameters"/> 绑定，<paramref name="Sql"/> 只承载 SQL 结构。
/// Scalar values are bound through <paramref name="Parameters"/>; <paramref name="Sql"/> carries SQL structure only.
/// </remarks>
/// <param name="Sql">SQL 文本 / SQL text</param>
/// <param name="Parameters">绑定参数 / Bound parameters</param>
public sealed record SqlFragment(
    string Sql,
    IReadOnlyList<object?> Parameters);
