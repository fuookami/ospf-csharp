#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Fuookami.Ospf.Framework.Persistence.Expression;
using Fuookami.Ospf.Framework.Plugin.Persistence;
using Fuookami.Ospf.Framework.Plugin.Persistence.H2;
using Fuookami.Ospf.Utils.Error;
using Fuookami.Ospf.Utils.Functional;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Fuookami.Ospf.Framework.Plugin.Tests.Persistence;

/// <summary>
/// H2 配置、方言与仓储行为 / H2 configuration, dialect and repository behaviour.
/// </summary>
public class H2PersistenceTests {
    /// <summary>构建器输出可序列化配置并保留连接属性 / The builder yields a serializable configuration with properties.</summary>
    [Fact]
    public void Build_ShouldProduceTheConfiguredH2Settings() {
        var builder = new H2ConfigBuilder {
            Url = "jdbc:h2:mem:orders",
            Name = "orders",
            UserName = "app",
            Password = "secret",
        };
        builder.Properties["MODE"] = "PostgreSQL";
        builder.MaxTotal = 4;
        builder.MaxIdle = 2;
        builder.MaxOpenPreparedStatements = 40;

        Result<H2Config, ErrorCode, Error<ErrorCode>> result = builder.Build();

        result.IsOk.Should().BeTrue(result.ToString());
        H2Config config = result.Value;
        config.Key.Should().Be(new H2ClientKey("orders"));
        config.Properties.Should().ContainKey("MODE").WhoseValue.Should().Be("PostgreSQL");
        config.MaxTotal.Should().Be(4);
        config.MaxIdle.Should().Be(2);
        config.MaxOpenPreparedStatements.Should().Be(40);

        var roundTripped = H2Config.FromJson(config.ToJson());
        roundTripped.Should().NotBeNull();
        roundTripped!.Url.Should().Be("jdbc:h2:mem:orders");
        roundTripped.Properties["MODE"].Should().Be("PostgreSQL");
    }

    /// <summary>配置错误以 Result 返回，且不回显密码 / Configuration errors are returned as results without echoing the password.</summary>
    [Fact]
    public void Build_ShouldRejectInvalidSettingsWithoutLeakingSecrets() {
        H2ConfigBuilder missingUrl = new() {
            Name = "missing-url",
            Password = "super-secret",
        };
        var missing = (Failed<H2Config, ErrorCode, Error<ErrorCode>>)missingUrl.Build();
        missing.Code.Should().Be(ErrorCode.IllegalArgument);
        missing.Message.Should().NotContain("super-secret");

        H2ConfigBuilder wrongScheme = new() {
            Url = "jdbc:postgresql://localhost/db",
            Name = "wrong-scheme",
        };
        wrongScheme.Build().IsFailed.Should().BeTrue("only the H2 JDBC scheme is accepted");

        H2ConfigBuilder missingName = new() {
            Url = "jdbc:h2:mem:x",
            Name = " ",
        };
        missingName.Build().IsFailed.Should().BeTrue("a client name is required for lookup");

        H2ConfigBuilder badPool = new() {
            Url = "jdbc:h2:mem:x",
            Name = "bad-pool",
            MaxTotal = 2,
            MaxIdle = 3,
        };
        badPool.Build().IsFailed.Should().BeTrue("idle connections cannot exceed the pool total");
    }

    /// <summary>方言引用标识符并生成参数化分页和空值排序 / The dialect quotes identifiers and builds parameterized pagination and null ordering.</summary>
    [Fact]
    public void Dialect_ShouldQuotePaginateAndOrderNulls() {
        H2SqlDialect.QuoteIdentifier("odd\"name").Value.Should().Be("\"odd\"\"name\"");
        var blankIdentifier = (Failed<string, ErrorCode, Error<ErrorCode>>)H2SqlDialect.QuoteIdentifier(" ");
        blankIdentifier.Code.Should().Be(ErrorCode.IllegalArgument);

        SqlFragment page = H2SqlDialect.Pagination(limit: 6, offset: 2).Value;
        page.Sql.Should().Be("LIMIT ? OFFSET ?");
        page.Parameters.Should().Equal(6, 2);
        var negativeLimit = (Failed<SqlFragment, ErrorCode, Error<ErrorCode>>)H2SqlDialect.Pagination(limit: -1, offset: null);
        negativeLimit.Code.Should().Be(ErrorCode.IllegalArgument);

        SqlFragment order = H2SqlDialect.OrderByNulls("\"rank\"", SortDirection.Desc, NullsOrder.First).Value;
        order.Sql.Should().Be("\"rank\" DESC NULLS FIRST");
    }

    /// <summary>仓储基类通过真实 DbContext 完成六种 CRUD / The repository base completes CRUD through a real DbContext.</summary>
    [Fact]
    public async Task Repository_ShouldPerformCrudThroughTheConfiguredContext() {
        await using TestDbContext context = OpenContext();
        var repository = new TestH2Repository(context);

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
    }

    private static TestDbContext OpenContext() {
        DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        var context = new TestDbContext(options);
        context.Database.OpenConnection();
        context.Database.EnsureCreated();
        return context;
    }

    private sealed class TestH2Repository(DbContext context) : H2Repository<TestEntity>(context);
}
