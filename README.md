# Boiler shift log

A web app for the log book a boiler operator fills in every shift. Operators open a log page for their shift, record a round of readings every couple of hours, and close the page with the checks done and notes for the next shift. Any reading outside the boiler's normal band is flagged as soon as it is saved.

Built with **ASP.NET Core 8, Entity Framework Core and SQL**, with a JSON API, server-rendered Razor Pages and automated tests that run on every push.

![Screenshot of a shift log page with an out-of-range water level flagged](docs/screenshot-placeholder.svg)
<!-- Replace with docs/demo.gif: open a shift, log a low-water round, watch it turn red, close the shift. -->

## Why this project

I'm studying power engineering alongside software development. Plants still run on paper or spreadsheet logs, and the rules behind them are simple but strict: one page per boiler per shift, readings at set times, a low-water cutoff test before you hand over. This app turns those rules into code that is tested, so the software behaves the way an operator expects.

## What it does

- **Shift logs.** One log per boiler per date and shift (Day or Night), enforced by a unique index as well as in code.
- **Rounds of readings.** Steam pressure, water level in the gauge glass, feedwater temperature, stack temperature, flue gas O2 and boiler water conductivity.
- **Out-of-range flags.** Each boiler has its own operating limits. A reading below a low limit or above a high limit is marked in red with a plain message, for example *"Water level 31 % glass is below the low limit of 35"*.
- **Hand-over rules.** A shift can't be closed until at least one round is logged and the low-water cutoff test is recorded. A closed log is locked against new readings.
- **JSON API** for the same actions, plus a time-range query of one boiler's readings for trend charts.

The limits in the demo data are example numbers for a low-pressure plant. They are not taken from any code, standard or manufacturer.

## Design

```
src/ShiftLog.Web
  Domain/     Models, ReadingEvaluator (pure limit checks), ShiftService (shift rules)
  Data/       EF Core DbContext, migrations, seed data
  Api/        Minimal API endpoints and DTOs
  Pages/      Razor Pages UI
tests/ShiftLog.Tests
  ReadingEvaluatorTests   unit tests of the limit and hand-over rules
  ApiTests                integration tests of the real app over HTTP, using an in-memory SQLite database
```

- **One place for the rules.** The pages and the API both go through `ShiftService`, so a rule can't be skipped by using the other door.
- **Limit checks are a pure function.** `ReadingEvaluator.Evaluate` takes a reading and a set of limits and returns the excursions, so it is tested without a database. Values exactly on a limit count as normal.
- **Limits are data, not code.** Each boiler has its own rows in `OperatingLimit`, and either side of a band can be open (conductivity only has a high limit).
- **Errors are Problem Details.** Breaking a rule through the API returns `400` with an `application/problem+json` body that says what to fix.

## Run it

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/ShiftLog.Web
```

Then open the address it prints. In Development the app creates `shiftlog.db` (SQLite), applies the migrations and adds two demo boilers with a closed night shift and an open day shift.

Run the tests:

```bash
dotnet test
```

## API

| Method | Path | What it does |
| --- | --- | --- |
| GET | `/api/boilers` | List boilers |
| POST | `/api/shifts` | Open a shift: `{ "boilerId": 1, "date": "2027-01-04", "shift": "Day", "operatorName": "R. Singh" }` |
| GET | `/api/shifts/{id}` | A shift with its readings and any excursions |
| POST | `/api/shifts/{id}/readings` | Log a round; the response lists any excursions |
| POST | `/api/shifts/{id}/close` | Close with `{ "lowWaterCutoffTested": true, "bottomBlowdownDone": true, "notes": "..." }` |
| GET | `/api/boilers/{id}/readings?from=&to=` | Readings for one boiler in a time range |

## Roadmap

- [ ] Sign-in with ASP.NET Core Identity, with operator and supervisor roles
- [ ] SQL Server (or PostgreSQL) provider with Docker Compose, alongside SQLite for local runs
- [ ] Trend chart page for each boiler, using the readings endpoint
- [ ] Supervisor view of open excursions across all boilers
- [ ] Edit limits from the UI, with an audit trail of who changed what
- [ ] Deploy to Azure App Service with Azure SQL
- [ ] Feed live readings from a boiler simulator through a C# plant data gateway
