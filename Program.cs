using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
var builder = WebApplication.CreateBuilder(args);
var cs = builder.Configuration.GetConnectionString("Opd") ?? throw new InvalidOperationException("Set ConnectionStrings__Opd first.");
builder.Services.AddDbContext<OpdDb>(o => o.UseSqlServer(cs));
var app = builder.Build();
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<OpdDb>();
    await db.Database.EnsureCreatedAsync(); // demo only; use migrations for real deployments
}
app.MapGet("/", () => new { name = "Eye OPD API", mode = "Synthetic data demo only" });
app.MapGet("/patients", async (OpdDb db) => await db.Patients.AsNoTracking().OrderBy(x=>x.Id).ToListAsync());
app.MapPost("/patients", async (PatientInput input, OpdDb db) => {
    if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 120) return Results.BadRequest("Provide a synthetic name (1-120 characters).");
    var patient = new Patient { Name = input.Name.Trim() };
    db.Patients.Add(patient); await db.SaveChangesAsync();
    return Results.Created($"/patients/{patient.Id}", patient);
});
app.MapGet("/patients/{id:int}", async (int id, OpdDb db) => await db.Patients.FindAsync(id) is Patient p ? Results.Ok(p) : Results.NotFound());
app.MapGet("/appointments", async (OpdDb db) => await db.Appointments.AsNoTracking().OrderBy(x=>x.SlotUtc).ToListAsync());
app.MapPost("/appointments", async (BookingInput input, OpdDb db) => {
    if (string.IsNullOrWhiteSpace(input.Doctor) || input.Doctor.Length > 120 || input.SlotUtc <= DateTimeOffset.UtcNow || input.SlotUtc.Minute % 30 != 0 || input.SlotUtc.Second != 0 || input.SlotUtc.Millisecond != 0 || input.SlotUtc.Offset != TimeSpan.Zero) return Results.BadRequest("Use a doctor name and a future UTC slot on a 30-minute boundary.");
    if (!await db.Patients.AnyAsync(x=>x.Id==input.PatientId)) return Results.NotFound("Patient not found.");
    var doctor = input.Doctor.Trim().ToUpperInvariant();
    var booking = new Appointment { PatientId=input.PatientId, Doctor=doctor, SlotUtc=input.SlotUtc };
    db.Appointments.Add(booking);
    try { await db.SaveChangesAsync(); }
    catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException sql && (sql.Number == 2601 || sql.Number == 2627)) { return Results.Conflict("Doctor slot already booked."); }
    return Results.Created($"/appointments/{booking.Id}", booking);
});
app.MapGet("/appointments/{id:int}", async (int id, OpdDb db) => await db.Appointments.FindAsync(id) is Appointment a ? Results.Ok(a) : Results.NotFound());
app.MapDelete("/appointments/{id:int}", async (int id, OpdDb db) => {
    var a = await db.Appointments.FindAsync(id); if (a is null) return Results.NotFound();
    db.Appointments.Remove(a); await db.SaveChangesAsync(); return Results.NoContent();
});
app.Run();
record PatientInput(string Name);
record BookingInput(int PatientId, string Doctor, DateTimeOffset SlotUtc);
class Patient { public int Id {get;set;} [MaxLength(120)] public string Name {get;set;} = ""; }
class Appointment { public int Id {get;set;} public int PatientId {get;set;} [MaxLength(120)] public string Doctor {get;set;} = ""; public DateTimeOffset SlotUtc {get;set;} }
class OpdDb(DbContextOptions<OpdDb> options) : DbContext(options) {
    public DbSet<Patient> Patients => Set<Patient>(); public DbSet<Appointment> Appointments => Set<Appointment>();
    protected override void OnModelCreating(ModelBuilder b) {
        b.Entity<Appointment>().HasIndex(x=>new {x.Doctor,x.SlotUtc}).IsUnique();
        b.Entity<Appointment>().HasOne<Patient>().WithMany().HasForeignKey(x=>x.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
