# Quorum: Shared Project Context

> Source of truth for AI-assisted work on Quorum. Follow this file; do not change decisions unless the team explicitly approves the change. Append a short entry to the session log after each planning session.

## 1. Snapshot

- **Project:** Quorum, Course Registration System, SEN201 Software Engineering Group Project, Group 8.
- **Language and UI:** C# with WPF, Windows only.
- **Storage:** Local JSON file by default. Supabase is optional only if time allows.
- **Repository:** https://github.com/serenebliss0/quorum
- **Deadline:** 4 December 2026.
- **Process model:** Incremental, 4 increments implemented (plus optional Increment 5 web/cloud stretch).
- **Goal:** Keep the system simple. Prioritise a working, well-documented, compilable application over extra features.

## 2. Team and proposed roles

Confirm roles with the group; these are proposals, not evidence of completed contributions.

| Member | Proposed role |
|---|---|
| AJAYI Oluwasemire (Serenity) | Project Manager and Lead C# Developer (core logic) |
| OKEKE Kenechukwu | Requirements Analyst and System Modeller (SRS, UML diagrams) |
| OKIKE Tochukwu | QA/Tester and UI Developer (WPF views, test plan and test cases) |

Matriculation numbers are TBD and required for the report.

## 3. Assignment deliverables

Submit one PDF report containing:
1. Project overview and technical, operational and schedule feasibility, plus risk summary.
2. SRS: functional and non-functional requirements and short scenarios.
3. Use-case, class, sequence, activity and system-architecture diagrams.
4. Testing log covering unit, integration, system and acceptance tests, including inputs, expected results, actual results and pass/fail.
5. Public GitHub repository link, well-commented code and commit history showing genuine individual contributions.
6. Publicly viewable demo video link showing core features and edge-case validation.
7. Application screenshots.
8. Group member names, matriculation numbers and roles.

All C# must compile and run without errors. Links must be publicly viewable.

## 4. Scope

### Students can
- Create an account (with required email, matriculation number, configured department and configured academic level) and log in.
- Manage their profile details and profile photo.
- Browse courses (including department, level/year, and assigned instructors).
- Register for eligible courses (matching course department and level unless unrestricted).
- View their registered courses.
- Drop a course.

### Teachers can
- Create an account (with required email and configured department) and log in.
- Manage their profile details and profile photo.
- Create courses, including department, level/year, capacity and minimum-to-run values.
- View courses they lead or co-teach, inspect fellow instructors across courses, and assign co-teachers.
- View students enrolled in courses they lead or co-teach.

### Administrators can
- Log in (provisioned account) and manage their profile and photo.
- Browse all courses, create courses, and edit individual course credit values.
- View students enrolled across all courses.
- Add teachers and students individually, import student rosters via CSV, and assign co-teachers to courses.
- Configure minimum and maximum credit limits, registration periods, optional allowed email domain, allowed departments, allowed academic levels/years, and institution settings.

### Business rules
- Sign-up and provisioning require a valid email (matching `AllowedEmailDomain` when configured), a configured department, and (for students) a configured level.
- A student cannot register for a course restricted to a different department or academic level unless unrestricted (`All Departments` / `All Levels`).
- A student cannot register for the same course twice.
- A student cannot register for a course when enrolled count is greater than or equal to capacity.
- Registrations must respect the configured credit limits and active registration period.
- A course is **Running** once enrolled count is greater than or equal to its minimum-to-run value.
- Course statuses are **Open**, **Running**, and **Full**. Full takes precedence when enrolled count reaches capacity; otherwise Running applies when the minimum-to-run threshold has been met; otherwise the status is Open.

### Stretch / future features (do not promise these in the SRS)
- Supabase storage and Blazor cross-platform web portal (future work outside the current WPF MVP).
- External APIs, SMTP email verification, and event-driven integrations.

Do not add features beyond this scope without an explicit team decision.

## 5. Architecture

Three layers, with clear separation of concerns:

- **Quorum.UI** (WPF): windows and views only; no business rules.
- **Quorum.Logic**: registration rules, account handling, quorum status and academic policy enforcement.
- **Quorum.Data**: data models, the IDataStore interface and JsonDataStore implementation.
- **Quorum.Tests**: unit tests for the Logic layer.

The test project is separate from the three application layers. Supabase, if implemented, is a second IDataStore implementation. Other layers should not need to change.

### Accounts
- Username, salted password hash and role (Student, Teacher or Administrator; Administrator accounts are provisioned).
- No email verification and no password-reset flow.

### Security
- Never commit API keys or secrets. Keep them out of the repository.

## 6. Data contract

Update this contract when the team approves a change.

- **User:** Id, FullName, Username, PasswordHash, Salt, Role, Email, Department, ProfilePhotoPath.
- **Student : User:** MatricNumber, Level.
- **Course:** Code, Title, Credits, Capacity, MinToRun, Department, Level, TeacherId, CoTeacherIds.
- **Registration:** StudentId, CourseCode, RegisteredAt.
- **AcademicPolicy:** MinCredits, MaxCredits, RegistrationStart, RegistrationEnd, AllowedEmailDomain, Departments, Levels.
- **IDataStore:** load and save users, courses, registrations and academic policy (`institution.json` persists InstitutionName).

Keep the model simple and consistent with the three-layer structure. Do not silently add fields or entities.

## 7. Rules for AI helpers

- Follow this file. Do not change a decision unless told to; log approved changes.
- Artifact ownership:
  - **Claude:** architecture, core C# logic orchestration, debugging and review (ChatGPT may step in on code/logic when Claude hits usage limits).
  - **ChatGPT:** report prose, SRS wording, test tables, implementing Gemini's UI designs in C# (WPF), and backup C# code implementation.
  - **Gemini:** diagrams as Mermaid or PlantUML text, and UI design.
- Do not rewrite files owned by another helper. Review and suggest instead.
- Keep code simple, commented and compiling.
- Do not invent library methods; say when unsure.
- Do not add features beyond Section 4.

## 8. Incremental plan

| Increment | Content | Target |
|---|---|---|
| 1 | Models, JSON storage, sign-up and login | By 24 November |
| 2 | Course creation, student registration, duplicate/full/quorum rules | By 28 November |
| 3 | Teacher view, Admin course creation, validation, polish and tests | By 29 November |
| 4 | Multi-page WPF overhaul, profiles/photos, co-teachers, CSV import, domain & dept/level eligibility | By 30 November |
| 5 (future/optional) | Cross-platform Blazor/Supabase implementation | Future work |

Then complete system and acceptance testing on 1 December, video and PDF on 2–3 December, and submit on 4 December. No new features after 30 November.

## 9. Current state

- **On `feat/increment-4` (Increment 4 WPF overhaul & rich profiles/co-teaching):**
  - `Quorum.Data`: Extended `User` (`Email`, `Department`, `ProfilePhotoPath`), `Student` (`Level`), `Course` (`CoTeacherIds`), and `AcademicPolicy` (`AllowedEmailDomain`), with polymorphic `JsonDataStore.SaveUsers` preservation.
  - `Quorum.Logic`: Added profile updates (`AuthService.UpdateUserProfile`), institutional email-domain enforcement across sign-up/profile/imports, Admin bulk student CSV import (`AuthService.ImportStudentsFromCsv`), directory lookups (`GetTeachers`, `GetStudents`), and co-teacher assignment/visibility (`CourseService.AssignCoTeacher`, `GetCourseTeachers`, plus co-teacher enrolment access in `RegistrationService`).
  - `Quorum.UI`: Replaced scrolling all-in-one dashboards with dedicated sidebar-switched pages across `StudentView`, `TeacherView`, and `AdminView` (adding `Students & CSV Import` and `Allowed Institutional Email Domain`), fixed the collapsed rail icon clipping bug via centered `NavRailHelper` styling, and added shared `ProfilePanel` (avatar upload + full metadata) and `Course Teachers` / co-teaching pages.
  - `Quorum.Tests`: Added `Increment4ProfileAndFacultyTests` covering metadata persistence, profile updates, co-teaching authorization, email-domain restriction, and Admin CSV student import.
- **On `main`:** Remains untouched at `c41ef3e` (Increments 1–3).
- **Remaining:** Keep placeholder `Class1.cs` files intact for teammate checkpoints, verify/merge `feat/increment-4` when ready, re-export `Use Case Diagram.png`, complete system & acceptance testing in `docs/testing/test-plan.md`, record demo video + screenshots, and export `docs/PROJECT-REPORT.md` to PDF by 4 December.
- Do not report an item as completed unless there is evidence.

## 10. Session log (append only)

- **2026-11-20:** Chose the name Quorum. Agreed WPF, local JSON by default, Supabase optional behind IDataStore, student and teacher scope, three-layer architecture, draft data contract and incremental schedule.
- **2026-11-20:** Consolidated shared project context as the governing source of truth. Confirmed that earlier console, administrator and SQLite proposals are superseded.
- **2026-11-20:** Updated AI helper roles: Gemini also owns UI design; ChatGPT also implements UI designs in C# (WPF) and serves as backup C# coder when Claude hits limits; Claude remains lead for logic orchestration, architecture, debugging, and review.
- **2026-11-20**: Expanded Quorum's user model to three roles:
  Student, Teacher and Administrator. Administrators have
  full configuration authority over academic policies,
  credit limits, individual course credit values,
  registration periods and system settings. Confirmed
  external APIs and event-driven integrations as future
  possibilities outside the current MVP.
- **2026-11-20:** Synced Sections 4, 5, and 6 of `QUORUM-CONTEXT.md` with the Administrator role, academic policy/credit-limit rules, and `PROJECT-REPORT.md`.
- **2026-11-21:** Scaffolded and pushed the solution (.NET 10, WPF UI, xUnit tests, UI -> Logic -> Data references). WPF confirmed over Avalonia and WinForms. Removed duplicate docs/CONTEXT.md; this file is the single source of truth.
- **2026-11-21:** Administrator role retained in the MVP. AcademicPolicy is limited to MinCredits, MaxCredits, RegistrationStart and RegistrationEnd. Only administrators can change course credits; teachers cannot set or edit them, and new courses start with a default of 3 credits. Admins browse courses, edit credit values, view enrolments across all courses and configure the AcademicPolicy. Registration is blocked outside the registration period or when MaxCredits would be exceeded; MinCredits is advisory (shown as a warning, not blocking). Increment 2 covers the credit and period rules; Increment 3 covers the admin screens.
- **2026-11-21:** Logic-layer contract locked: methods that can fail by a business rule return OperationResult (IsSuccess, Message). Admin-only and teacher-only operations take an acting User and are enforced in the Logic layer (CreateCourse: Teacher; UpdateCourseCredits and SavePolicy: Administrator; GetCourseEnrolments: the course's teacher or an Administrator). New courses default to 3 credits.
- **2026-11-21:** Validation rules: credits must be a whole number from 1 to 6 and the course must exist; AcademicPolicy requires MinCredits >= 0, MaxCredits >= MinCredits, and RegistrationEnd after RegistrationStart. Policy and credit changes apply to future registrations only; existing registrations are not re-checked.
- **2026-11-21:** All UML diagrams accepted and stored in docs/design (use case, class A and B, three sequence diagrams, activity, architecture). Class diagram B method names are the locked Logic-layer contract. Next: Increment 1 code.

- **2026-11-21:** Drafted `docs/requirements/SRS.md` and `docs/testing/test-plan.md` from Section 4 of this context and the accepted PlantUML diagrams in `docs/design`. Recorded the functional scope, service validation branches, credits 1–6, policy bounds, actor authorisation, duplicate-username and wrong-password cases, password hashing and JSON persistence. Test-plan Actual Result and Pass/Fail columns are intentionally blank pending real execution.

- **2026-11-25:** Implemented the first coding increment and pushed the changes to `main` in three commits:
  - `e1fb79a`: Added the `UserRole` enum with Student, Teacher and Administrator roles.
  - `3de6547`: Added the data models: `User`, `Student`, `Course`, `Registration` and `AcademicPolicy`.
  - `c068a1a`: Implemented `IDataStore`, `JsonDataStore`, `OperationResult`, `PasswordHasher`, `AuthService` and the `InMemoryDataStore` test fake.

- **2026-11-25:** Current implementation details:
  - Data models are located in `src/Quorum.Data/Models/`.
  - `IDataStore` and `JsonDataStore` are located in `src/Quorum.Data/Storage/`.
  - Authentication services are located in `src/Quorum.Logic/Services/`.
  - Passwords are hashed using PBKDF2 with SHA-256, individual random salts, 600,000 iterations and 32-byte derived hashes.
  - Student registration checks for duplicate usernames and matriculation numbers.
  - Teacher registration checks for duplicate usernames.
  - Login uses case-insensitive username matching and verifies password hashes.
  - JSON persistence uses the user's Local Application Data directory under `Quorum`, with an optional custom directory for testing.
  - Student records are deserialized as `Student` instances to preserve matriculation numbers.

- **2026-11-25:** Authentication unit tests and an in-memory data store have been added. However, the test class `AuthServiceTests` is currently located at `tests/Quorum.Tests/Fakes/UnitTest1.cs`. It should be moved to `tests/Quorum.Tests/AuthServiceTests.cs`. The original `tests/Quorum.Tests/UnitTest1.cs` remains as an empty template and should be removed.

- **2026-11-25:** Increment 1 implementation has been pushed, but completion is not yet verified. `dotnet test` has not been confirmed. Dedicated JSON persistence tests are still required. Administrator provisioning has also not been implemented.
- **2026-11-26:** Built single-window Fluent WPF UI (`MainWindow` 1280x720, Light/Dark themes, responsive `< 960 px` views, `IQuorumGateway`), moved `AuthServiceTests` to `tests/Quorum.Tests/UnitTest1.cs`, added `.github/workflows/ci.yml` and `.github/workflows/release.yml`, verified `dotnet build` & `dotnet test` (`11 / 11` passed), and merged PR #1 into `main` (`132f9b6`).
- **2026-11-26 (PM-approved UX & onboarding update on `feat/ui-polish`):** Added `SplashView`, first-run `AdminSetupView` (School/University Name + Administrator provisioning into `IDataStore`), split `AuthView` with unclipped `TabControl` tabs, Windows system theme auto-detection (`AppsUseLightTheme`), `≡ Menu` collapsible navigation rails, `800 ms` hover tooltips (explaining `MinToRun`, `Capacity`, `Credits`, `Status`, and policy fields), and `Institution Settings` + `Add Teacher` in `AdminView`. Synced Figma (`02 · Wireframes`, `03 · High Fidelity (Light)`, `04 · High Fidelity (Dark)`) and `docs/design/ui-spec.md`.
- **2026-11-29 (Increment 3 polish & Admin course creation):** Confirmed `Administrator` can also create courses (`CourseService.CreateCourse`), added `Create Course` UI card in `AdminView`, updated `docs/design/uc-use-case.puml`, `docs/requirements/SRS.md`, `docs/design/ui-spec.md`, and `docs/testing/test-plan.md`, added `AdministratorCanCreateCourse` + `JsonDataStoreIntegrationTests` (`TC-INT-001`–`TC-INT-008`), and intentionally kept empty `Class1.cs` files for group member checkpoints.
- **2026-11-29 (Increment 4 on `feat/increment-4`):** Overhauled WPF `StudentView`, `TeacherView`, and `AdminView` from single scrolling dashboards into multi-page navigation (`NavRailHelper`), fixed collapsed rail icon clipping (`64 px` centered icons), added `User`/`Student` metadata (`Email`, `Department`, `Level`, `ProfilePhotoPath`), reusable `ProfilePanel`, co-teacher assignment & cross-course instructor visibility (`Course.CoTeacherIds`, `CourseService.AssignCoTeacher`, `GetCourseTeachers`), required institutional email/department/level validation, Admin-configured `Departments` & `Levels`/`Years`, course department+level eligibility enforcement (`RegistrationService.Register`), optional `AllowedEmailDomain`, and Admin student provisioning + CSV import (`AuthService.ImportStudentsFromCsv`). Kept `main` untouched.
