using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Data;
using ShiftLog.Web.Domain;

namespace ShiftLog.Web.Pages;

public class IndexModel(ShiftLogDb db) : PageModel
{
    public record ShiftRow(ShiftLogEntry Shift, int Rounds, int Excursions);
    public record BoilerRow(Boiler Boiler, List<ShiftRow> Recent);

    public List<BoilerRow> Boilers { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var boilers = await db.Boilers.Include(b => b.Limits).OrderBy(b => b.Tag).ToListAsync();
        foreach (var b in boilers)
        {
            var shifts = await db.Shifts.Include(s => s.Readings)
                .Where(s => s.BoilerId == b.Id)
                .OrderByDescending(s => s.Date).ThenByDescending(s => s.Shift)
                .Take(6).ToListAsync();
            Boilers.Add(new BoilerRow(b, shifts.Select(s => new ShiftRow(s, s.Readings.Count,
                s.Readings.Sum(r => ReadingEvaluator.Evaluate(r, b.Limits).Count))).ToList()));
        }
    }
}
