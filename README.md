# Quorum

A Windows desktop **Course Registration System** built with **C# (.NET 10)** and **WPF** for the **SEN201 Software Engineering Group Project (Group 8)**.

Quorum unifies student course registration, instructor course & enrolment management, and administrator academic-policy configuration inside a three-layer desktop application backed by local JSON persistence. Its core mechanism is automatic course quorum evaluation: courses transition across **Open**, **Running**, and **Full** states as enrolments change.

<img width="1920" height="1200" alt="Quorum Application Preview" src="https://github.com/user-attachments/assets/c4824f21-f15d-4df8-95cd-b0ed16cdd80c" />

---

## Features

### Students
- Create an account (with required email, matriculation number, configured department, and academic level/year) and log in.
- Browse available courses with instructor names, department/level eligibility, capacity counters, and live quorum status pills, plus an **Eligible only** filter.
- Register for eligible courses (validating department & level scope, open registration dates, duplicates, capacity, and `MaxCredits`) and receive an advisory warning when below `MinCredits`.
- View registered courses and drop courses.
- Update profile metadata (`FullName`, `Email`, `Department`, `MatricNumber`, `Level`) and upload/remove a profile photo.

### Teachers
- Create an account (with required email and configured department) and log in.
- Create courses with capacity, `MinToRun` quorum threshold, and optional department/level restrictions (new courses default to `3` credits).
- View courses led or co-taught, assign fellow teachers as co-teachers, and inspect instructors across all courses.
- View full details of enrolled students (`MatricNumber`, `FullName`, `Department`, `Level`, `Email`) for courses they teach or co-teach.
- Manage profile details and profile photo.

### Administrators
- First-run onboarding (`AdminSetupView`) to configure the institution name and primary Administrator account.
- Browse all courses, create courses, and update course credit weights (`1–6`).
- View student enrolments across every course.
- Provision Teachers and Students individually, bulk-import Student rosters from `.csv` files, and assign co-teachers to courses.
- Configure `AcademicPolicy`: `MinCredits`, `MaxCredits`, `RegistrationStart`, `RegistrationEnd`, optional `AllowedEmailDomain` (e.g., `pau.edu.ng`), allowed `Departments`, and allowed `Levels`, plus update the institution name.

### UI & Security
- Single-window Windows 11 Fluent WPF interface (`1280 × 720`, minimum `800 × 600`) with automatic Windows Light/Dark theme detection, manual theme toggle, `800 ms` hover tooltips, responsive layouts, and a collapsible multi-page navigation rail.
- PBKDF2 with SHA-256 password hashing (unique per-user salt, `600,000` iterations).

---

## Prerequisites

- **OS:** Windows 10 or Windows 11 (`x64`) to build and run the WPF desktop UI (`Quorum.UI`).  
  *(Note: `Quorum.Data`, `Quorum.Logic`, and `Quorum.Tests` target cross-platform `.NET 10` and can be built/tested on macOS and Linux.)*
- **SDK:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.x`)
- **Optional (for building the `.exe` installer):** [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`ISCC.exe`)

---

## Getting Started (Build & Run)

### 1. Clone the repository

```powershell
git clone https://github.com/serenebliss0/quorum.git
cd quorum
```

### 2. Restore and build the solution

```powershell
dotnet restore Quorum.slnx
dotnet build Quorum.slnx --no-restore --configuration Release
```

### 3. Run the WPF desktop application

```powershell
dotnet run --project src/Quorum.UI/Quorum.UI.csproj
```

On first launch (with no existing Administrator account), Quorum opens **Institution & Admin Setup** so you can set your school name and create the primary Administrator account before accessing login/sign-up.

---

## Running Tests

Run the full automated unit and `JsonDataStore` integration suite (`Quorum.Tests`):

```powershell
dotnet test Quorum.slnx --configuration Release --verbosity normal
```

Or run tests directly without building the Windows-only WPF project (for macOS / Linux / CI logic checks):

```bash
dotnet test tests/Quorum.Tests/Quorum.Tests.csproj --verbosity normal
```

---

## Building the Windows Installer (Inno Setup 6)

To publish a self-contained single-file `win-x64` release and compile a Windows installer (`dist/QuorumSetup-1.0.0-win-x64.exe`):

```powershell
.\installer\build-installer.ps1 -Version "1.0.0"
```

The installer packages the application with a custom icon (`src/Quorum.UI/Assets/quorum.ico`), Start Menu / optional Desktop shortcuts, and Windows Apps & Features uninstaller support—and runs without requiring pre-installed .NET 10 runtimes on target Windows PCs.

---

## Local Data Storage

All application state is persisted locally as JSON under `%LocalAppData%\Quorum\`:

- `users.json` — Student, Teacher, and Administrator accounts (with salted password hashes and profile metadata)
- `courses.json` — Courses, credits, capacity, `MinToRun`, department/level constraints, and co-teacher IDs
- `registrations.json` — Student course registrations and timestamps
- `policy.json` — Active `AcademicPolicy` (`MinCredits`, `MaxCredits`, registration window, `AllowedEmailDomain`, `Departments`, `Levels`)
- `institution.json` — Configured institution name
- `avatars\` — Uploaded user profile images

To reset the app to a fresh first-run state locally, close Quorum and delete `%LocalAppData%\Quorum`.

---

## Architecture & Repository Structure

Quorum enforces a strict three-layer architecture where `Quorum.UI` delegates business rules to `Quorum.Logic`, and `Quorum.Logic` persists data through the `IDataStore` interface implemented in `Quorum.Data`:

```text
docs/
  QUORUM-CONTEXT.md              # Shared project context & architecture rules
  Quorum-SEN201-Project-Report.docx
  planning/                      # Project plan & team contribution log
  requirements/                  # SRS.md (functional, NFRs, scenarios)
  design/                        # PlantUML UML diagrams, PNGs & ui-spec.md
  testing/                       # Test plan & verification cases
installer/
  Quorum.iss                     # Inno Setup 6 installer script
  build-installer.ps1            # Release publish + ISCC build script
src/
  Quorum.Data/                   # Domain models, IDataStore & JsonDataStore
  Quorum.Logic/                  # Auth, Course, Registration & Policy services
  Quorum.UI/                     # Fluent WPF views, gateways, themes & assets
tests/
  Quorum.Tests/                  # Unit & JsonDataStore integration tests (xUnit)
.github/workflows/
  ci.yml                         # Windows .NET 10 build & test CI
  release.yml                    # Tag-based self-contained win-x64 release
```

---

## Documentation & Team

- [Shared Project Context](docs/QUORUM-CONTEXT.md)
- [Software Requirements Specification](docs/requirements/SRS.md)
- [WPF UI Design Specification](docs/design/ui-spec.md)
- [Test Plan](docs/testing/test-plan.md)
- [Team Roles & Contribution Log](docs/planning/team-roles.md)
