using ShiftLog.Web.Domain;

namespace ShiftLog.Tests;

public class ReadingEvaluatorTests
{
    private static readonly List<OperatingLimit> Limits =
    [
        new() { Parameter = Parameter.SteamPressureKPa, Low = 690, High = 965 },
        new() { Parameter = Parameter.DrumLevelPercent, Low = 35, High = 65 },
        new() { Parameter = Parameter.ConductivityUsCm, High = 3500 },
    ];

    private static Reading Normal() => new()
    {
        SteamPressureKPa = 850, DrumLevelPercent = 50, FeedwaterTempC = 105,
        StackTempC = 190, FlueO2Percent = 3.5, ConductivityUsCm = 2500,
    };

    [Fact]
    public void Readings_inside_every_band_have_no_excursions()
    {
        Assert.Empty(ReadingEvaluator.Evaluate(Normal(), Limits));
    }

    [Fact]
    public void Low_water_is_flagged_below_the_low_limit()
    {
        var r = Normal();
        r.DrumLevelPercent = 20;

        var e = Assert.Single(ReadingEvaluator.Evaluate(r, Limits));
        Assert.Equal(Parameter.DrumLevelPercent, e.Parameter);
        Assert.Equal(ExcursionKind.BelowLow, e.Kind);
        Assert.Equal(35, e.Limit);
    }

    [Fact]
    public void A_value_exactly_on_a_limit_is_still_normal()
    {
        var r = Normal();
        r.SteamPressureKPa = 965;
        r.DrumLevelPercent = 35;

        Assert.Empty(ReadingEvaluator.Evaluate(r, Limits));
    }

    [Fact]
    public void Open_ended_limit_only_checks_its_one_side()
    {
        var r = Normal();
        r.ConductivityUsCm = 0;
        Assert.Empty(ReadingEvaluator.Evaluate(r, Limits));

        r.ConductivityUsCm = 4000;
        Assert.Equal(ExcursionKind.AboveHigh, Assert.Single(ReadingEvaluator.Evaluate(r, Limits)).Kind);
    }

    [Fact]
    public void Several_bad_values_are_all_reported()
    {
        var r = Normal();
        r.SteamPressureKPa = 1000;
        r.DrumLevelPercent = 80;

        Assert.Equal(2, ReadingEvaluator.Evaluate(r, Limits).Count);
    }

    [Fact]
    public void Excursion_message_reads_like_a_log_entry()
    {
        var e = new Excursion(Parameter.DrumLevelPercent, 20, 35, ExcursionKind.BelowLow);
        Assert.Equal("Water level 20 % glass is below the low limit of 35", e.Describe());
    }

    [Fact]
    public void A_shift_cannot_close_without_readings_or_a_cutoff_test()
    {
        var problems = ReadingEvaluator.CloseProblems(new ShiftLogEntry());
        Assert.Contains(problems, p => p.Contains("readings"));
        Assert.Contains(problems, p => p.Contains("low-water cutoff"));
    }

    [Fact]
    public void A_complete_shift_has_no_close_problems()
    {
        var s = new ShiftLogEntry { LowWaterCutoffTested = true, Readings = [Normal()] };
        Assert.Empty(ReadingEvaluator.CloseProblems(s));
    }
}
