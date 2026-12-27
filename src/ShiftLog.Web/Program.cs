using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Api;
using ShiftLog.Web.Data;
using ShiftLog.Web.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddDbContext<ShiftLogDb>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("ShiftLog") ?? "Data Source=shiftlog.db"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ShiftService>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShiftLogDb>();
    await db.Database.MigrateAsync();
    await SeedData.EnsureSeededAsync(db, app.Configuration.GetValue<bool>("SeedDemoShifts"));
}

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.MapShiftLogApi();

app.Run();

public partial class Program; // lets the integration tests start the app
