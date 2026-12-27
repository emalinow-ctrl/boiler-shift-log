using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShiftLog.Web.Domain;

namespace ShiftLog.Web.Pages.Shifts;

public class DetailsModel(ShiftService svc) : PageModel
{
    public ShiftLogEntry Shift { get; private set; } = null!;
    public static readonly Parameter[] Columns = Enum.GetValues<Parameter>();

    [BindProperty] public ReadingForm NewReading { get; set; } = new();
    [BindProperty] public CloseForm Close { get; set; } = new();

    public class ReadingForm
    {
        public double SteamPressureKPa { get; set; }
        public double DrumLevelPercent { get; set; }
        public double FeedwaterTempC { get; set; }
        public double StackTempC { get; set; }
        public double FlueO2Percent { get; set; }
        public double ConductivityUsCm { get; set; }
    }

    public class CloseForm
    {
        public bool LowWaterCutoffTested { get; set; }
        public bool BottomBlowdownDone { get; set; }
        public string? Notes { get; set; }
    }

    public IReadOnlyList<Excursion> ExcursionsFor(Reading r) => ReadingEvaluator.Evaluate(r, Shift.Boiler!.Limits);

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (await svc.GetShiftAsync(id) is not { } s) return NotFound();
        Shift = s;
        Close = new CloseForm { LowWaterCutoffTested = s.LowWaterCutoffTested, BottomBlowdownDone = s.BottomBlowdownDone, Notes = s.Notes };
        return Page();
    }

    public async Task<IActionResult> OnPostReadingAsync(int id)
    {
        var f = NewReading;
        return await Run(id, () => svc.AddReadingAsync(id, new ReadingInput(null,
            f.SteamPressureKPa, f.DrumLevelPercent, f.FeedwaterTempC, f.StackTempC, f.FlueO2Percent, f.ConductivityUsCm)));
    }

    public Task<IActionResult> OnPostCloseAsync(int id) =>
        Run(id, () => svc.CloseShiftAsync(id, Close.LowWaterCutoffTested, Close.BottomBlowdownDone, Close.Notes));

    private async Task<IActionResult> Run(int id, Func<Task> action)
    {
        try
        {
            await action();
            return RedirectToPage(new { id });
        }
        catch (ShiftLogException ex)
        {
            ModelState.AddModelError("", ex.Message);
            if (await svc.GetShiftAsync(id) is not { } s) return NotFound();
            Shift = s;
            return Page();
        }
    }
}
