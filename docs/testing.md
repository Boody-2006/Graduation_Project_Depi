# MediCare testing

## Framework and tools

The project uses xUnit with the `MediCare.Tests` test project and EF Core InMemory for isolated service and repository tests. The Person 4 appointment tests use the shared `TestDbFactory` supplied by Person 3; this change intentionally does not create another test project or change its package references.

## Coverage

`AppointmentServiceTests` covers booking an already occupied slot, booking during a doctor's vacation, a valid Pending-to-Confirmed transition, and rejection of an invalid Pending-to-Done transition. Reports use the existing database entities and repository queries; revenue is the sum of each completed appointment's doctor's `ConsultationFee`.

## Run tests

From `Project/Project_Back/MediCare`, run:

```powershell
dotnet test MediCare.Tests/MediCare.Tests.csproj
```

## Execution result

Not run in this checkout: the `MediCare.Tests` project and shared `TestDbFactory` are on Person 3's Week 4 branch and are not present on the current `main` base. The new test source is placed in that project's directory and depends on Person 3's test fixture. After integrating Person 3's branch, run the command above and record the actual result here. No test result is claimed yet.

The reports export interface is also not available on this branch. PDF/Excel export is therefore left as an integration point for Person 3's `IReportExportService`; no competing export implementation is introduced.
