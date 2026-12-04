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

Verified on 2026-12-04 from `Project/Project_Back/MediCare`:

- `dotnet restore .\MediCare.slnx` succeeded. NuGet emitted `NU1900` because vulnerability metadata could not be fetched from `api.nuget.org`; package restore completed.
- `dotnet test .\MediCare.Tests\MediCare.Tests.csproj --no-restore` succeeded: 6 passed, 0 failed, 0 skipped. The test build reported warnings, but no errors.
- `dotnet build .\MediCare.slnx --no-restore` succeeded with 1 `NU1900` warning and 0 errors.

The PDF and Excel service tests passed as part of the six tests. Browser-level downloads and manual checks of the Admin pages were not run. The Person 3 historical-data migration and seed data were not merged or modified, so meaningful historical chart data still depends on that team integration.

PDF and Excel exports use Person 3's `IReportExportService`, `ReportExportService`, and `ReportTable` from `Week-4-Person-3` (head `93ce106`). Only those three export files, their package references, and the required DI registration were integrated; no Person 3 migration or unrelated feature files were brought over. The Admin Reports page links pass the selected date range to both export endpoints.
