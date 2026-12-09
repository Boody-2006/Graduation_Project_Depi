# MediCare

**Smart clinic management with AI-assisted brain MRI analysis**

MediCare is an ASP.NET Core MVC web application that connects patients, doctors, and clinic administrators. It supports doctor discovery, appointment workflows, patient care records, clinic reporting, notifications, and an educational AI-assisted brain MRI review feature.

## The problem

Patients can find it difficult to discover suitable doctors, check availability, and keep track of appointments and changes. Medical records and prescriptions also need to be easier to follow. Doctors and administrators need organized tools for managing appointments and clinic activity, while brain MRI images require careful professional review.

## Project goals

- Make it easier for patients to find doctors and manage appointments.
- Help doctors manage schedules, appointment requests, records, and prescriptions.
- Give administrators tools to manage clinic activity and review reports.
- Provide useful in-app notifications and appointment reminders.
- Demonstrate AI-assisted brain MRI image analysis for doctor review.

## Core features

### Patient

- Search doctors by name, specialty, city, and availability.
- Book, cancel, or reschedule appointments.
- View appointments, notifications, medical records, and prescriptions.
- Rate a doctor after a completed visit.

### Doctor

- Manage appointment requests, schedules, and vacations.
- Create medical records and prescriptions.
- Upload and review brain MRI scans.
- Verify or correct AI-assisted MRI results.

### Administrator

- Manage clinic users and appointments.
- Review appointment and clinic analytics.
- Filter reports by date and export them to PDF or Excel.

### Notifications and MRI analysis

- Gmail email notifications and a background appointment reminder workflow.
- Optional SMS and Azure SignalR integrations require provider credentials and configuration; they are not enabled by default.
- An ONNX model returns a predicted MRI class and confidence scores for Glioma, Meningioma, Pituitary, or No Tumor.

> **Medical notice:** MRI analysis is for educational and demonstration purposes only. It is not a medical diagnosis and must not replace professional medical judgment. A doctor must review the result.

## Technology stack

- C# and .NET 10
- ASP.NET Core MVC and Razor Views
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- SignalR
- ONNX Runtime
- GitHub Actions for automated restore and build checks

## Architecture

The solution uses a layered structure:

```text
Browser
  -> MediCare.Web       MVC pages, controllers, SignalR hub
  -> MediCare.Services  Application workflows and business rules
  -> MediCare.Data      Entities, repositories, EF Core
  -> SQL Server
```

## Requirements

- Windows, macOS, or Linux development environment
- .NET 10 SDK
- SQL Server or SQL Server LocalDB
- Git
- Entity Framework Core command-line tools, for applying migrations

## Setup and run

Open a terminal at the repository root, then move to the solution folder:

```powershell
cd Project/Project_Back/MediCare
```

Restore packages and build the solution:

```powershell
dotnet restore
dotnet build
```

Configure the database connection using the connection-string key expected by `MediCare.Web` in `appsettings.json` or User Secrets. Do not commit credentials. Then apply the existing EF Core migrations:

```powershell
dotnet ef database update --project MediCare.Data --startup-project MediCare.Web
```

Run the web application:

```powershell
dotnet run --project .\MediCare.Web\MediCare.Web.csproj
```

Open the local URL printed in the terminal, commonly `http://localhost:5174`.

## Optional local configuration

Use .NET User Secrets for local credentials. From the solution folder, initialize secrets for the web project if needed:

```powershell
dotnet user-secrets init --project MediCare.Web
```

Set the admin seed password and optional Gmail credentials with your own values:

```powershell
dotnet user-secrets set "Seed:AdminPassword" "<your-local-admin-password>" --project MediCare.Web
dotnet user-secrets set "Gmail:Address" "<your-email-address>" --project MediCare.Web
dotnet user-secrets set "Gmail:AppPassword" "<your-gmail-app-password>" --project MediCare.Web
```

Never put real passwords, app passwords, API keys, or connection-string credentials in this README or in committed configuration files. Optional external providers require their own accounts and settings. If Gmail settings are absent, the application can use its configured fake email sender.

## Tests and CI

Run the test project from the solution folder:

```powershell
dotnet test .\MediCare.Tests\MediCare.Tests.csproj
```

The GitHub Actions workflow restores and builds the solution for pull requests targeting `main` and pushes to `main`. A successful build check confirms that the solution compiles; it does not replace manual testing of the website.

## Repository structure

```text
Project/Project_Back/MediCare/
  MediCare.Data/       Data layer and EF Core migrations
  MediCare.Services/   Application services and business rules
  MediCare.Tests/      Automated tests
  MediCare.Web/        ASP.NET Core MVC application
docs/                  Architecture, deployment, demo, and testing notes
```
