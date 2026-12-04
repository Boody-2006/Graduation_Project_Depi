# MediCare - Database Documentation

Database: SQL Server (LocalDB in development, Azure SQL in production).
Access: Entity Framework Core, Code First. Controllers never use the DbContext;
the flow is Services -> Unit of Work -> Repositories.

Tables marked **(Week 4)** were added in the Week 4 migration.

## 1. ERD

```mermaid
erDiagram
    ApplicationUser ||--o| Patient : "is a"
    ApplicationUser ||--o| Doctor : "is a"
    ApplicationUser ||--o| Assistant : "is a (Admin)"
    ApplicationUser }o--o| HomeAddress : "lives at"
    ApplicationUser ||--o{ Notification : receives
    ApplicationUser ||--o{ NotificationPreference : chooses

    Specialization ||--o{ Doctor : has
    Doctor ||--o{ DoctorSchedule : "works on"
    Doctor ||--o{ DoctorVacation : takes
    Doctor ||--o{ Appointment : gives
    Patient ||--o{ Appointment : books

    Appointment ||--o| MedicalRecord : "ends with"
    Appointment ||--o| DoctorReview : "is reviewed by"
    Appointment ||--o| Appointment : "rescheduled to"

    MedicalRecord ||--o| Prescription : has
    Prescription ||--o{ PrescriptionItem : contains
    MedicalRecord ||--o{ MedicalDocument : "has files"
    MedicalRecord ||--o{ MriScan : has
    MriScan ||--o{ MriAnalysis : "analysed by"
    Patient ||--o{ MriScan : owns
    Doctor ||--o{ MriScan : uploads
    Doctor ||--o{ MriAnalysis : verifies
```

`ClinicSettings` has no relationships: it always holds one row (Id = 1).

## 2. Data dictionary

### ApplicationUser (AspNetUsers)
| Column | Type | Notes |
|---|---|---|
| Id | string (PK) | Identity key |
| FirstName, LastName | string | required |
| Gender | string? | |
| ProfileImage | string? | |
| CreatedAt | datetime | |
| IsActive | bool | false = blocked user, cannot log in |
| AddressId | int? (FK) | -> HomeAddress |

### HomeAddress
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| City, Street | string | |

### Patient
| Column | Type | Notes |
|---|---|---|
| Id | string (PK, FK) | = ApplicationUser.Id |
| DateOfBirth | date | Age is calculated in code, not stored |
| BloodType, MedicalHistory, Allergies | string? | |

### Doctor
| Column | Type | Notes |
|---|---|---|
| Id | string (PK, FK) | = ApplicationUser.Id |
| ConsultationFee | decimal | revenue = sum for Done appointments |
| City | string | |
| Address | string? | |
| ApprovalStatus | string | Pending / Approved / Rejected |
| RejectionReason | string? | |
| AverageRating | double? | average of DoctorReview.Rating |
| SpecializationId | int (FK) | -> Specialization |

### Assistant (Admin account)
| Column | Type | Notes |
|---|---|---|
| Id | string (PK, FK) | = ApplicationUser.Id |

### Specialization
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| Name, NameAr | string | English / Arabic name |
| Description, ImageUrl | string | |

### DoctorSchedule
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| DayOfWeek | int | |
| StartTime, EndTime | time | working hours |
| SlotMinutes | int | appointment length |
| IsActive | bool | |
| DoctorId | string (FK) | -> Doctor |

### DoctorVacation
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| StartDate, EndDate | date | no slots in this range |
| Reason | string? | |
| DoctorId | string (FK) | -> Doctor |

### Appointment
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| AppointmentDate | datetime | the day |
| StartTime | time | |
| Type | string | e.g. Consultation |
| Status | string | Pending, Confirmed, Done, Cancelled, Rejected, Rescheduled |
| Notes | string? | |
| CancelReason | string? | why it was cancelled |
| CancelledBy | string? | who cancelled it |
| Fee | decimal | copied from Doctor.ConsultationFee at booking |
| PaymentStatus | string | no payment gateway |
| CreatedAt | datetime | |
| ReminderSentAt | datetime? | **(Week 4)** set when the 24-hour reminder is sent, so it is never sent twice |
| DoctorId | string (FK) | -> Doctor |
| PatientId | string (FK) | -> Patient |
| RescheduledFromId | int? (FK) | -> Appointment (the old appointment, when rescheduled) |

Unique filtered index on (DoctorId, AppointmentDate, StartTime) for active statuses (Pending, Confirmed, Done): prevents double booking.

### MedicalRecord
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| Symptoms, Diagnosis, TreatmentNotes | string? | |
| CreatedAt | datetime | |
| AppointmentId | int (FK) | -> Appointment |

### Prescription
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| CreatedAt | datetime | |
| MedicalRecordId | int (FK) | -> MedicalRecord |

### PrescriptionItem
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| MedicationName, Dosage, Frequency, Duration | string | |
| Instructions | string? | |
| PrescriptionId | int (FK) | -> Prescription |

### MedicalDocument (Week 4)
The file itself is stored in a private folder (setting `Documents:StoragePath`), not in the database.

| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| OriginalFileName | string(260) | shown to the user |
| StoredFileName | string(100) | random GUID name used on disk |
| ContentType | string(100) | pdf, jpeg or png |
| FilePath | string(260) | |
| FileSize | long | bytes, max 10 MB |
| UploadedAt | datetime | |
| MedicalRecordId | int (FK) | -> MedicalRecord |

Download is allowed only for the doctor and the patient of that visit.

### DoctorReview (Week 4)
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| Rating | int | check constraint: 1 to 5 |
| Comment | string(1000)? | |
| CreatedAt | datetime | |
| AppointmentId | int (FK, unique) | one review per appointment |

The doctor is found through the appointment (Appointment.DoctorId).

### NotificationPreference (Week 4)
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| UserId | string (FK) | -> ApplicationUser |
| NotificationType | string(50) | |
| EmailEnabled, SmsEnabled, InAppEnabled | bool | default true |
| UpdatedAt | datetime | |

Unique index on (UserId, NotificationType). No row means everything is ON.

### ClinicSettings (Week 4)
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | always 1 (seeded by the migration) |
| ClinicName | string(150) | default "MediCare Clinic" |
| PhoneNumber | string(30) | |
| Address | string(300) | |
| DefaultSlotMinutes | int | default 30 |
| CancellationWindowHours | int | default 24 |

### Notification
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| UserId | string (FK) | -> ApplicationUser |
| Title, Message, Type | string | |
| IsRead | bool | |
| CreatedAt | datetime | |
| AppointmentId | int? | related appointment |

### MriScan
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| ImagePath | string | |
| OriginalFileName | string | |
| UploadedAt | datetime | |
| MedicalRecordId | int (FK) | -> MedicalRecord |
| PatientId | string (FK) | -> Patient |
| DoctorId | string (FK) | -> Doctor |

### MriAnalysis
| Column | Type | Notes |
|---|---|---|
| Id | int (PK) | |
| MriScanId | int (FK) | -> MriScan |
| PredictedClass | string | |
| Confidence | double | |
| ClassScores | string? | |
| ModelVersion | string? | |
| HeatmapPath | string? | |
| AnalyzedAt | datetime | |
| ReviewStatus | string | the doctor verifies the result |
| DoctorNotes | string? | |
| ReviewedAt | datetime? | |
| ReviewedByDoctorId | string? (FK) | -> Doctor |

## 3. Seed data
- Roles and the admin account (the password comes from `Seed:AdminPassword`, never from code).
- `ClinicSettings` row with Id = 1 (inserted by the migration).
- Demo data (`Week4DataSeeder`): runs only in Development, or when the setting
  `Seed:DemoData = true`. It never runs on Production by default.
  It sets default consultation fees, adds 10 past Done appointments for each approved doctor
  (marked `[demo seed]` in `Notes`) and reviews for about 70% of them,
  so the charts and the revenue report are not empty. It runs only once.

## 4. Migrations
1. `initCreate`
2. `AddMedicalRecordsAndPrescriptions`
3. `AddNotificationsAndMri`
4. `20261203112007_DoctorReview` - DoctorReviews, MedicalDocuments, NotificationPreferences, ClinicSettings, Appointment.ReminderSentAt