namespace ShiftLog.Web.Domain;

public enum ExcursionKind { BelowLow, AboveHigh }

public record Excursion(Parameter Parameter, double Value, double Limit, ExcursionKind Kind)
{
    public string Describe() =>
        $"{ParameterInfo.Label(Parameter)} {Value:0.##} {ParameterInfo.Unit(Parameter)} is " +
        (Kind == ExcursionKind.BelowLow ? "below" : "above") +
        $" the {(Kind == ExcursionKind.BelowLow ? "low" : "high")} limit of {Limit:0.##}";
}

/// <summary>
/// Compares a round of readings with the boiler's operating limits.
/// Pure and side-effect free so it can be unit tested without a database.
/// </summary>
public static class ReadingEvaluator
{
    public static IReadOnlyList<Excursion> Evaluate(Reading reading, IEnumerable<OperatingLimit> limits)
    {
        var result = new List<Excursion>();
        foreach (var limit in limits)
        {
            var value = reading.ValueOf(limit.Parameter);
            if (limit.Low is double low && value < low)
                result.Add(new Excursion(limit.Parameter, value, low, ExcursionKind.BelowLow));
            else if (limit.High is double high && value > high)
                result.Add(new Excursion(limit.Parameter, value, high, ExcursionKind.AboveHigh));
        }
        return result;
    }

    /// <summary>Checks an operator must complete before a shift can be closed.</summary>
    public static IReadOnlyList<string> CloseProblems(ShiftLogEntry shift)
    {
        var problems = new List<string>();
        if (shift.Readings.Count == 0) problems.Add("Log at least one round of readings.");
        if (!shift.LowWaterCutoffTested) problems.Add("Record the low-water cutoff test.");
        if (shift.IsClosed) problems.Add("This shift is already closed.");
        return problems;
    }
}

public static class ParameterInfo
{
    public static string Label(Parameter p) => p switch
    {
        Parameter.SteamPressureKPa => "Steam pressure",
        Parameter.DrumLevelPercent => "Water level",
        Parameter.FeedwaterTempC => "Feedwater temperature",
        Parameter.StackTempC => "Stack temperature",
        Parameter.FlueO2Percent => "Flue gas O2",
        Parameter.ConductivityUsCm => "Boiler water conductivity",
        _ => p.ToString(),
    };

    public static string Unit(Parameter p) => p switch
    {
        Parameter.SteamPressureKPa => "kPa",
        Parameter.DrumLevelPercent => "% glass",
        Parameter.FeedwaterTempC or Parameter.StackTempC => "°C",
        Parameter.FlueO2Percent => "%",
        Parameter.ConductivityUsCm => "µS/cm",
        _ => "",
    };
}
