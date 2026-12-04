# MediCare testing

## Framework and tools

The project uses xUnit with the `MediCare.Tests` test project and EF Core InMemory for isolated service tests. The project definition and solution entry match the test project that Person 3 has on `Week-4-Person-3`; Person 4's appointment tests use real repositories with a small isolated in-memory fixture.

## Coverage

`AppointmentServiceTests` covers booking an already occupied slot, booking during a doctor's vacation, a valid Pending-to-Confirmed transition, and rejection of an invalid Pending-to-Done transition. Reports use the existing database entities and repository queries; revenue is the sum of each completed appointment's doctor's `ConsultationFee`.

## Run tests

From `Project/Project_Back/MediCare`, run:

```powershell
dotnet test MediCare.Tests/MediCare.Tests.csproj
```

## Execution result

Attempted on 2026-12-04 with `dotnet test Project/Project_Back/MediCare/MediCare.Tests/MediCare.Tests.csproj`. Restore failed before compilation with `NU1301` because NuGet could not establish an authenticated TLS connection to `api.nuget.org` (`No credentials are available in the security package`). Therefore zero tests executed; no passing result is claimed. Re-run the command above after NuGet access is available.

The latest available GitHub branch `Week-4-Person-3` (head `93ce106`) contains `IReportExportService`, `ReportExportService`, `ReportTable`, and the required `ClosedXML`/`QuestPDF` packages. They are not present on this Person 4 branch, and adding a duplicate exporter or merging Person 3's migration and unrelated work would violate the team ownership rules. PDF/Excel buttons and endpoints remain blocked until the shared export dependency is integrated into this branch.
