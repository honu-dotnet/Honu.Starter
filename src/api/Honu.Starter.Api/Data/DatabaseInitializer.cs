using Honu.Starter.Api.Model;

namespace Honu.Starter.Api.Data;

/// <summary>
/// Initial data of the sample model (a small CMMS): a plant with machines, technicians, parts, a maintenance plan,
/// a service request and one job of each kind. Hand written, the generator does not touch it.
/// </summary>
public static class DatabaseInitializer
{
    /// <param name="db">The context of the OData service.</param>
    /// <param name="databaseCreated">The database was just created by <c>EnsureCreated</c>.</param>
    public static void Seed(AppDbContext db, bool databaseCreated)
    {
        if (!databaseCreated || db.Machines.Any())
        {
            return;
        }

        var now = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        // people
        var production = new Department { Code = "PROD", Title = "Production" };
        var maintenance = new Department { Code = "MAINT", Title = "Maintenance" };

        var novak = new Technician { FullName = "Jan Novák", Email = "jan.novak@example.com", HourlyRate = 650m, IsActive = true, Department = maintenance };
        var svobodova = new Technician { FullName = "Eva Svobodová", Email = "eva.svobodova@example.com", HourlyRate = 720m, IsActive = true, Department = maintenance };
        var dvorak = new Technician { FullName = "Petr Dvořák", HourlyRate = 580m, IsActive = true, Department = maintenance };

        // machines
        var plant = new Location { Code = "PLANT", Title = "Plant Brno", Address = "Průmyslová 1, Brno" };
        var hallA = new Location { Code = "HALL-A", Title = "Hall A", ParentLocation = plant };
        var hallB = new Location { Code = "HALL-B", Title = "Hall B", ParentLocation = plant };

        var cnc = new MachineClass { Code = "CNC", Title = "CNC machine" };
        var press = new MachineClass { Code = "PRESS", Title = "Hydraulic press" };
        var compressor = new MachineClass { Code = "COMP", Title = "Compressor" };

        var lathe = new Machine
        {
            Code = "M-001", Title = "CNC lathe", SerialNumber = "LT-2019-0042", Manufacturer = "TOS",
            InstalledOn = new DateTime(2019, 5, 1), Location = hallA, MachineClass = cnc, Department = production,
        };
        var spindle = new Machine { Code = "M-001-SP", Title = "Lathe spindle", ParentMachine = lathe, Location = hallA, MachineClass = cnc };
        var hydraulicPress = new Machine
        {
            Code = "M-002", Title = "Hydraulic press 250 t", SerialNumber = "HP-250-117", Manufacturer = "Šmeral",
            InstalledOn = new DateTime(2015, 9, 15), Location = hallB, MachineClass = press, Department = production,
        };
        var aircomp = new Machine
        {
            Code = "M-003", Title = "Screw compressor", SerialNumber = "SC-75-881", Manufacturer = "Atlas Copco",
            InstalledOn = new DateTime(2021, 2, 10), Location = hallB, MachineClass = compressor, Department = maintenance,
        };

        var mechanical = new FaultCode { Code = "MECH", Title = "Mechanical" };
        var leak = new FaultCode { Code = "MECH-LEAK", Title = "Oil leak", ParentCode = mechanical, Description = "Hydraulic or lubricating oil leaks." };
        var electrical = new FaultCode { Code = "ELEC", Title = "Electrical" };

        // stock
        var oil = new Part { Code = "P-OIL-46", Title = "Hydraulic oil HLP 46", Unit = "l", UnitCost = 95m, InStock = 120m, ReorderLevel = 50m };
        var seal = new Part { Code = "P-SEAL-80", Title = "Piston seal 80 mm", Unit = "pcs", UnitCost = 420m, InStock = 2m, ReorderLevel = 4m };
        var filter = new Part { Code = "P-FLT-AIR", Title = "Compressor air filter", Unit = "pcs", UnitCost = 780m, InStock = 6m, ReorderLevel = 2m };

        // planning
        var plan = new MaintenancePlan
        {
            Title = "Compressor quarterly service", Every = 3, Unit = IntervalUnit.Month, NextDueOn = new DateTime(2027, 3, 1),
            EstimatedHours = 2.5m, IsActive = true, Machine = aircomp, CreatedAt = now,
            Steps =
            {
                new PlanStep { Sequence = 1, Instruction = "Replace the air filter." },
                new PlanStep { Sequence = 2, Instruction = "Check the oil level and top up." },
                new PlanStep { Sequence = 3, Instruction = "Check the belt tension." },
            },
        };

        // requests and jobs
        var request = new ServiceRequest
        {
            Number = "SR-0001", Subject = "Press is leaking oil", Description = "A puddle of oil under the press after the night shift.",
            RequestedBy = "Operator shift A", Urgency = Urgency.High, State = RequestState.Accepted,
            ReportedAt = now.AddDays(2), CreatedAt = now.AddDays(2), Machine = hydraulicPress,
        };
        var openRequest = new ServiceRequest
        {
            Number = "SR-0002", Subject = "Lathe spindle vibrates", RequestedBy = "Operator shift B", Urgency = Urgency.Medium,
            State = RequestState.Submitted, ReportedAt = now.AddDays(10), CreatedAt = now.AddDays(10), Machine = lathe,
        };

        var preventive = new PreventiveJob
        {
            Number = "JOB-0001", Subject = plan.Title, State = JobState.Completed, Urgency = Urgency.Low,
            DueOn = new DateTime(2026, 12, 1), PlannedStart = now, PlannedEnd = now.AddHours(3),
            StartedAt = now.AddMinutes(15), FinishedAt = now.AddHours(2).AddMinutes(40), Resolution = "Done, filter replaced.",
            Machine = aircomp, Plan = plan, Supervisor = svobodova, CreatedAt = now.AddDays(-7),
            Technicians = { dvorak },
            Checks =
            {
                new JobCheck { Sequence = 1, Instruction = "Replace the air filter.", Outcome = CheckOutcome.Passed },
                new JobCheck { Sequence = 2, Instruction = "Check the oil level and top up.", Outcome = CheckOutcome.Passed },
                new JobCheck { Sequence = 3, Instruction = "Check the belt tension.", Outcome = CheckOutcome.Failed, Remark = "Belt worn, order a new one." },
            },
            LaborEntries = { new LaborEntry { WorkDate = now.Date, Hours = 2.5m, Technician = dvorak } },
            PartUsages = { new PartUsage { Part = filter, Quantity = 1m, UnitCost = filter.UnitCost } },
        };

        var corrective = new CorrectiveJob
        {
            Number = "JOB-0002", Subject = "Repair the oil leak on the press", State = JobState.InProgress, Urgency = Urgency.High,
            PlannedStart = now.AddDays(3), StartedAt = now.AddDays(3).AddHours(1), CausedDowntime = true, DowntimeHours = 6m,
            Machine = hydraulicPress, Request = request, FaultCode = leak, Supervisor = svobodova, CreatedAt = now.AddDays(2),
            Technicians = { novak, dvorak },
            Checks = { new JobCheck { Sequence = 1, Instruction = "Pressure test after the repair.", Outcome = CheckOutcome.Pending } },
            LaborEntries =
            {
                new LaborEntry { WorkDate = now.AddDays(3).Date, Hours = 4m, Technician = novak, Note = "Cylinder dismantled, seal damaged." },
                new LaborEntry { WorkDate = now.AddDays(3).Date, Hours = 3m, Technician = dvorak },
            },
            PartUsages =
            {
                new PartUsage { Part = seal, Quantity = 2m, UnitCost = seal.UnitCost },
                new PartUsage { Part = oil, Quantity = 40m, UnitCost = oil.UnitCost },
            },
        };

        db.AddRange(production, maintenance, novak, svobodova, dvorak);
        db.AddRange(plant, hallA, hallB, cnc, press, compressor, lathe, spindle, hydraulicPress, aircomp);
        db.AddRange(mechanical, leak, electrical, oil, seal, filter);
        db.AddRange(plan, request, openRequest, preventive, corrective);
        db.SaveChanges();
    }
}
