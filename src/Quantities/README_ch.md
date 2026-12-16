# Quantities

[English](README.md)

`Fuookami.Ospf.Quantities` 提供强类型物理量、单位换算、量纲分析和单位制。

## 命名空间

| 命名空间 | 内容 |
| --- | --- |
| `Fuookami.Ospf.Quantities.Dimension` | `Dimensions`、`Dims`、`DerivedQuantity`、`QuantityDomain` |
| `Fuookami.Ospf.Quantities.Quantity` | `Quantity<V>`、`QuantityOperators`、`DurationExtensions` |
| `Fuookami.Ospf.Quantities.Symbol` | `SymbolQuantity`、`DimensionedSymbol`、`SymbolDimensionRegistry` |
| `Fuookami.Ospf.Quantities.Geometry` | `QuantityBox2`、`QuantityBox3`、`QuantityCuboid3`、`QuantityCylinder3`、`QuantityPlacement3` |
| `Fuookami.Ospf.Quantities.Unit` | `PhysicalUnit`、`UnitAffiliation`、`UnitDomainTag`、`IUnitSystem`、`UnitSystemBuilder`、预定义单位 |

## 单位归属与适用领域标签

单位可以带两组描述性标签。`PhysicalUnit.Affiliations` 记录单位所属的单位体系。`PhysicalUnit.ApplicableDomains` 记录单位的常见使用领域。

标签只用于描述。它们不改变换算结果、单位相等性、量纲或数值。单位乘除会按下表合成标签。

### 标签类型

| 类型 | 属性 | 内置示例 |
| --- | --- | --- |
| `UnitAffiliation(string Id)` | `PhysicalUnit.Affiliations` | `UnitAffiliations.Metric` |
| `UnitDomainTag(string Id)` | `PhysicalUnit.ApplicableDomains` | `UnitDomains.Nautical` |

两个类型都是带 `string Id` 的 sealed record。两个属性都是 `IReadOnlySet<T>`，默认返回空集合。

空集合表示该单位尚未记录归属或领域，不代表已经证明不存在归属或领域。

`PhysicalUnit.Domain` 是另一个属性。它表示取值域，取值是 `QuantityDomain.Continuous` 或 `QuantityDomain.Discrete`，不是适用领域标签。

允许使用自定义标识符。两个 `Id` 相同的标签相等，比较区分大小写。建议给自定义标识符加本地命名空间，例如 `my-org:laboratory-standard`，避免冲突。

### 仅用于描述

`PhysicalUnit.Equals` 比较 `Quantity`、`ConversionRule` 和 `Domain`。`QuantityUnit` 是例外：它比较 `Name` 和 `Symbol`。两种比较都不使用归属和适用领域。换算使用量纲、比例以及仿射单位的偏移量。标签不同的两个单位可以按相同方式换算，标签相同的两个单位也可以有不同的比例。

### 组合规则

| 运算 | 归属 | 适用领域 |
| --- | --- | --- |
| `ScaleMultiply`、`ScaleDivide`、`Multiply(int)`、`Multiply(double)` | 保留 | 保留 |
| `Multiply(PhysicalUnit)`、`Divide(PhysicalUnit)` | 交集 | 并集 |
| 正指数 `Pow(int)` | 保留 | 保留 |
| `Pow(0)` | 空集合，结果是 `NoneUnit.Instance` | 空集合 |
| 负指数 `Pow(int)`、`Reciprocal()` | 保留 | 保留 |

缩放运算和单位运算符遇到仿射单位时抛出 `InvalidOperationException`，例如 `TemperatureUnits.Celsius`。换算仿射单位时使用 `PhysicalUnit.ConvertValue` 或 `Quantity<V>.To`。

### 温度点与温差

单位除换算规则外还有角色。`PhysicalUnit.IsPoint` 为 `true` 表示测量点，为 `false` 表示差值。默认值是 `IsAffine`，所以仿射单位默认就是点，除非它覆写该属性。摄氏度、华氏度、开尔文和兰氏度都是点：前两个是仿射点，后两个是覆写 `IsPoint` 的线性点。

`unit.LinearDifferenceUnit()` 去掉偏移量并返回一个 **独立的** 线性差值单位，其 `IsPoint = false`。它保留比例、量纲、取值域和两组标签，名称写成 `delta(原符号)`。本身已经是差值的线性单位原样返回。`TemperatureUnits` 提供 `DeltaKelvin`、`DeltaCelsius`、`DeltaFahrenheit` 和 `DeltaRankine`，四个都是独立差值单位，包括此前只是别名的开尔文和兰氏条目。1 °C 的温差等于 1 ΔK，1 °F 的温差等于 5/9 ΔK。

点只能换算到点，差值只能换算到差值。`Quantity<V>.To`、`PhysicalUnit.CanConvertTo`、`ConvertValue` 和 `PhysicalUnit.To` 都会拒绝角色不匹配，因此 `300 K → ΔK` 与 `20 Δ°C → °C` 都返回 `Failed` 或 `null`。开尔文点与兰氏点可以互转，四个差值单位之间也可以互转。

`Flt64`、`FltX`、`Int64`、`UInt64`、`IntX` 和 `UIntX` 物理量都遵循下面的角色规则：

| 运算 | 结果 |
| --- | --- |
| 点 − 点 | 使用左操作数比例及标签的差值单位 |
| 点 + 差值、差值 + 点、点 − 差值 | 点 |
| 差值 + 差值、差值 − 差值 | 差值 |
| 点 + 点、差值 − 点 | `Failed` |

例如，30 °C − 10 °C 得到差值 20 Δ°C，可换算为 36 Δ°F；把这个差值加到 10 °C 上得到 30 °C。点到差值的比较与取极值同样失败（`AreEqual` 返回 `false`，`PartialCompare`、`LessThan` 等返回 `null`，`QuantityMinMax` 返回 `Failed`）。

`Quantity<V>.Multiply`、`MultiplyScalar`、`Divide` 和 `DivideScalar` 保持不可失败的签名，尚未感知角色。温度点放到乘积里没有意义，调用方不得对点量做乘除；单位层的 `IsAffine` 限制仍会拒绝仿射单位，但开尔文、兰氏这类线性点仍会通过。

### 整数精确换算与运算

整数物理量不经浮点中转。`Int64`、`UInt64`、`IntX` 和 `UIntX` 用 `BigInteger` 有理数表示单位比例和偏移量，所以 `1000 m → 1 km` 成功，而 `1 m → km` 失败：整数物理量只有在结果恰好是同类型整数时才换算成功，绝不截断或溢出。`long.MaxValue m → nm` 和 `5 UInt64 − 7 UInt64` 都返回 `Failed`，不会回绕。

比例指数超出支持范围、或比例因子无法精确读取时，换算返回失败而不是抛异常。精确路径也只信任落在 2^53−1 以内且本身是整数的 `RtnX` 分子分母，因为 C# 的 `RtnX` 是 double 实现。

仿射偏移量通过 `UnitConversionRule.Affine.ExactOffset` 携带精确有理数，因此 `0 °C → 32 °F` 对整数族同样精确。`Int64` 与 `UInt64` 的温度点/温差运算与浮点规则一致，结果沿用左操作数的比例，且不会静默丢掉小数部分。

整数比较按标准单位值比较，而不是先换算到同一单位，因此 `1 Δ°F` 正确小于 `1 Δ°C`——即使 1 °F 不是整数个摄氏度。

### `NoneUnit` 的中性

`NoneUnit.Instance` 是无量纲单位，两个标签集合都是空集合。在 `Multiply` 和 `Divide` 中，这个单例是归属的中性元素。包含 `NoneUnit.Instance` 的一对单位保留另一方的归属。适用领域照常取并集，空集合不会增加内容。

只有这个单例是中性元素，判断使用引用。无量纲的 `AnonymousPhysicalUnit` 或 `QuantityUnit` 是普通单位，会参与归属交集。

`Pow(0)` 返回 `NoneUnit.Instance`。结果不携带标签。

### 继承与覆写

`DerivedPhysicalUnit` 复制它所基于的单位的标签。构造时传入 `affiliations` 或 `applicableDomains` 可以替换对应集合，传入 `null` 表示继承。覆写替换整个集合，不与继承值合并。

`AnonymousPhysicalUnit` 和 `QuantityUnit` 默认使用空标签，除非传入集合。

```csharp
using System.Collections.Generic;
using Fuookami.Ospf.Math;
using Fuookami.Ospf.Quantities.Dimension;
using Fuookami.Ospf.Quantities.Unit;

bool isMetric = SIBaseUnits.Meter.Affiliations.Contains(UnitAffiliations.Metric);
bool isNautical = LengthUnits.NauticalMile.ApplicableDomains.Contains(UnitDomains.Nautical);

var customAffiliation = new UnitAffiliation("my-org:laboratory-standard");
var customDomain = new UnitDomainTag("my-org:quality-control");

PhysicalUnit surveyFoot = new AnonymousPhysicalUnit(
    quantity: Dimensions.Length,
    conversionRule: new UnitConversionRule.Linear(Scale.Invoke(0.3048)),
    name: "survey foot",
    symbol: "ft_survey",
    affiliations: new HashSet<UnitAffiliation> { UnitAffiliations.USSurvey },
    applicableDomains: new HashSet<UnitDomainTag> { UnitDomains.Surveying });
```

内置单位同时使用两组标签。`SIBaseUnits.Bit` 带 `IEC`，不带其他归属。`SIBaseUnits.Meter` 带 `Metric`、`SI`、`MKS` 和 `MTS`。`LengthUnits.NauticalMile` 不带归属，带 `Nautical`、`Maritime`、`Navigation` 和 `Aviation` 四个领域。

```csharp
PhysicalUnit centimeter = SIBaseUnits.Meter.ScaleMultiply(Scale.Centi);
// 归属：Metric、SI、MKS、MTS。缩放保留两组标签。

PhysicalUnit nauticalMilePerHour = LengthUnits.NauticalMile.Divide(TimeUnits.Hour);
// 归属：空集合，因为 NauticalMile 与 Hour 没有共同归属。
// 适用领域：Nautical、Maritime、Navigation、Aviation。
```

### 单位制的归属上限

`IUnitSystem.DerivedUnitAffiliations` 限制单位制自动推导单位时保留的归属。`null` 表示不限制。集合与基本单位的共同归属取交集。空集合清除推导单位的归属。

`GetStandardUnit` 发现 `StandardUnits` 中有显式单位时原样返回，因此显式提供的单位保留自己的标签，不受上限影响。基本量纲原样返回配置的基本单位。其他情况下单位制开始推导：先对基本单位的归属取交集，对适用领域取并集，最后应用 `DerivedUnitAffiliations`。推导结果是 `AnonymousPhysicalUnit`，单位制把它写入 `DerivedCache`。

`SI.Instance.StandardUnits` 包含与 Kotlin 相同的显式条目：长度、质量、时间、电流、物质的量和平面角六个基本量纲，以及面积、体积、频率、力、压强、能量、电压、电荷、电容和电阻。查询这些条目会返回有名称的内置单位及其标签。

```csharp
IUnitSystem system = new UnitSystemBuilder("metric-only")
    .AddBaseUnit(Dims.L, SIBaseUnits.Meter)
    .AddBaseUnit(Dims.M, SIBaseUnits.Kilogram)
    .AddBaseUnit(Dims.T, SIBaseUnits.Second)
    .WithDerivedUnitAffiliations(new HashSet<UnitAffiliation> { UnitAffiliations.Metric })
    .Build();
```

`WithDerivedUnitAffiliations` 接受同样的三种状态。`null` 取消限制，空集合清除推导归属。

预定义单位制显式设置上限。

| 单位制 | `DerivedUnitAffiliations` |
| --- | --- |
| `SI.Instance` | `Metric`、`SI` |
| `MKS.Instance` | `Metric`、`SI`、`MKS` |
| `CGS.Instance` | `Metric`、`CGS` |

CGS 的上限影响推导单位，不影响换算。`LengthUnits.Centimeter` 和 `MassUnits.Gram` 带 `Metric`、`SI` 和 `CGS`，`SIBaseUnits.Second` 带 `Metric`、`SI`、`MKS`、`CGS` 和 `MTS`。CGS 单位制从这三个基本单位推导力单位时，共同归属是 `Metric`、`SI` 和 `CGS`，上限把结果缩减为 `Metric` 和 `CGS`。厘米和克带 SI 前缀这一事实不会让 CGS 力单位获得 SI 标签。

### Kotlin 与 C# 单位定义

两边统一使用 `Horsepower` 表示机械马力（745.69987158 W，`hp`），使用 `MetricHorsepower` 表示公制马力（735.49875 W，`PS`）。`UKHorsepower` 是机械马力的等价入口。Kotlin 原来的 735 W 和 550 W 定义已修正，依赖旧值的调用方需要考虑数值变化。Mach 统一使用 `Ma`，保留既有的 340.3 m/s 参考速度。两边温标符号统一为 `°C`、`°F` 和 `°R`。

### 内置注册表

`UnitAffiliations` 包含 27 个归属。

| `UnitAffiliations` | `Id` | `UnitAffiliations` | `Id` |
| --- | --- | --- | --- |
| `Metric` | `metric` | `SI` | `si` |
| `IEC` | `iec` | `MKS` | `mks` |
| `MKSA` | `mksa` | `CGS` | `cgs` |
| `MTS` | `mts` | `FPS` | `fps` |
| `TechnicalMetric` | `technical-metric` | `GravitationalMetric` | `gravitational-metric` |
| `Imperial` | `imperial` | `USCustomary` | `us-customary` |
| `USSurvey` | `us-survey` | `Avoirdupois` | `avoirdupois` |
| `Troy` | `troy` | `SICompatible` | `si-compatible` |
| `Natural` | `natural` | `Atomic` | `atomic` |
| `Planck` | `planck` | `Stoney` | `stoney` |
| `Hartree` | `hartree` | `Rydberg` | `rydberg` |
| `Gaussian` | `gaussian` | `CGSElectrostatic` | `cgs-electrostatic` |
| `CGSElectromagnetic` | `cgs-electromagnetic` | `HeavisideLorentz` | `heaviside-lorentz` |
| `Traditional` | `traditional` | | |

`UnitDomains` 包含 45 个领域。

| `UnitDomains` | `Id` | `UnitDomains` | `Id` |
| --- | --- | --- | --- |
| `Nautical` | `nautical` | `Maritime` | `maritime` |
| `Navigation` | `navigation` | `Aviation` | `aviation` |
| `Surveying` | `surveying` | `Geodesy` | `geodesy` |
| `Cartography` | `cartography` | `Astronomy` | `astronomy` |
| `Astrophysics` | `astrophysics` | `Spaceflight` | `spaceflight` |
| `Jewelry` | `jewelry` | `Cooking` | `cooking` |
| `FoodIndustry` | `food-industry` | `Nutrition` | `nutrition` |
| `Agriculture` | `agriculture` | `Commerce` | `commerce` |
| `InformationTechnology` | `information-technology` | `Telecommunications` | `telecommunications` |
| `ElectricalEngineering` | `electrical-engineering` | `MechanicalEngineering` | `mechanical-engineering` |
| `CivilEngineering` | `civil-engineering` | `Construction` | `construction` |
| `Manufacturing` | `manufacturing` | `Mining` | `mining` |
| `Transportation` | `transportation` | `Automotive` | `automotive` |
| `Chemistry` | `chemistry` | `Medicine` | `medicine` |
| `Pharmacology` | `pharmacology` | `Meteorology` | `meteorology` |
| `Hydrology` | `hydrology` | `Geophysics` | `geophysics` |
| `Physics` | `physics` | `Laboratory` | `laboratory` |
| `Optics` | `optics` | `Photometry` | `photometry` |
| `Acoustics` | `acoustics` | `Energy` | `energy` |
| `Thermodynamics` | `thermodynamics` | `Textile` | `textile` |
| `Printing` | `printing` | `Sports` | `sports` |
| `Photography` | `photography` | `Computing` | `computing` |
| `Historical` | `historical` | | |

`SICompatible` 表示与 SI 并用的非 SI 单位及其组合，不表示 SI 单位。十进制前缀或能够换算到 SI 单位，也不代表属于 SI。信息单位带 `IEC`，即使本包把 `SIBaseUnits.Bit` 选作信息量的标准单位。

## 验证

```bash
dotnet test tests/Quantities.Tests/Quantities.Tests.csproj -c Release
```

`tests/Quantities.Tests` 中的既有测试覆盖量纲检查和单位换算。上面的命令用于运行测试；本次迁移只进行了编译验证，没有执行测试。
