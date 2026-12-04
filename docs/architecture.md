# MediCare Architecture

## Purpose

MediCare is an ASP.NET Core MVC clinic application. Patients book appointments and access their records; doctors manage appointments and clinical records; administrators manage clinic users and settings.

## N-tier structure

```mermaid
flowchart TD
    Browser[Patient / Doctor / Admin] --> Web[MediCare.Web<br/>MVC, Controllers, Razor Views, SignalR]
    Web --> Services[MediCare.Services<br/>Application workflows and business rules]
    Services --> Data[MediCare.Data<br/>Entities, Repositories, Unit of Work, EF Core]
    Data --> SQL[(SQL Server)]
    Services --> Email[Email sender: Gmail or Fake]
    Services --> SMS[SMS sender: Twilio or Fake]
    Web --> Realtime[Local SignalR or optional Azure SignalR]
    Web --> Reminder[ReminderBackgroundService]
    Reminder --> Services
```

MediCare.Services calls channel interfaces implemented in MediCare.Web:

- Email: Gmail SMTP when configured; otherwise the fake sender.
- SMS: Twilio when configured; otherwise the fake sender.
- Real-time: local SignalR by default; optional Azure SignalR when its connection string is configured.

ReminderBackgroundService runs in the web host, finds confirmed appointments approaching within 24 hours, asks the notification service to send the reminder, and records ReminderSentAt.

## Patterns

- Dependency injection: Program.cs selects implementations and reads configuration.
- Repository and Unit of Work: services use repositories and save related changes through IUnitOfWork.
- Factory: NotificationFactory creates notification content for appointment events.
- Adapter through interfaces: email and SMS provider details stay behind channel interfaces.
- Background service: a hosted worker checks and sends due reminders.
- SignalR: authenticated users receive in-app updates without refreshing.
- Notification preferences: each delivery channel is checked against the user's saved settings.

## Operational notes

- Store credentials in .NET User Secrets for local development and secure hosting settings in production. Never commit secrets.
- Gmail email was tested locally. Twilio SMS and Azure SignalR are not enabled for this local setup.
- A successful build does not prove end-to-end reminder delivery. Rehearse with a confirmed appointment scheduled within 24 hours.
- MRI analysis currently uses a mock implementation and is for demonstration only.