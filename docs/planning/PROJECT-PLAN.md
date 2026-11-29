# Quorum Project Plan

**Course:** SEN201  
**Group:** 8  
**Deadline:** 4 December 2026  
**Baseline:** 20 November 2026  
**Governing specification:** [Shared project context](../QUORUM-CONTEXT.md)

## 1. Purpose

Quorum is a Windows desktop course registration prototype built with C# and WPF. Students can register for courses. Teachers can create courses and inspect the students enrolled in their courses. The quorum rule determines whether each course is Open, Running or Full.

## 2. Scope

### Student workflows
- Create an account (email, matriculation number, configured department and level) and log in.
- Update profile details and profile photo.
- Browse courses with instructor, department, and level visibility.
- Register for eligible courses (matching department and level unless unrestricted).
- View registered courses and drop a course.

### Teacher workflows
- Create an account (email and configured department) and log in.
- Update profile details and profile photo.
- Create a course with department, level/year, capacity and minimum-to-run values.
- View courses led or co-taught, inspect other course teachers, and assign co-teachers.
- View students enrolled in led or co-taught courses.

### Administrator workflows
- Log in with a provisioned Administrator account and manage profile/photo.
- Browse all courses, create courses, and update course credit weights (1–6).
- View student enrolments across all courses.
- Provision Teachers and Students individually, import Students from CSV, and assign Co-Teachers.
- Configure AcademicPolicy (credit limits, registration dates, optional allowed email domain, allowed departments, allowed levels/years) and Institution Name.

### Explicitly excluded from the promised SRS scope
- Supabase cloud database and Blazor cross-platform web portal (deferred future work).
- Automated SMTP email verification and password reset.
- Payment, timetable management, university portal integration and approval workflows.

Do not add extra features without an explicit team decision.

## 3. Business rules

1. Account registration requires a valid email address (matching any configured `AllowedEmailDomain`), a configured department, and (for students) a configured level/year.
2. A student cannot register for a course restricted to a different department or academic level unless unrestricted.
3. A student cannot register for the same course twice.
4. Registration is rejected when enrolled count is greater than or equal to course capacity, or outside the registration period, or when MaxCredits would be exceeded (MinCredits is advisory).
5. A course is **Full** when enrolled count is greater than or equal to capacity; otherwise **Running** when enrolled count is greater than or equal to MinToRun; otherwise **Open**.

## 4. Architecture

The agreed design uses three layers:

- **Quorum.UI:** WPF windows/views only. It must not contain business rules.
- **Quorum.Logic:** account handling, registration validation and course quorum status.
- **Quorum.Data:** data models, IDataStore contract and JsonDataStore implementation.
- **Quorum.Tests:** automated unit tests for the Logic layer.

The test project is separate from the three application layers. The optional Supabase implementation would implement the same IDataStore contract; the other layers should not need to change.

## 5. Draft data contract

| Type | Fields |
|---|---|
| User | Id, FullName, Username, PasswordHash, Salt, Role, Email, Department, ProfilePhotoPath |
| Student : User | MatricNumber, Level |
| Course | Code, Title, Credits, Capacity, MinToRun, Department, Level, TeacherId, CoTeacherIds |
| Registration | StudentId, CourseCode, RegisteredAt |
| AcademicPolicy | MinCredits, MaxCredits, RegistrationStart, RegistrationEnd, AllowedEmailDomain, Departments, Levels |

IDataStore loads and saves users, courses, registrations and academic policy. Treat this as the active data contract.

## 6. Accounts and security

- Accounts use username, salted password hash and role (Student or Teacher).
- No email verification or password-reset flow is in scope.
- Never commit API keys, credentials or other secrets.
- Passwords must not be stored as plaintext. Use an established .NET password-hashing approach rather than inventing a cryptographic scheme.

## 7. Feasibility

### Technical
The project is feasible as a local Windows WPF application using C#, JSON persistence and a test project. The UI is separated from business rules, allowing the Logic layer to be tested independently.

### Operational
The student and teacher workflows are small and demonstrable using sample accounts and course records. The prototype does not claim integration with PAU's live student information systems.

### Schedule
The delivery window is short. Prioritise the three increments, integrate frequently, and freeze features after 30 November. Supabase is strictly optional.

## 8. Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Scope creep | High | Follow the shared context; freeze features on 30 November. |
| JSON data loss or corruption | High | Validate before saving; test load/save and missing or malformed files. |
| Incorrect duplicate/full/quorum logic | High | Put rules in Logic and cover boundary cases with unit tests. |
| UI contains business rules | Medium | Keep WPF views thin and route actions through Logic. |
| Uneven team contributions | High | Use named owners, GitHub issues and genuine member commits. |
| Late integration | High | Agree interfaces early and integrate each increment. |
| Secrets accidentally committed | High | Keep credentials out of source and review commits. |
| Report/video delayed | High | Capture screenshots and testing evidence as features stabilise. |

## 9. Incremental schedule

| Date | Target |
|---|---|
| By 24 Nov | Increment 1: models, JSON storage, sign-up and login. |
| By 28 Nov | Increment 2: course creation, student registration, duplicate/full/quorum rules. |
| By 29 Nov | Increment 3: teacher enrolment view, admin course creation, validation, polish and unit/JSON tests. |
| By 30 Nov | Increment 4: multi-page WPF overhaul, profiles/photos, co-teachers, CSV import, email domain and dept/level eligibility. |
| 30 Nov | Feature freeze. No new features after this date. |
| 1 Dec | System and acceptance testing; record actual outcomes. |
| 2–3 Dec | Demo video, screenshots, final PDF report and clean-build checks. |
| 4 Dec | Submission deadline. |

Supabase / Web migration is deferred to future work (optional Increment 5) and excluded from the WPF submission.

## 10. Definition of done

- The application builds and runs from a clean checkout on Windows.
- Students can complete the agreed account and registration workflows.
- Teachers can create courses and view their own course enrolments.
- Duplicate and full-course registration attempts are rejected.
- Course status transitions correctly across Open, Running and Full boundaries.
- JSON data survives application restarts.
- Logic unit tests pass and actual test outcomes are recorded.
- Required diagrams, report, screenshots and demo link are included.
