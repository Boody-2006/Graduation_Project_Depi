# MediCare Demo Script

## Setup

- Use only the team's approved demo environment and test accounts.
- Prepare one Patient, one Doctor, and one Admin account. Do not put passwords in this file or the repository.
- Ensure the Doctor is approved and active, the Patient is active, and a bookable slot is available.
- For the reminder segment, prepare a confirmed appointment within the next 24 hours. If one is unavailable, explain the expected flow and say clearly that the live reminder was not demonstrated.
- Keep Gmail, Twilio, database, and hosting credentials out of recordings and chat.

## Demo order (about 8–10 minutes)

### 1. Admin (2 minutes)

1. Sign in as Admin and open /Admin/Index.
2. Show dashboard counts and navigate to Doctor/Patient management.
3. Show clinic settings or a custom error page. Avoid changing shared demo data unless the team agrees.

### 2. Patient books an appointment (2 minutes)

1. Sign in as Patient and choose a Doctor and available slot.
2. Submit the booking.
3. Show the saved appointment and the Doctor's New appointment request notification.

### 3. Doctor responds; Patient gets a live update (2 minutes)

1. Open a separate browser session as Doctor.
2. Accept/confirm the pending appointment.
3. Show the Patient's notification bell updating without a page refresh.
4. Open the notifications page and mark the notification as read.

### 4. Preferences and email (1–2 minutes)

1. Open Notification Settings and show the event/channel choices.
2. Disable one channel, save, and explain that future events should respect that preference.
3. If outbound Gmail is configured, show the received test email. Identify SMS as fake unless a verified provider is configured.

### 5. Reminder (1–2 minutes)

1. Show a confirmed appointment within 24 hours.
2. Wait for the reminder worker's next polling cycle.
3. Show the patient's reminder and the appointment's ReminderSentAt value or corresponding log.
4. Confirm a later polling cycle does not send a duplicate.

## Closing

- State which external providers and cloud resources are active in this environment.
- Explain that MRI predictions are mock demo output and not for diagnosis.
- Do not present an untested Azure deployment or real SMS as completed.
