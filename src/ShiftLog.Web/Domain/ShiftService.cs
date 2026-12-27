using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Data;

namespace ShiftLog.Web.Domain;

public record ReadingInput(
    DateTimeOffset? TakenAt,
    double SteamPressureKPa,
    double DrumLevelPercent,
    double FeedwaterTempC,
    double StackTempC,
    double FlueO2Percent,
    double ConductivityUsCm);

public record ReadingResult(Reading Reading, IReadOnlyList<Excursion> Excursions);

public class ShiftLogException(string message) : Exception(message);

/// <summary>The rules for opening, filling and closing a shift log. Shared by the pages and the JSON API.</summary>
public class ShiftService(ShiftLogDb db, TimeProvider clock)
{
    public async Task<ShiftLogEntry> OpenShiftAsync(int boilerId, DateOnly date, Shift shift, string operatorName)
    {
        if (!await db.Boilers.AnyAsync(b => b.Id == boilerId))
            throw new ShiftLogException("That boiler does not exist.");
        if (string.IsNullOrWhiteSpace(operatorName))
            throw new ShiftLogException("Enter the operator's name.");
        if (await db.Shifts.AnyAsync(s => s.BoilerId == boilerId && s.Date == date && s.Shift == shift))
            throw new ShiftLogException($"A {shift.ToString().ToLower()} shift log for {date:yyyy-MM-dd} already exists for this boiler.");

        var entry = new ShiftLogEntry { BoilerId = boilerId, Date = date, Shift = shift, OperatorName = operatorName.Trim() };
        db.Shifts.Add(entry);
        await db.SaveChangesAsync();
        return entry;
    }

    public async Task<ReadingResult> AddReadingAsync(int shiftId, ReadingInput input)
    {
        var shift = await db.Shifts.FindAsync(shiftId) ?? throw new ShiftLogException("That shift does not exist.");
        if (shift.IsClosed) throw new ShiftLogException("This shift is closed, so no more readings can be added.");

        var reading = new Reading
        {
            ShiftLogEntryId = shiftId,
            TakenAt = input.TakenAt ?? clock.GetUtcNow(),
            SteamPressureKPa = input.SteamPressureKPa,
            DrumLevelPercent = input.DrumLevelPercent,
            FeedwaterTempC = input.FeedwaterTempC,
            StackTempC = input.StackTempC,
            FlueO2Percent = input.FlueO2Percent,
            ConductivityUsCm = input.ConductivityUsCm,
        };
        db.Readings.Add(reading);
        await db.SaveChangesAsync();

        var limits = await db.OperatingLimits.Where(l => l.BoilerId == shift.BoilerId).ToListAsync();
        return new ReadingResult(reading, ReadingEvaluator.Evaluate(reading, limits));
    }

    public async Task<ShiftLogEntry> CloseShiftAsync(int shiftId, bool lowWaterCutoffTested, bool bottomBlowdownDone, string? notes)
    {
        var shift = await db.Shifts.Include(s => s.Readings).FirstOrDefaultAsync(s => s.Id == shiftId)
            ?? throw new ShiftLogException("That shift does not exist.");
        shift.LowWaterCutoffTested = lowWaterCutoffTested;
        shift.BottomBlowdownDone = bottomBlowdownDone;
        shift.Notes = string.IsNullOrWhiteSpace(notes) ? shift.Notes : notes.Trim();

        var problems = ReadingEvaluator.CloseProblems(shift);
        if (problems.Count > 0) throw new ShiftLogException(string.Join(" ", problems));

        shift.ClosedAt = clock.GetUtcNow();
        await db.SaveChangesAsync();
        return shift;
    }

    public Task<ShiftLogEntry?> GetShiftAsync(int shiftId) =>
        db.Shifts.Include(s => s.Boiler).ThenInclude(b => b!.Limits)
                 .Include(s => s.Readings.OrderBy(r => r.TakenAt))
                 .AsSplitQuery()
                 .FirstOrDefaultAsync(s => s.Id == shiftId);
}
