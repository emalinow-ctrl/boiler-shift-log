using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Data;
using ShiftLog.Web.Domain;

namespace ShiftLog.Web.Pages.Shifts;

public class CreateModel(ShiftLogDb db, ShiftService svc, TimeProvider clock) : PageModel
{
    public class Input
    {
        [Required] public int BoilerId { get; set; }
        [Required] public DateOnly Date { get; set; }
        [Required] public Shift Shift { get; set; }
        [Required, StringLength(80), Display(Name = "Operator")] public string OperatorName { get; set; } = "";
    }

    [BindProperty] public Input Form { get; set; } = new();
    public List<SelectListItem> BoilerOptions { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var now = clock.GetLocalNow();
        Form.Date = DateOnly.FromDateTime(now.DateTime);
        Form.Shift = now.Hour is >= 7 and < 19 ? Shift.Day : Shift.Night;
        await LoadBoilersAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) { await LoadBoilersAsync(); return Page(); }
        try
        {
            var s = await svc.OpenShiftAsync(Form.BoilerId, Form.Date, Form.Shift, Form.OperatorName);
            return RedirectToPage("Details", new { id = s.Id });
        }
        catch (ShiftLogException ex)
        {
            ModelState.AddModelError("", ex.Message);
            await LoadBoilersAsync();
            return Page();
        }
    }

    private async Task LoadBoilersAsync() =>
        BoilerOptions = await db.Boilers.OrderBy(b => b.Tag)
            .Select(b => new SelectListItem($"{b.Tag} · {b.Description}", b.Id.ToString())).ToListAsync();
}
