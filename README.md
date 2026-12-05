# MediCare – Clinic Management & Appointment System

## Authentication & Role-Based Access Control (RBAC)

### 1. Default Roles
The system automatically provisions three main roles upon application startup:
- `Admin`: Full clinic management access (represents Clinic Assistant in ERD).
- `Doctor`: Doctor account (subject to administrative approval gate).
- `Patient`: Patient self-service registration and booking.

---

### 2. Administrator Account Provisioning (Secure Configuration)
For security compliance, default administrative credentials are never committed in plaintext to source control.

To seed the initial administrator account (`admin@medicare.com`), configure the secret `Seed:AdminPassword` locally using one of the following methods:

#### Method A: .NET User Secrets (Recommended for Local Development)
The `MediCare.Web` project is configured with a `UserSecretsId`. If initializing from scratch:
```bash
cd Project/Project_Back/MediCare/MediCare.Web
dotnet user-secrets init
dotnet user-secrets set "Seed:AdminPassword" "&lt;YourStrongPasswordHere&gt;"
```

#### Method B: Environment Variable
You can set an environment variable before launching the application:
```bash
# Windows PowerShell
$env:Seed__AdminPassword = "&lt;YourStrongPasswordHere&gt;"

# Windows CMD
set Seed__AdminPassword=&lt;YourStrongPasswordHere&gt;
```

> **Important Security Policy:**  
> If `Seed:AdminPassword` is not configured or left empty, the application will **skip** creating the administrator account and log a warning explaining how to configure it. No hardcoded or default passwords are used.

---

### 3. Role-Based Access Control (RBAC) & Testing
- **Protected Endpoint for Testing:**  
  The endpoint `/Account/AdminOnly` is protected with `[Authorize(Roles = "Admin")]`.
- **Access Denied Redirection:**  
  When an authenticated user without the `Admin` role (e.g. a `Patient` or `Doctor`) attempts to access `/Account/AdminOnly`, ASP.NET Core redirects the user to `/Account/AccessDenied` (HTTP 403 Forbidden).

---

### 4. Database Migrations & Initialization
The database schema and seed data are applied automatically on application startup using Entity Framework Core Migrations (`MigrateAsync()`).

To manually apply migrations via the EF Core CLI:
```bash
dotnet ef database update --project Project/Project_Back/MediCare/MediCare.Data --startup-project Project/Project_Back/MediCare/MediCare.Web
```

---

## MRI Scans (Doctor)

Doctors can upload brain MRI images (JPG/PNG, maximum 5 MB) and attach them to their medical records.

### Features
- Upload MRI images and view uploaded scans.
- AI-powered brain MRI analysis using a real ONNX model.
- Display predicted tumor class and confidence scores.
- Doctor verification or correction of AI predictions.
- Review statuses: `Pending`, `Verified`, and `Corrected`.

### Supported Classes
- `glioma`
- `meningioma`
- `pituitary`
- `notumor`

### Security
- MRI pages are accessible to Doctors only.
- Doctors can only access and review their own scans.
- Uploaded images are stored **outside `wwwroot`**, in `MediCare.Web/App_Data/mri`, so they are never public.
- Images are served only through the protected action `GET /Mri/Image/{id}`, which returns 404 unless the logged-in doctor owns the scan.
- Files are saved with random names, and the saved extension comes from the real file content, not from the uploaded file name.
- Upload validation: JPG/PNG only, maximum 5 MB, and the file signature (first bytes) must be a real JPG or PNG that matches the extension.
- `App_Data/` is excluded from Git, so patient images are never committed.

### AI Model
The system uses a real ONNX model to analyze uploaded brain MRI images.

- **Model file:** `MediCare.Web/Models/mri_model.onnx`
- **Implementation:** `OnnxMriAnalysisService`
- **Integration:** Registered through Dependency Injection in `Program.cs`.
- **Supported classes:** `glioma`, `meningioma`, `pituitary`, and `notumor`.
- The model returns a predicted class and confidence scores.

**Important:** This model is intended for educational and demonstration purposes only. Its predictions must not be used as a substitute for professional medical diagnosis. Doctors must review and verify the results.