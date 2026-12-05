# CARELINK – Manual test plan

Use fictional data only. Tick a box only after you have run the step yourself.
Record the date and your name in the last column when you finish a section.

Setup: database created with the three scripts, admin created with user-secrets, app running.
Use three browsers (or one normal + two private windows): **Patient**, **Doctor**, **Admin**.

## 1. Landing, Login, Register
- [ ] `/` shows the Teal landing page; buttons go to Register (Patient / Doctor) and Login.
- [ ] Register a Patient (name, email, password with upper + lower + digit, date of birth) → lands on `/Patient/Dashboard`.
- [ ] Register with a weak password / mismatched confirmation → validation messages, no account.
- [ ] Register with an email that already exists → error.
- [ ] Register a Doctor (specialty + license) → lands on the "waiting for approval" page.
- [ ] Register a second doctor with the same license number → error.
- [ ] Wrong password 5 times → account locked message.
- [ ] Logout from every role → back to the landing page; Back button does not reopen private pages.

## 2. Authorization
- [ ] Anonymous user opening `/Patient/Dashboard`, `/Doctor/Dashboard`, `/Admin/Dashboard` → redirected to Login.
- [ ] Patient opening `/Admin/Dashboard` or `/Doctor/Dashboard` → Access denied.
- [ ] Doctor opening `/Admin/Doctors` or `/Patient/Dashboard` → Access denied.
- [ ] Unapproved doctor opening `/AccessRequest/Doctor` → waiting page; POST to Create → denied.

## 3. Admin
- [ ] Admin login → `/Admin/Dashboard` shows counters, pending doctors, latest audit entries.
- [ ] Approve the doctor → doctor can now search patients.
- [ ] Register another doctor and Reject → that doctor can no longer log in.
- [ ] `/Admin/Users` lists accounts; Block a patient → patient cannot log in; Unblock → can log in again.
- [ ] Admin accounts have no Block button.

## 4. Patient medical history
- [ ] My Profile: edit name / date of birth → saved after reload.
- [ ] Conditions, Allergies, Surgeries, Medications: add, edit, delete one item each → list and `/MedicalHistory/Mine` update.
- [ ] Empty or invalid fields → validation errors, nothing saved.
- [ ] Dashboard counters (Conditions / Allergies / Medications / Visits) match the lists.
- [ ] Check in SQL Server that the rows exist (`SELECT * FROM dbo.Allergies` …).

## 5. Access workflow (Doctor ↔ Patient)
- [ ] Doctor searches the Patient ID → name (first name + initial) and age appear, National ID hidden.
- [ ] Unknown Patient ID → "No patient found".
- [ ] Doctor clicks Request Access → status Pending; a second request for the same patient shows "You already have an open request or active access for this patient".
- [ ] Patient dashboard shows the pending request → Reject → doctor sees Rejected.
- [ ] New request → Approve → patient sees the 6-digit code once (refresh: code is gone).
- [ ] Doctor opens Enter Code, types a wrong code → "attempts left" decreases; after 3 wrong → request closed.
- [ ] New request → Approve → doctor enters the right code → the patient's medical history opens with the green "Access granted" banner.
- [ ] Using the same code again → rejected (one-time).
- [ ] Wait for the code to expire (or lower the code lifetime in the `Access` section of `appsettings.json`, see `Services/AccessOptions.cs`) → code no longer works.
- [ ] Patient clicks Revoke → doctor opening `/MedicalHistory/View/PT-…` gets access denied.
- [ ] Doctor with no grant typing `/MedicalHistory/View/PT-…` in the URL → denied (and logged).
- [ ] Doctor adds a Medical Visit while access is active → appears in the patient's Visits; after revoke, adding is denied.

## 6. Audit logs
- [ ] `/AuditLog` (Admin) contains: registered, logged in/out, access requested, approved, rejected, code used, revoked, viewed medical history, denied attempts, medical record add/edit/delete, doctor approve/reject, user block/unblock.
- [ ] Patient dashboard "Recent activity" shows when a doctor viewed the file.
- [ ] Non-admin users cannot open `/AuditLog`.

## 7. UI / responsive
- [ ] Every page uses the Teal theme and the sidebar of its role; active link is highlighted.
- [ ] On a phone-width window the sidebar collapses behind the menu button.
- [ ] No page shows broken icons or an unstyled form.

## Build check
- [ ] `dotnet build` finishes with 0 errors.
- [ ] No `bin/`, `obj/` or secrets are staged in git (`git status`).
