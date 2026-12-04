# MediCare — Administrator Guide

This guide explains how clinic administrators use the MediCare Admin Panel (`/Admin`) to manage doctors, patients, medical specializations, and clinic settings.

---

## 1. Accessing the Admin Panel

1. Sign in with an **Admin** account at `/Account/Login`.
2. Click **Admin Panel** in the top navigation bar (routes to `/Admin/Index`).
3. Use the top pill navigation bar inside the Admin Panel to switch between:
   - **Dashboard** (`/Admin/Index`)
   - **Approvals** (`/Admin/PendingDoctors`)
   - **Manage Doctors** (`/Admin/Doctors`)
   - **Manage Patients** (`/Admin/Patients`)
   - **Specializations** (`/Admin/Specializations`)
   - **Clinic Settings** (`/Admin/Settings`)

---

## 2. Admin Dashboard (`/Admin/Index`)

The Admin Home page displays four live summary cards:
- **Total Patients** (with active and blocked breakdown)
- **Total Doctors** (with approved and inactive breakdown)
- **Pending Doctors** (with a direct link to the approval queue)
- **Today's Appointments** (non-cancelled appointments scheduled for today)

It also provides quick-action cards to all Admin management pages and a **Recent Pending Doctor Requests** table for one-click approval.

---

## 3. Approving & Managing Doctors

### 3.1 Doctor Approvals (`/Admin/PendingDoctors`)
Newly registered doctors start with `ApprovalStatus = "Pending"` and cannot log in until approved.
- **Approve:** Sets `ApprovalStatus = "Approved"` and clears any rejection reason.
- **Reject:** Requires a rejection reason, sets `ApprovalStatus = "Rejected"`, and shows the reason to the doctor if they attempt to log in.

### 3.2 Managing Doctors (`/Admin/Doctors` & `/Admin/EditDoctor/{id}`)
- **Search & Filter:** Filter doctors by name/email/city, specialization, or status (`All`, `Active & Approved`, `Deactivated`, `Pending`, `Rejected`).
- **Edit Profile & Specialization:** Click **Edit** to update the doctor's first name, last name, phone number, city, address, consultation fee, and assigned specialization.
- **Deactivate / Activate:** Click **Deactivate** to set `ApplicationUser.IsActive = false` and invalidate the doctor's active session cookie. Deactivated doctors cannot sign in until reactivated.

---

## 4. Managing Patients & Access (`/Admin/Patients`)

- **Search & Filter:** Search patients by full name, email, or phone number, and filter by `All`, `Active Only`, or `Blocked Only`.
- **Block / Unblock:** Click **Block** to set `ApplicationUser.IsActive = false` and update the user's security stamp. Blocked patients are immediately prevented from logging in at `/Account/Login`. Click **Unblock** to restore access.

---

## 5. Managing Specializations (`/Admin/Specializations`)

- **Add Specialization:** Fill in the English name, Arabic name, description, and optional image path (`/img/spec-0.jpg`), then click **Add Specialization**.
- **Edit Specialization:** Click **Edit** next to any specialization to load it into the form, update fields, and click **Update Specialization**.
- **Delete Specialization:** Deletion is only permitted when **0 doctors** are assigned to that specialization. If one or more doctors use it, the delete button is disabled and the backend rejects deletion with a clear message.

---

## 6. Clinic Settings (`/Admin/Settings`)

Configure global clinic defaults:
- **Clinic Name** (required, max 150 chars)
- **Clinic Phone** (required, valid phone format)
- **Clinic Address** (required, max 300 chars)
- **Default Slot Minutes** (10–120 minutes, default `30`)
- **Cancellation Window (Hours)** (1–168 hours, default `24`)

Settings are validated server-side and persisted safely in `App_Data/clinic-settings.json` (and can be backed by the `ClinicSettings` database table once Person 3's Week 4 migration is merged).
