using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Domain;

namespace ShiftLog.Web.Data;

public static class SeedData
{
    /// <summary>
    /// Adds two demo boilers with example limits if the database is empty.
    /// The limits are illustrative numbers for a low-pressure plant, not values from any code or manufacturer.
    /// </summary>
    public static async Task EnsureSeededAsync(ShiftLogDb db, bool withDemoShifts = false)
    {
        if (await db.Boilers.AnyAsync()) return;

        db.Boilers.AddRange(
            new Boiler
            {
                Tag = "B-1",
                Description = "Firetube package boiler, 1,000 kPa steam",
                Limits = Limits(pressure: (690, 965), stack: (150, 230)),
            },
            new Boiler
            {
                Tag = "B-2",
                Description = "Watertube boiler, 1,700 kPa steam",
                Limits = Limits(pressure: (1380, 1650), stack: (140, 210)),
            });
        await db.SaveChangesAsync();

        if (withDemoShifts) await AddDemoShiftsAsync(db);
    }

    /// <summary>Yesterday's closed night shift and today's open day shift on B-1, so the screens have something to show.</summary>
    private static async Task AddDemoShiftsAsync(ShiftLogDb db)
    {
        var b1 = await db.Boilers.SingleAsync(b => b.Tag == "B-1");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = new DateTimeOffset(today.ToDateTime(new TimeOnly(7, 0)), TimeSpan.Zero);

        db.Shifts.AddRange(
            new ShiftLogEntry
            {
                BoilerId = b1.Id, Date = today.AddDays(-1), Shift = Shift.Night, OperatorName = "J. Okafor",
                LowWaterCutoffTested = true, BottomBlowdownDone = true, ClosedAt = start.AddMinutes(-5),
                Notes = "Steady all night. Feed pump 2 running a little loud, maintenance told.",
                Readings = [Round(start.AddHours(-12), 840, 52, 106, 188, 3.4, 2300),
                            Round(start.AddHours(-8), 835, 50, 105, 186, 3.6, 2450),
                            Round(start.AddHours(-4), 845, 49, 106, 190, 3.5, 2600)],
            },
            new ShiftLogEntry
            {
                BoilerId = b1.Id, Date = today, Shift = Shift.Day, OperatorName = "R. Singh",
                Readings = [Round(start, 850, 51, 105, 192, 3.3, 2700),
                            Round(start.AddHours(2), 910, 31, 98, 236, 1.8, 3650)],
            });
        await db.SaveChangesAsync();
    }

    private static Reading Round(DateTimeOffset at, double kpa, double level, double feed, double stack, double o2, double cond) =>
        new() { TakenAt = at, SteamPressureKPa = kpa, DrumLevelPercent = level, FeedwaterTempC = feed,
                StackTempC = stack, FlueO2Percent = o2, ConductivityUsCm = cond };

    private static List<OperatingLimit> Limits((double lo, double hi) pressure, (double lo, double hi) stack) =>
    [
        new() { Parameter = Parameter.SteamPressureKPa, Low = pressure.lo, High = pressure.hi },
        new() { Parameter = Parameter.DrumLevelPercent, Low = 35, High = 65 },
        new() { Parameter = Parameter.FeedwaterTempC, Low = 102, High = 120 },
        new() { Parameter = Parameter.StackTempC, Low = stack.lo, High = stack.hi },
        new() { Parameter = Parameter.FlueO2Percent, Low = 2, High = 5 },
        new() { Parameter = Parameter.ConductivityUsCm, High = 3500 },
    ];
}
