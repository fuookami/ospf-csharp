#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Fuookami.Ospf.Framework.Persistence.Expression;
using Fuookami.Ospf.Framework.Plugin.Persistence;
using Fuookami.Ospf.Framework.Plugin.Persistence.DuckDB;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Fuookami.Ospf.Framework.Plugin.Tests.Persistence;

/// <summary>
/// DuckDB 配置、URL、方言与仓储行为 / DuckDB configuration, URL, dialect and repository behaviour.
/// </summary>
public class DuckDbPersistenceTests {
    /// <summary>文件路径与内存标识被转换为可连接的 JDBC URL / Paths and memory markers become connectable JDBC URLs.</summary>
    [Fact]
    public void Normalize_ShouldApplyDuckDbUrlRules() {
        DuckDbUrl.Normalize(@"data\analytics.duckdb", "analytics").Value
            .Should().Be("jdbc:duckdb:data/analytics.duckdb");
        DuckDbUrl.Normalize(":memory:", "probe").Value
            .Should().Be("jdbc:duckdb::memory:probe");
        DuckDbUrl.Normalize("jdbc:duckdb", "named-memory").Value
            .Should().Be("jdbc:duckdb::memory:named-memory");
        DuckDbUrl.Normalize("jdbc:duckdb:;threads=4", "named memory")
            .Value.Should().Be("jdbc:duckdb::memory:named_memory;threads=4");
        DuckDbUrl.Normalize("jdbc:duckdb:data/analytics.duckdb;threads=4", "ignored")
            .Value.Should().Be("jdbc:duckdb:data/analytics.duckdb;threads=4");

        DuckDbUrl.Normalize(" ", "probe").IsFailed.Should().BeTrue("a blank path cannot become a database");
        DuckDbUrl.Normalize("data/x.duckdb", " ").IsFailed.Should().BeTrue("a client name is required");
    }

    /// <summary>构建器校验 DuckDB 配置并保留属性 / The builder validates DuckDB settings and keeps properties.</summary>
    [Fact]
    public void Build_ShouldProduceTheConfiguredDuckDbSettings() {
        var builder = new DuckDbConfigBuilder {
            Url = "data/analytics.duckdb",
            Name = "analytics",
            MaxTotal = 4,
            MaxIdle = 4,
        };
        builder.Properties["threads"] = "2";

        Result<DuckDbConfig, ErrorCode, Error<ErrorCode>> result = builder.Build();

        result.IsOk.Should().BeTrue(result.ToString());
        DuckDbConfig config = result.Value;
        config.Key.Should().Be(new DuckDbClientKey("analytics"));
        config.Properties["threads"].Should().Be("2");
        config.ResolveJdbcUrl().Value.Should().Be("jdbc:duckdb:data/analytics.duckdb");

        var roundTripped = DuckDbConfig.FromJson(config.ToJson());
        roundTripped.Should().NotBeNull();
        roundTripped!.Name.Should().Be("analytics");
        roundTripped.Properties["threads"].Should().Be("2");
    }

    /// <summary>配置错误以 Result 返回 / Configuration errors are returned as results.</summary>
    [Fact]
    public void Build_ShouldRejectInvalidDuckDbSettings() {
        var missingUrl = (Failed<DuckDbConfig, ErrorCode, Error<ErrorCode>>)
            new DuckDbConfigBuilder { Name = "missing-url" }.Build();
        missingUrl.Code.Should().Be(ErrorCode.IllegalArgument);

        var missingName = (Failed<DuckDbConfig, ErrorCode, Error<ErrorCode>>)
            new DuckDbConfigBuilder { Url = "x.duckdb", Name = " " }.Build();
        missingName.Code.Should().Be(ErrorCode.IllegalArgument);

        var badPool = new DuckDbConfigBuilder {
            Url = "x.duckdb",
            Name = "bad-pool",
            MaxTotal = 0,
        };
        badPool.Build().IsFailed.Should().BeTrue("the pool total must be positive");
    }

    /// <summary>方言引用标识符并生成参数化分页和空值排序 / The dialect quotes identifiers and builds parameterized pagination and null ordering.</summary>
    [Fact]
    public void Dialect_ShouldQuotePaginateAndOrderNulls() {
        DuckDbSqlDialect.QuoteIdentifier("odd\"name").Value.Should().Be("\"odd\"\"name\"");
        var blankIdentifier = (Failed<string, ErrorCode, Error<ErrorCode>>)DuckDbSqlDialect.QuoteIdentifier(" ");
        blankIdentifier.Code.Should().Be(ErrorCode.IllegalArgument);

        SqlFragment page = DuckDbSqlDialect.Pagination(limit: 6, offset: 2).Value;
        page.Sql.Should().Be("LIMIT ? OFFSET ?");
        page.Parameters.Should().Equal(6, 2);

        SqlFragment offsetOnly = DuckDbSqlDialect.Pagination(limit: null, offset: 2).Value;
        offsetOnly.Sql.Should().Be("OFFSET ?");
        var negativeOffset = (Failed<SqlFragment, ErrorCode, Error<ErrorCode>>)DuckDbSqlDialect.Pagination(limit: null, offset: -1);
        negativeOffset.Code.Should().Be(ErrorCode.IllegalArgument);

        SqlFragment order = DuckDbSqlDialect.OrderByNulls("\"rank\"", SortDirection.Desc, NullsOrder.First).Value;
        order.Sql.Should().Be("\"rank\" DESC NULLS FIRST");
    }

    /// <summary>配置被翻译为 DuckDB.NET 连接串 / The configuration is translated into a DuckDB.NET connection string.</summary>
    [Fact]
    public void ToConnectionString_ShouldTranslateJdbcUrlsAndProperties() {
        DuckDbConfig file = Config("data/analytics.duckdb", "analytics");
        DuckDbEfCore.ToConnectionString(file).Value.Should().Be("Data Source=data/analytics.duckdb");

        DuckDbConfig memory = Config(":memory:", "named-memory");
        DuckDbEfCore.ToConnectionString(memory).Value.Should().Be("Data Source=:memory:",
            "DuckDB.NET has no name-scoped in-memory database, so the label cannot survive translation");

        var withOptions = new DuckDbConfigBuilder {
            Url = "jdbc:duckdb:data/analytics.duckdb;threads=4",
            Name = "analytics",
        };
        withOptions.Properties["memory_limit"] = "1GB";
        DuckDbConfig configured = withOptions.Build().Value;
        DuckDbEfCore.ToConnectionString(configured).Value
            .Should().Be("Data Source=data/analytics.duckdb;threads=4;memory_limit=1GB");

        var injected = new DuckDbConfigBuilder { Url = "data/analytics.duckdb", Name = "analytics" };
        injected.Properties["threads"] = "4;Mode=ReadOnly";
        DuckDbEfCore.ToConnectionString(injected.Build().Value).IsFailed
            .Should().BeTrue("a property value must not smuggle extra connection string options");
    }

    /// <summary>仓储基类通过真实 DuckDB 文件完成六种 CRUD / The repository base completes CRUD through a real DuckDB file.</summary>
    [Fact]
    public async Task Repository_ShouldPerformCrudThroughTheConfiguredContext() {
        string directory = CreateTempDirectory();
        try {
            string file = Path.Combine(directory, "crud.duckdb");
            await using TestDbContext context = Open(file);
            var repository = new TestDuckDbRepository(context);

            var entity = new TestEntity { Id = 1, Name = "first", Value = 10 };
            (await repository.InsertAsync(entity)).IsOk.Should().BeTrue();
            (await repository.FindByIdAsync(1)).Value!.Name.Should().Be("first");
            (await repository.FindAllAsync()).Value.Should().HaveCount(1);

            context.ChangeTracker.Clear();
            entity.Name = "second";
            (await repository.UpdateAsync(entity)).Value.Should().Be(1L);
            context.ChangeTracker.Clear();
            (await repository.FindByIdAsync(1)).Value!.Name.Should().Be("second");

            (await repository.InsertManyAsync(new[] {
                new TestEntity { Id = 2, Name = "a", Value = 2 },
                new TestEntity { Id = 3, Name = "b", Value = 3 },
            })).IsOk.Should().BeTrue();
            (await repository.FindAllAsync()).Value.Select(item => item.Name)
                .Should().BeEquivalentTo(new[] { "second", "a", "b" });

            (await repository.DeleteAsync(2)).IsOk.Should().BeTrue();
            (await repository.DeleteAsync(99)).IsFailed.Should().BeTrue("a missing key is reported, not silently ignored");
        } finally {
            DeleteTempDirectory(directory);
        }
    }

    /// <summary>**关掉连接后仍然读得到** / Still readable after the connection is closed.</summary>
    /// <remarks>
    /// 同一个上下文里写和读证明的对象没被改坏；这里释放第一个上下文再开新的，
    /// 只有真的落到 DuckDB 文件里的行才会被第二次读到。
    ///
    /// Writing and reading inside one context proves the object was not mangled; this disposes the first context
    /// and opens a new one, so only rows that really reached the DuckDB file are visible again.
    /// </remarks>
    [Fact]
    public async Task WhatWasWritten_ShouldSurviveAClosedConnection() {
        string directory = CreateTempDirectory();
        try {
            string file = Path.Combine(directory, "round-trip.duckdb");
            await using (TestDbContext first = Open(file)) {
                var repository = new TestDuckDbRepository(first);
                Result<Success, ErrorCode, Error<ErrorCode>> inserted =
                    await repository.InsertAsync(new TestEntity { Id = 7, Name = "written", Value = 70 });
                inserted.IsFailed.Should().BeFalse("the insert has to succeed before anything can be read back: " + inserted);
            }

            await using (TestDbContext second = Open(file)) {
                var repository = new TestDuckDbRepository(second);
                Result<TestEntity?, ErrorCode, Error<ErrorCode>> found = await repository.FindByIdAsync(7);
                found.IsFailed.Should().BeFalse("reading the row back must not fail: " + found);
                found.Value.Should().NotBeNull("the row has to be in the file, not in memory that died with the first context");
                found.Value!.Name.Should().Be("written");
                found.Value.Value.Should().Be(70);
            }
        } finally {
            DeleteTempDirectory(directory);
        }
    }

    private static DuckDbConfig Config(string url, string name) {
        Result<DuckDbConfig, ErrorCode, Error<ErrorCode>> built = new DuckDbConfigBuilder {
            Url = url,
            Name = name,
        }.Build();
        built.IsOk.Should().BeTrue(built.ToString());
        return built.Value;
    }

    private static TestDbContext Open(string file) {
        var builder = new DbContextOptionsBuilder<TestDbContext>();
        Result<Success, ErrorCode, Error<ErrorCode>> wired = DuckDbEfCore.Configure(builder, Config(file, "tests"));
        wired.IsFailed.Should().BeFalse("the DuckDB provider has to accept the translated connection string: " + wired);
        var context = new TestDbContext(builder.Options);
        context.Database.EnsureCreated();
        return context;
    }

    private static string CreateTempDirectory() {
        string directory = Path.Combine(Path.GetTempPath(), "ospf-duckdb-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void DeleteTempDirectory(string directory) {
        if (Directory.Exists(directory)) {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class TestDuckDbRepository(DbContext context) : DuckDbRepository<TestEntity>(context);
}
