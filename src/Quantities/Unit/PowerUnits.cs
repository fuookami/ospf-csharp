#nullable enable

using Fuookami.Ospf.Math;
using Fuookami.Ospf.Quantities.Dimension;

namespace Fuookami.Ospf.Quantities.Unit;
/// <summary>
/// 功率单位 / Power units.
/// </summary>
public static class PowerUnits {
    /// <summary>瓦特 / Watt (SI derived: J/s).</summary>
    public static readonly PhysicalUnit Watt = new DerivedUnit(
        EnergyUnits.Joule.Divide(SIBaseUnits.Second),
        "watt", "W");
    /// <summary>千瓦 / Kilowatt.</summary>
    public static readonly PhysicalUnit Kilowatt = UnitTagMetadata.With(
        unit: new DerivedUnit(Watt.ScaleMultiply(Scale.Kilo), "kilowatt", "kW"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.SI, UnitAffiliations.MKS, UnitAffiliations.MTS));
    /// <summary>兆瓦 / Megawatt.</summary>
    public static readonly PhysicalUnit Megawatt = new DerivedUnit(Watt.ScaleMultiply(Scale.Mega), "megawatt", "MW");
    /// <summary>毫瓦 / Milliwatt.</summary>
    public static readonly PhysicalUnit Milliwatt = new DerivedUnit(Watt.ScaleMultiply(Scale.Milli), "milliwatt", "mW");
    /// <summary>马力 / Horsepower (1 hp = 745.69987158 W).</summary>
    public static readonly PhysicalUnit Horsepower = UnitTagMetadata.With(
        unit: new DerivedUnit(Watt.ScaleMultiply(Scale.Invoke(745.69987158)), "horsepower", "hp"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Imperial, UnitAffiliations.FPS),
        applicableDomains: UnitTagSets.Create(UnitDomains.MechanicalEngineering));

    // **两种马力差 1.4%，所以符号必须能区分开**：**`hp` 与 `PS` 若混成一个，
    // **"这台设备多少马力"在两种读法下都成立——而选型差 1.4% 就是合格与否。**
    //
    // **The two horsepowers differ by 1.4%, so their symbols have to tell them apart**: **folding `hp` and `PS`
    // into one makes "how many horsepower is this machine" true under both readings — and 1.4% is pass-or-fail
    // in sizing.**

    /// <summary>**焦耳每秒（与瓦特同值，独立成对象）** / Joule per second.</summary>
    /// <remarks>
    /// **与 `AmpereSecond` 同理：数值相同而名字不同，所以必须是独立对象，不能做别名**——
    /// **否则按名字查 `J/s` 会拿到 `"watt"`，符号也跟着错。**
    ///
    /// **Same as `AmpereSecond`: equal value, different name, so it must be its own object rather than an
    /// alias** — **otherwise looking up `J/s` returns "watt", with the wrong symbol.**
    /// </remarks>
    public static readonly PhysicalUnit JoulePerSecond = new DerivedUnit(
        Watt.ScaleMultiply(Scale.Invoke(1)), "joule-per-second", "J/s");

    /// <summary>**牛顿米每秒（与瓦特同值，独立成对象）** / Newton-metre per second.</summary>
    public static readonly PhysicalUnit NewtonMeterPerSecond = new DerivedUnit(
        Watt.ScaleMultiply(Scale.Invoke(1)), "newton-meter-per-second", "N*m/s");

    /// <summary>**公制马力（735.49875 W，符号 PS）** / Metric horsepower, symbol PS.</summary>
    /// <remarks>
    /// **常见写法取整 735，这里用 735.49875**——**两者差 0.07%，而整 735 是常见的工程近似。**
    /// **用精确值是为了让它与机械马力（745.69987158）的比值可判据化。**
    ///
    /// **The common form uses a round 735; this uses 735.49875** — **0.07% apart, with the round value a common
    /// engineering approximation.** **The exact value makes the ratio against mechanical horsepower checkable.**
    /// </remarks>
    public static readonly PhysicalUnit MetricHorsepower = UnitTagMetadata.With(
        unit: new DerivedUnit(Watt.ScaleMultiply(Scale.Invoke(735.49875)), "metric horsepower", "PS"),
        affiliations: UnitTagSets.Create(UnitAffiliations.Metric, UnitAffiliations.Traditional),
        applicableDomains: UnitTagSets.Create(UnitDomains.MechanicalEngineering));

    /// <summary>**英制马力入口，与 `Horsepower` 同值同名** / UK horsepower entry, equal to `Horsepower`.</summary>
    /// <remarks>
    /// **550 ft·lbf/s 就是 745.69987158 W**，所以这个入口直接指向机械马力那一个定义——
    /// **另立一个对象只会多出一份可以各自漂移的数值。**
    ///
    /// **550 ft·lbf/s is 745.69987158 W**, so this entry points at the one mechanical definition —
    /// **a second object would only add another value free to drift on its own.**
    /// </remarks>
    public static readonly PhysicalUnit UKHorsepower = Horsepower;

    private sealed class DerivedUnit : DerivedPhysicalUnit {
        private readonly PhysicalUnit _inner;
        private readonly string _name;
        private readonly string _symbol;
        public DerivedUnit(PhysicalUnit inner, string name, string symbol) : base(inner) { _inner = inner; _name = name; _symbol = symbol; }
        public override string Name => _name;
        public override string Symbol => _symbol;
        public override DerivedQuantity Quantity => _inner.Quantity;
        public override UnitConversionRule ConversionRule => _inner.ConversionRule;
    }
}
