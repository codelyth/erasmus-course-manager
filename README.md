<div align="center">

# 🎓 Erasmus Course Manager

### Course Registration & Management System
#### with AI-Powered Face Recognition & Anti-Spoofing

A Windows desktop application for Erasmus students, academicians, and administrators.

![C#](https://img.shields.io/badge/C%23-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Windows Forms](https://img.shields.io/badge/UI-Windows_Forms-0078D4?style=for-the-badge)
![Python](https://img.shields.io/badge/Python-Planned-3776AB?style=for-the-badge&logo=python&logoColor=white)
![PyTorch](https://img.shields.io/badge/PyTorch-Planned-EE4C2C?style=for-the-badge&logo=pytorch&logoColor=white)

![Status](https://img.shields.io/badge/Status-In_Development-155EEF?style=flat-square)
![Academic Project](https://img.shields.io/badge/University_of_Bielsko--Biała-Programming_3_%26_AI_Tools-163B65?style=flat-square)

</div>

---

## 🌍 About the Project

Erasmus Course Manager is an individual semester project developed for the **Programming 3** and **AI Tools** courses at the **University of Bielsko-Biała**.

The application is being developed to help students register for courses, academicians view their assigned courses and students, and administrators manage accounts, courses, and registrations. The C# application includes account management, course management, student enrollment/cancellation, and course rosters with role-based access.

The project combines C# desktop development with a separate Python computer vision service. The planned C# workflows are implemented; final Windows UI acceptance checks and the AI phase follow.

> 🚧 **Current Stage:** C# workflows are implemented and the application builds with zero warnings and zero errors. All 93 service verification checks pass. The newly added Windows screens still require visual and click-through acceptance checks. The Python AI module is not implemented yet.

## ✅ Current Progress

### Completed

- [x] Set up the .NET 10 Windows Forms project and Git repository.
- [x] Implement `User`, `Student`, `Academician`, `Administrator`, `Course`, and `Registration` models.
- [x] Add constructor validation and encapsulated model properties.
- [x] Implement user, course, and registration services with LINQ queries.
- [x] Add registration-created and registration-cancelled C# events.
- [x] Save and load application data as JSON text in a TXT file.
- [x] Implement PBKDF2 password hashing, password login, and logout.
- [x] Add shared session management and role checks in manager methods.
- [x] Add first-run administrator account creation.
- [x] Build the login screen and a shared dashboard adapted to the user's role.
- [x] Show searchable course lists and available capacity.
- [x] Build administrator user management: create, edit, activate/deactivate, and delete accounts.
- [x] Add user search, role filtering, and administrator password reset with confirmation.
- [x] Centralize UI colors, primary button styling, and shared form layout helpers.

### Course, Registration, and Academic Structure Workflows

- [x] Build course creation, editing, deletion, and academician assignment screens.
- [x] Build student enrollment, cancellation, and personal registration screens.
- [x] Display enrolled students for an academician's assigned courses.
- [x] Build administrator registration management and an all-registrations view.
- [x] Add faculty/department CRUD, academic multi-affiliations, primary affiliations, and shared course offerings.
- [x] Add faculty/department catalogue filters and inline department creation.
- [x] Migrate legacy department strings with an automatic pre-migration backup.
- [x] Verify service authorization, capacity rules, persistence, and save-failure behavior with 93 automated checks.

- [x] Add current C# class, component, registration sequence, and authentication diagrams as editable Mermaid sources.

### Remaining

- [ ] Complete Windows visual and click-through checks for the new screens.
- [ ] Develop, train/fine-tune, evaluate, and integrate the Python AI module.
- [ ] Finalize the academic report, diagram exports, and combined C#/AI demo.

## 👥 User Roles

| Role | Available Features |
| --- | --- |
| 🛡️ Administrator | Faculty/department management, account management, password reset, course editing/deletion, academician assignment, student enrollment/cancellation, all-registration search, and course rosters. |
| 👩‍🏫 Academician | Assigned-course search, capacity display, and searchable student rosters for their own courses. |
| 🎒 Student | Course search, available-place filtering, enrollment, personal registrations with ECTS display, and cancellation of their own registrations. |

All three roles currently use **email/password login**. Optional **face recognition login** is planned for the AI phase; password login will remain available.

Screens call the existing service layer. Ownership, role, uniqueness, and capacity checks remain in the managers. Registration events refresh open course and registration tables after a successful save.

## 🧰 Technology Stack

| Area | Technologies | Status |
| --- | --- | --- |
| Desktop application | C#, .NET 10, Windows Forms | All planned C# workflows implemented |
| Application logic | OOP, LINQ, C# Events | Core services implemented |
| Persistence | JSON text in a TXT file, System.Text.Json | Implemented |
| Authentication | PBKDF2-SHA256, random salts, shared session | Implemented |
| Computer vision | Python, OpenCV, MediaPipe | Planned |
| Face recognition | ArcFace-based embeddings | Planned |
| Model development | PyTorch training / fine-tuning | Planned |
| Presentation attack detection | Active liveness and passive anti-spoofing | Planned |
| C#-Python communication | Local FastAPI service | Planned |
| Model interchange | ONNX, if needed | Optional |
| Development tools | Visual Studio 2026, PyCharm, Git, GitHub | Selected tools |

## 🧱 Architecture

The C# application uses one Windows Forms project with separate responsibilities:

| Folder | Responsibility |
| --- | --- |
| `Models/` | Domain entities, the `AppData` container, event arguments, and read-only course/registration summaries. |
| `Services/` | Business rules, authentication, authorization, shared state, and service initialization. |
| `Configuration/` | Central application data paths. |
| `Repositories/` | Loading and saving application data. |
| `Forms/` | Initial setup, login, dashboard, account/course editors, enrollment, and registration/roster screens. |
| `Styling/` | Shared `AppTheme` colors/styles and `FormLayout` helpers. |
| `Interfaces/` | Reserved for component contracts, including future AI integration. |

The domain model uses an abstract `User` class with `Student`, `Academician`, and `Administrator` subclasses, plus normalized `Faculty` and `Department` entities. A `Registration` links one student to one `Course`. Each course may have **zero or one academician**, while an academician may teach multiple courses.

| Component | Responsibility |
| --- | --- |
| `AppServices` | Creates one shared set of services for the application. |
| `AppDataStore` | Holds in-memory data and commits changes only after saving succeeds. |
| `FileRepository` | Serializes and deserializes data, writing through a temporary file before replacing the saved file. |
| `UserManager` | Validates and manages accounts, initial administrator setup, and password resets. |
| `CourseManager` | Manages courses, academician assignments, owning/offered departments, and course validation. |
| `AcademicStructureManager` | Manages faculties/departments and validates shared department selections. |
| `RegistrationManager` | Handles enrollment/cancellation, capacity queries, and registration events. |
| `AuthService` | Verifies credentials, opens a session, and logs out. |
| `UserSession` | Resolves the current active user and applies role/ownership checks. |
| `PasswordHasher` | Creates salted PBKDF2-SHA256 hashes and verifies passwords. |

Forms call the managers; managers apply business rules and use the shared store. Persistence and UI styling each have a dedicated implementation.

### Local Data Storage

Users, courses, registrations, faculties, departments, and both sets of department links are saved together in:

```text
%LocalAppData%\ErasmusCourseManager\Data\application-data.txt
```

The file contains readable JSON text. Saving one data snapshot keeps the related lists together. Data is stored outside the repository and build output folders, so rebuilding the project does not remove saved accounts.

Each Windows user has separate local data. The current version does not synchronize records across computers or provide concurrent multi-user access through a server.

### Academic Structure

A faculty contains departments. Academic institutional affiliations are separate from teaching assignments:

- An academician can belong to multiple departments, including different faculties, with exactly one primary affiliation.
- A course has one owning department and can be offered to multiple departments through `CourseDepartment` links.
- The owning department must be one of the selected offered departments.
- All active academicians remain eligible for course assignment regardless of their institutional affiliations.
- A shared course keeps one course ID, one instructor assignment, one capacity, and one registration per student.
- Students can browse and enroll across departments; their home university is not an enrollment restriction.
- Unit names and codes are managed centrally; links store IDs instead of copied names.
- Faculty names/codes are unique globally; department names/codes are unique within their faculty. Comparisons normalize whitespace and ignore letter case.
- Referenced departments cannot be deleted. Departments can be renamed or moved to another faculty without rewriting linked profiles or course IDs.

Data format version 2 extends the existing TXT snapshot. Legacy academic department names are grouped under **Imported Departments** because the original faculty is unknown. Move those departments into the correct faculties through **Academic Structure**. Existing courses remain unclassified until explicitly edited; no department is guessed for them. The original file is copied to `application-data.txt.pre-structure-v1.bak` before the first save of migrated data.

Read [the academic structure guide](docs/Academic_Structure_Guide.md) before the first update.

### Future AI Integration

The Python module will run separately and communicate with C# through a local FastAPI service. C# will validate the returned user identity and account status before granting access. AI interfaces, the Python client, and model assets have not been implemented yet.

## 📋 Business Rules

The current service layer enforces:

- Unique email addresses across accounts and unique student numbers.
- No duplicate registration for the same student and course.
- No additional enrollment when a course is full.
- No reduction of course capacity below its current enrollment count.
- Cancellation of related registrations before deleting a student or course.
- Assignment only to an existing, active academician.
- Removal of course assignments before deleting or deactivating an academician.
- Protection of the last active administrator from deletion or deactivation.
- Administrator-only account and course management.
- Student access only to their own registrations.
- Academician access only to their assigned courses and those courses' registration lists.
- Password hashing rather than plaintext password storage.
- In-memory changes committed only after the required save succeeds.
- Registration events raised after persistence succeeds.

Initial administrator creation is permitted only when no administrator account exists. Creating additional administrators requires an authenticated administrator. Existing user roles cannot be changed through the user editor.

Face identity and liveness checks will be implemented in the AI phase.

## 🔐 Planned Face Authentication

The proposed pipeline combines:

1. **OpenCV:** Capture camera frames.
2. **MediaPipe:** Detect the face and extract facial landmarks.
3. **Active liveness:** Request randomized blink or head movement challenges.
4. **Passive anti-spoofing:** Evaluate signs of presentation attacks, such as printed photos or screen replays.
5. **ArcFace:** Compare facial embeddings with enrolled templates.
6. **C# account validation:** Check the matched user and open the appropriate dashboard.

The AI phase will include a real **PyTorch training or fine-tuning process**, with the target model and dataset selected during that phase.

> 🧪 Anti-spoofing will be evaluated using genuine and spoof attempts. It is an experimental academic feature and is not assumed to provide perfect protection.

## 🚀 Run the Current Application

### Requirements

- Windows
- Visual Studio 2026 with the **.NET desktop development** workload
- .NET 10 SDK
- Git

### Steps

```bash
git clone https://github.com/codelyth/erasmus-course-manager.git
cd erasmus-course-manager
```

Open `ErasmusCourseManager.slnx` in Visual Studio, set `ErasmusCourseManager.WinForms` as the startup project if necessary, and press **F5**.

### First Run

If the local data has no administrator account, an **Initial Setup** screen opens. Enter a full name, an unused email address, and a password of at least eight characters, then confirm the password. The account is saved before setup completes.

The application then opens **Sign In**. Subsequent launches skip setup while an administrator account exists. No default administrator password is bundled with the application.

### Current Workflow

1. Sign in with an active account.
2. View and search the course catalogue. Academicians see only their assigned courses.
3. As an administrator, open **Academic Structure** to create faculties and departments. In academician forms select affiliated departments and one primary department; course forms select offered departments and one owning department. **Add Department** can create a reusable option without leaving the editor.
4. As an administrator, open **Manage Users** to manage accounts or **Manage Courses** to create/edit courses and assign academicians. Choose **Not Assigned** to clear an assignment.
5. As an administrator, open **Manage Registrations** to enroll active students, search/filter all registrations, and cancel selected registrations.
6. As a student, select a course and choose **Enroll In Course**. Use **My Registrations** to view enrolled courses and cancel a selected registration.
7. As an academician, select one of your assigned courses and choose **View Students**. This list is read-only for academicians.
8. Use **Sign Out** to return to the login screen. Closing the dashboard exits the application.

Email addresses currently act as login identifiers; the app does not send verification or password recovery emails. Account creation is managed by administrators after initial setup.

User, course, and registration changes persist across application restarts. Dates are stored in UTC and converted to local time for display. Password reset confirmation from the previous version is preserved.

Python dependencies and setup instructions will be documented when the AI module is introduced.

## 🗺️ Development Roadmap

| Phase | Focus | Status |
| --- | --- | --- |
| 01 | 🔧 Project Setup and Domain Models | Completed |
| 02 | 🧠 Business Logic and OOP | Core services implemented |
| 03 | 📂 LINQ, Events, and File Persistence | Implemented |
| 04 | 🔑 Password Authentication and Authorization | Implemented |
| 05 | 🖥️ Windows Forms UI | Implemented; Windows UI acceptance pending |
| 06 | 🐍 Python and Computer Vision Fundamentals | Planned |
| 07 | 📷 OpenCV and MediaPipe | Planned |
| 08 | 🧬 ArcFace and PyTorch Model Training / Fine-Tuning | Planned |
| 09 | 🛡️ Liveness Detection and Anti-Spoofing | Planned |
| 10 | 🔗 Python-C# Integration | Planned |
| 11 | 🧪 Testing, Documentation, and Demo | 93 service checks passed; Windows UI and AI evaluation pending |

## 🧪 Verification

The Windows-targeted application was cross-built with .NET SDK 10.0.404 and the Windows Desktop targeting pack: **0 warnings, 0 errors**.

The `verification` console project links the actual application models, services, configuration, and repository. It ran **93 passing checks** using temporary data, including:

- First-administrator setup and repeat-setup rejection.
- Email/student-number/course-code uniqueness.
- Academic assignment and clearing assignments.
- Capacity exhaustion, duplicate enrollment, and capacity reduction rules.
- Role and ownership checks, including access to another academician's roster.
- Student self-enrollment and cancellation.
- Password resets and last-active-administrator protection.
- Polymorphic JSON round trips and persistence after reload.
- Event ordering after a successful save.
- A real filesystem save failure: memory and success events remain unchanged.
- Rejection and preservation of malformed JSON.
- Faculty/department uniqueness, moves, renames, and linked-deletion protection.
- Cross-faculty academic affiliations with exactly one primary department.
- Shared course offerings with one capacity and independent teaching assignments.
- Legacy department migration, backup preservation, and version checks.

Run the checks from the repository root:

```powershell
dotnet run --project verification/CoreChecks.csproj
```

The verifier does not use or overwrite normal application data. Windows forms have not been launched in the Linux verification environment. Follow [the Windows acceptance checklist](docs/CSharp_Acceptance_Checklist.md) for visual layout, clicking through each role, and restart checks.

## 📐 UML Design

The design references include use case, class, component, authentication activity, and face recognition login sequence diagrams. A course registration sequence diagram is also planned for the documentation set.

Current C# diagram sources are stored under `docs/uml/csharp-*.mmd`; they cover the implemented domain, components, password login, and enrollment flow. Existing diagrams that include face recognition remain the future AI design. The academic report and final image exports can be completed after the combined implementation is finalized.

## 👩‍💻 Author

**Yaprak Cihantimur** · [@codelyth](https://github.com/codelyth)

Developed as an individual academic project for **Programming 3 & AI Tools** at the **University of Bielsko-Biała**.
