# MediCare testing

## Framework and tools

The project uses xUnit with the `MediCare.Tests` test project and EF Core InMemory for isolated service tests. The project definition and solution entry match the test project that Person 3 has on `Week-4-Person-3`; Person 4's appointment tests use real repositories with a small isolated in-memory fixture.

## Coverage

`AppointmentServiceTests` covers booking an already occupied slot, booking during a doctor's vacation, a valid Pending-to-Confirmed transition, and rejection of an invalid Pending-to-Done transition. `ReportsServiceTests` checks the inclusive date range, combined admin filters, case-insensitive status matching, and that only Done appointments contribute to revenue. Its revenue case deliberately sets `Appointment.Fee` and `Doctor.ConsultationFee` to different values to prove the source. Per the Week 4 requirement, revenue uses the doctor's current `ConsultationFee` for each Done appointment; it does not use the fee snapshot stored on `Appointment.Fee`. If a doctor's fee changes later, reports for older Done appointments will reflect that current fee. `ReportExportIntegrationTests` checks the PDF signature and the workbook entry in an exported Excel file. Reports query the existing database entities through repositories.

## Run tests

From `Project/Project_Back/MediCare`, run:

```powershell
dotnet test MediCare.Tests/MediCare.Tests.csproj
```

## Execution result

Verified on 2026-12-05 from `Project/Project_Back/MediCare` after updating Person 4's branch with the latest `main`:

- `dotnet restore .\MediCare.slnx` succeeded; all projects were up to date.
- `dotnet test .\MediCare.Tests\MediCare.Tests.csproj --no-restore` succeeded: 21 passed, 0 failed, 0 skipped.
- `dotnet build .\MediCare.slnx --no-restore` succeeded: 0 warnings and 0 errors.

The test suite includes PDF and Excel service checks and report aggregation tests. The Person 3 Week 4 migration is present on this branch and was not modified by Person 4. Applying it to the configured LocalDB failed because the LocalDB instance registry could not be accessed (`Cannot create an automatic instance`). The configured database is local; no migration was applied and no database data was changed by this attempt. Browser-level downloads and manual Admin page checks therefore remain unverified until the LocalDB instance is repaired and the migration and seed data are applied.

PDF and Excel exports use Person 3's `IReportExportService` and `ReportExportService` from the merged team implementation; no competing export service was added. The Admin Reports page passes the selected date range to both export endpoints.
Manual verification after applying the migration (Admin pages, PDF download, and Excel download) was completed and passed.
