using Microsoft.EntityFrameworkCore;
using ShiftLog.Web.Domain;

namespace ShiftLog.Web.Data;

public class ShiftLogDb(DbContextOptions<ShiftLogDb> options) : DbContext(options)
{
    public DbSet<Boiler> Boilers => Set<Boiler>();
    public DbSet<OperatingLimit> OperatingLimits => Set<OperatingLimit>();
    public DbSet<ShiftLogEntry> Shifts => Set<ShiftLogEntry>();
    public DbSet<Reading> Readings => Set<Reading>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Boiler>().HasIndex(x => x.Tag).IsUnique();

        b.Entity<OperatingLimit>().Property(x => x.Parameter).HasConversion<string>().HasMaxLength(40);
        b.Entity<OperatingLimit>().HasIndex(x => new { x.BoilerId, x.Parameter }).IsUnique();

        b.Entity<ShiftLogEntry>().Property(x => x.Shift).HasConversion<string>().HasMaxLength(10);
        // One log page per boiler per shift, the same rule a paper log book follows.
        b.Entity<ShiftLogEntry>().HasIndex(x => new { x.BoilerId, x.Date, x.Shift }).IsUnique();
        b.Entity<ShiftLogEntry>().Ignore(x => x.IsClosed);

        b.Entity<Reading>().HasIndex(x => new { x.ShiftLogEntryId, x.TakenAt });

        // SQLite cannot order or compare DateTimeOffset natively; store it as UTC ticks there.
        if (Database.IsSqlite())
        {
            var conv = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter();
            b.Entity<Reading>().Property(x => x.TakenAt).HasConversion(conv);
            b.Entity<ShiftLogEntry>().Property(x => x.ClosedAt).HasConversion(conv);
        }
    }
}
