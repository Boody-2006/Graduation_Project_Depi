# MediCare testing

## Framework and tools

The project uses xUnit with the `MediCare.Tests` test project and EF Core InMemory for isolated service tests. The project definition and solution entry match the test project that Person 3 has on `Week-4-Person-3`; Person 4's appointment tests use real repositories with a small isolated in-memory fixture.

## Coverage

`AppointmentServiceTests` covers booking an already occupied slot, booking during a doctor's vacation, a valid Pending-to-Confirmed transition, and rejection of an invalid Pending-to-Done transition. `ReportExportIntegrationTests` checks the PDF signature and the workbook entry in an exported Excel file. Reports use the existing database entities and repository queries; revenue is the sum of each completed appointment's doctor's `ConsultationFee`.

## Run tests

From `Project/Project_Back/MediCare`, run:

```powershell
dotnet test MediCare.Tests/MediCare.Tests.csproj
```

## Execution result

Attempted on 2026-12-04 with `dotnet test Project/Project_Back/MediCare/MediCare.Tests/MediCare.Tests.csproj`. Restore failed before compilation with `NU1301` because NuGet could not establish an authenticated TLS connection to `api.nuget.org` (`No credentials are available in the security package`). Therefore zero tests executed; no passing result is claimed. Re-run the command above after NuGet access is available.

PDF and Excel exports use Person 3's `IReportExportService`, `ReportExportService`, and `ReportTable` from `Week-4-Person-3` (head `93ce106`). Only those three export files, their package references, and the required DI registration were integrated; no Person 3 migration or unrelated feature files were brought over. The Admin Reports page links pass the selected date range to both export endpoints. Export generation could not be executed because package restore is blocked by the NuGet TLS/credential failure above, so both formats still need runtime verification after restoring packages.
