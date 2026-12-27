using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShiftLog.Web.Api;
using ShiftLog.Web.Domain;

namespace ShiftLog.Tests;

public class ApiTests : IClassFixture<ShiftLogAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client;
    private static int _day;

    public ApiTests(ShiftLogAppFactory factory) => _client = factory.CreateClient();

    private static ReadingInput Normal(double level = 50) => new(null, 850, level, 105, 190, 3.5, 2500);

    private async Task<int> OpenShiftAsync()
    {
        // Each test gets its own date so the one-log-per-shift rule never collides between tests.
        var date = new DateOnly(2027, 1, 1).AddDays(Interlocked.Increment(ref _day));
        var res = await _client.PostAsJsonAsync("/api/shifts",
            new { boilerId = 1, date, shift = "Day", operatorName = "Test Operator" });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Seeded_boilers_are_listed()
    {
        var boilers = await _client.GetFromJsonAsync<JsonElement>("/api/boilers");
        Assert.Contains(boilers.EnumerateArray(), b => b.GetProperty("tag").GetString() == "B-1");
    }

    [Fact]
    public async Task Low_water_reading_comes_back_flagged()
    {
        var id = await OpenShiftAsync();

        var res = await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal(level: 20));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var reading = await res.Content.ReadFromJsonAsync<ReadingDto>(Json);
        var e = Assert.Single(reading!.Excursions);
        Assert.Equal("DrumLevelPercent", e.Parameter);
        Assert.Equal("BelowLow", e.Kind);
    }

    [Fact]
    public async Task Shift_holds_its_readings_in_time_order()
    {
        var id = await OpenShiftAsync();
        var t0 = new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);
        await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal() with { TakenAt = t0.AddHours(4) });
        await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal() with { TakenAt = t0 });

        var shift = await _client.GetFromJsonAsync<ShiftDto>($"/api/shifts/{id}", Json);
        Assert.Equal([t0, t0.AddHours(4)], shift!.Readings.Select(r => r.TakenAt));
    }

    [Fact]
    public async Task The_same_shift_cannot_be_opened_twice()
    {
        var body = new { boilerId = 2, date = new DateOnly(2026, 6, 1), shift = "Night", operatorName = "A" };
        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync("/api/shifts", body)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/shifts", body)).StatusCode);
    }

    [Fact]
    public async Task Closing_needs_the_cutoff_test_and_then_locks_the_log()
    {
        var id = await OpenShiftAsync();
        await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal());

        var refused = await _client.PostAsJsonAsync($"/api/shifts/{id}/close",
            new CloseShiftRequest(LowWaterCutoffTested: false, BottomBlowdownDone: true, Notes: null));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("low-water cutoff", await refused.Content.ReadAsStringAsync());

        var closed = await _client.PostAsJsonAsync($"/api/shifts/{id}/close",
            new CloseShiftRequest(true, true, "Feed pump 2 noisy, maintenance told."));
        Assert.Equal(HttpStatusCode.NoContent, closed.StatusCode);

        var late = await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal());
        Assert.Equal(HttpStatusCode.BadRequest, late.StatusCode);
    }

    [Fact]
    public async Task Boiler_trend_returns_readings_in_range_only()
    {
        var id = await OpenShiftAsync();
        var t0 = new DateTimeOffset(2030, 5, 1, 0, 0, 0, TimeSpan.Zero);
        foreach (var h in new[] { 0, 6, 12 })
            await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal() with { TakenAt = t0.AddHours(h) });

        var from = Uri.EscapeDataString(t0.AddHours(1).ToString("O"));
        var to = Uri.EscapeDataString(t0.AddHours(13).ToString("O"));
        var rows = await _client.GetFromJsonAsync<List<ReadingDto>>($"/api/boilers/1/readings?from={from}&to={to}", Json);
        Assert.Equal(2, rows!.Count);
    }

    [Fact]
    public async Task Pages_render()
    {
        var id = await OpenShiftAsync();
        await _client.PostAsJsonAsync($"/api/shifts/{id}/readings", Normal(level: 20));

        var home = await _client.GetStringAsync("/");
        Assert.Contains("B-1", home);

        var details = await _client.GetStringAsync($"/Shifts/Details/{id}");
        Assert.Contains("out-of-range", details);
        Assert.Contains("Log a round", details);

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/Shifts/Create")).StatusCode);
    }
}
