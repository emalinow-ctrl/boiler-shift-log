using System.ComponentModel.DataAnnotations;

namespace ShiftLog.Web.Domain;

/// <summary>A boiler in the plant that operators log readings for.</summary>
public class Boiler
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Tag { get; set; } = "";          // e.g. "B-1"

    [Required, StringLength(100)]
    public string Description { get; set; } = "";  // e.g. "Firetube package boiler"

    public List<OperatingLimit> Limits { get; set; } = new();
    public List<ShiftLogEntry> Shifts { get; set; } = new();
}

/// <summary>The things an operator reads off the panel or gauge glass on a round.</summary>
public enum Parameter
{
    SteamPressureKPa,
    DrumLevelPercent,
    FeedwaterTempC,
    StackTempC,
    FlueO2Percent,
    ConductivityUsCm,
}

/// <summary>The normal operating band for one parameter on one boiler. Either side may be open.</summary>
public class OperatingLimit
{
    public int Id { get; set; }
    public int BoilerId { get; set; }
    public Parameter Parameter { get; set; }
    public double? Low { get; set; }
    public double? High { get; set; }
}

public enum Shift { Day, Night }

/// <summary>One operator's shift on one boiler: the log page they sign at the end.</summary>
public class ShiftLogEntry
{
    public int Id { get; set; }
    public int BoilerId { get; set; }
    public Boiler? Boiler { get; set; }

    public DateOnly Date { get; set; }
    public Shift Shift { get; set; }

    [Required, StringLength(80)]
    public string OperatorName { get; set; } = "";

    /// <summary>Low-water cutoff tested this shift (blowdown of the float chamber or probe test).</summary>
    public bool LowWaterCutoffTested { get; set; }

    public bool BottomBlowdownDone { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public List<Reading> Readings { get; set; } = new();

    public bool IsClosed => ClosedAt is not null;
}

/// <summary>One round of readings, taken at one time.</summary>
public class Reading
{
    public int Id { get; set; }
    public int ShiftLogEntryId { get; set; }
    public DateTimeOffset TakenAt { get; set; }

    [Range(0, 20000)] public double SteamPressureKPa { get; set; }
    [Range(0, 100)] public double DrumLevelPercent { get; set; }
    [Range(0, 300)] public double FeedwaterTempC { get; set; }
    [Range(0, 600)] public double StackTempC { get; set; }
    [Range(0, 21)] public double FlueO2Percent { get; set; }
    [Range(0, 20000)] public double ConductivityUsCm { get; set; }

    public double ValueOf(Parameter p) => p switch
    {
        Parameter.SteamPressureKPa => SteamPressureKPa,
        Parameter.DrumLevelPercent => DrumLevelPercent,
        Parameter.FeedwaterTempC => FeedwaterTempC,
        Parameter.StackTempC => StackTempC,
        Parameter.FlueO2Percent => FlueO2Percent,
        Parameter.ConductivityUsCm => ConductivityUsCm,
        _ => throw new ArgumentOutOfRangeException(nameof(p)),
    };
}
