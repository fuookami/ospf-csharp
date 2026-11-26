#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;
using Microsoft.EntityFrameworkCore;

namespace Fuookami.Ospf.Framework.Plugin.Persistence.DuckDB;

/// <summary>
/// DuckDB EF Core 仓储基类 / DuckDB EF Core repository base class.
/// </summary>
/// <remarks>
/// 仓储只消费调用方配置好的 <see cref="DbContext"/>，不内置 DuckDB 提供程序选择逻辑。
/// The repository consumes a caller-configured <see cref="DbContext"/> and chooses no DuckDB provider itself.
/// </remarks>
/// <typeparam name="T">实体类型 / Entity type</typeparam>
public abstract class DuckDbRepository<T> : IRepository<T> where T : class {
    /// <summary>EF Core 数据库上下文 / EF Core database context.</summary>
    protected DbContext Context { get; }

    /// <summary>实体 DbSet / Entity DbSet.</summary>
    protected DbSet<T> Set { get; }

    /// <summary>
    /// 构造函数 / Constructor.
    /// </summary>
    /// <param name="context">EF Core 数据库上下文 / EF Core database context</param>
    protected DuckDbRepository(DbContext context) {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Set = context.Set<T>();
    }

    /// <inheritdoc />
    public virtual async Task<Result<T?, ErrorCode, Error<ErrorCode>>> FindByIdAsync(
        object id,
        CancellationToken cancellationToken = default) {
        try {
            T? entity = await Set.FindAsync(new[] { id }, cancellationToken);
            return Results.Ok<T?>(entity);
        }
        catch (Exception ex) {
            return new Failed<T?, ErrorCode, Error<ErrorCode>>(
                ErrorCode.DataNotFound, $"DuckDB FindById failed: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public virtual async Task<Result<IReadOnlyList<T>, ErrorCode, Error<ErrorCode>>> FindAllAsync(
        CancellationToken cancellationToken = default) {
        try {
            List<T> results = await Set.ToListAsync(cancellationToken);
            return Results.Ok<IReadOnlyList<T>>(results);
        }
        catch (Exception ex) {
            return new Failed<IReadOnlyList<T>, ErrorCode, Error<ErrorCode>>(
                ErrorCode.ApplicationError, $"DuckDB FindAll failed: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public virtual async Task<Result<Success, ErrorCode, Error<ErrorCode>>> InsertAsync(
        T entity,
        CancellationToken cancellationToken = default) {
        try {
            Set.Add(entity);
            await Context.SaveChangesAsync(cancellationToken);
            return Results.OkInstance;
        }
        catch (Exception ex) {
            return new Failed<Success, ErrorCode, Error<ErrorCode>>(
                ErrorCode.ApplicationFailed, $"DuckDB Insert failed: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public virtual async Task<Result<Success, ErrorCode, Error<ErrorCode>>> InsertManyAsync(
        IEnumerable<T> entities,
        CancellationToken cancellationToken = default) {
        try {
            Set.AddRange(entities);
            await Context.SaveChangesAsync(cancellationToken);
            return Results.OkInstance;
        }
        catch (Exception ex) {
            return new Failed<Success, ErrorCode, Error<ErrorCode>>(
                ErrorCode.ApplicationFailed, $"DuckDB InsertMany failed: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public virtual async Task<Result<long, ErrorCode, Error<ErrorCode>>> UpdateAsync(
        T entity,
        CancellationToken cancellationToken = default) {
        try {
            Set.Update(entity);
            int affected = await Context.SaveChangesAsync(cancellationToken);
            return Results.Ok((long)affected);
        }
        catch (Exception ex) {
            return new Failed<long, ErrorCode, Error<ErrorCode>>(
                ErrorCode.ApplicationFailed, $"DuckDB Update failed: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public virtual async Task<Result<Success, ErrorCode, Error<ErrorCode>>> DeleteAsync(
        object id,
        CancellationToken cancellationToken = default) {
        try {
            T? entity = await Set.FindAsync(new[] { id }, cancellationToken);
            if (entity is null) {
                return new Failed<Success, ErrorCode, Error<ErrorCode>>(
                    ErrorCode.DataNotFound, $"Entity with id {id} not found");
            }
            Set.Remove(entity);
            await Context.SaveChangesAsync(cancellationToken);
            return Results.OkInstance;
        }
        catch (Exception ex) {
            return new Failed<Success, ErrorCode, Error<ErrorCode>>(
                ErrorCode.ApplicationFailed, $"DuckDB Delete failed: {ex.Message}");
        }
    }
}
