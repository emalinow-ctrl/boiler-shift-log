using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Data;
using ShiftLog.Web.Domain;

namespace ShiftLog.Web.Api;

public record OpenShiftRequest(int BoilerId, DateOnly Date, Shift Shift, string OperatorName);
public record CloseShiftRequest(bool LowWaterCutoffTested, bool BottomBlowdownDone, string? Notes);
public record ExcursionDto(string Parameter, double Value, double Limit, string Kind, string Message);
public record ReadingDto(int Id, DateTimeOffset TakenAt, double SteamPressureKPa, double DrumLevelPercent,
    double FeedwaterTempC, double StackTempC, double FlueO2Percent, double ConductivityUsCm, List<ExcursionDto> Excursions);
public record ShiftDto(int Id, string BoilerTag, DateOnly Date, string Shift, string OperatorName,
    bool LowWaterCutoffTested, bool BottomBlowdownDone, string? Notes, DateTimeOffset? ClosedAt, List<ReadingDto> Readings);

public static class ApiEndpoints
{
    public static void MapShiftLogApi(this IEndpointRouteBuilder app)
    {
        // A broken shift-log rule is the caller's mistake, not a server fault: answer 400 Problem Details.
        var api = app.MapGroup("/api").AddEndpointFilter(async (ctx, next) =>
        {
            try { return await next(ctx); }
            catch (ShiftLogException ex) { return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest); }
        });

        api.MapGet("/boilers", async (ShiftLogDb db) =>
            await db.Boilers.Select(b => new { b.Id, b.Tag, b.Description }).ToListAsync());

        api.MapPost("/shifts", async (OpenShiftRequest req, ShiftService svc) =>
        {
            var s = await svc.OpenShiftAsync(req.BoilerId, req.Date, req.Shift, req.OperatorName);
            return Results.Created($"/api/shifts/{s.Id}", new { s.Id });
        });

        api.MapGet("/shifts/{id:int}", async (int id, ShiftService svc) =>
            await svc.GetShiftAsync(id) is { } s ? Results.Ok(ToDto(s)) : Results.NotFound());

        api.MapPost("/shifts/{id:int}/readings", async (int id, ReadingInput input, ShiftService svc) =>
        {
            var r = await svc.AddReadingAsync(id, input);
            return Results.Created($"/api/shifts/{id}", ToDto(r.Reading, r.Excursions));
        });

        api.MapPost("/shifts/{id:int}/close", async (int id, CloseShiftRequest req, ShiftService svc) =>
        {
            await svc.CloseShiftAsync(id, req.LowWaterCutoffTested, req.BottomBlowdownDone, req.Notes);
            return Results.NoContent();
        });

        // Readings for one boiler over a time range, for trend charts.
        api.MapGet("/boilers/{id:int}/readings", async (int id, DateTimeOffset? from, DateTimeOffset? to, ShiftLogDb db) =>
        {
            var limits = await db.OperatingLimits.Where(l => l.BoilerId == id).ToListAsync();
            var q = db.Readings.Where(r => db.Shifts.Any(s => s.Id == r.ShiftLogEntryId && s.BoilerId == id));
            if (from is not null) q = q.Where(r => r.TakenAt >= from);
            if (to is not null) q = q.Where(r => r.TakenAt <= to);
            var rows = await q.OrderBy(r => r.TakenAt).ToListAsync();
            return rows.Select(r => ToDto(r, ReadingEvaluator.Evaluate(r, limits)));
        });
    }

    public static ShiftDto ToDto(ShiftLogEntry s)
    {
        var limits = s.Boiler?.Limits ?? new();
        return new ShiftDto(s.Id, s.Boiler?.Tag ?? "", s.Date, s.Shift.ToString(), s.OperatorName,
            s.LowWaterCutoffTested, s.BottomBlowdownDone, s.Notes, s.ClosedAt,
            s.Readings.Select(r => ToDto(r, ReadingEvaluator.Evaluate(r, limits))).ToList());
    }

    public static ReadingDto ToDto(Reading r, IEnumerable<Excursion> ex) =>
        new(r.Id, r.TakenAt, r.SteamPressureKPa, r.DrumLevelPercent, r.FeedwaterTempC, r.StackTempC,
            r.FlueO2Percent, r.ConductivityUsCm,
            ex.Select(e => new ExcursionDto(e.Parameter.ToString(), e.Value, e.Limit, e.Kind.ToString(), e.Describe())).ToList());
}
