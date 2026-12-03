# 🎓 Erasmus Course Manager

> A Windows desktop application for Erasmus course registration and management.
> Students enroll in courses, academicians view their rosters, and administrators
> manage accounts and academic structure. AI face login is planned.

![Status](https://img.shields.io/badge/Status-In_Development-2563EB?style=flat)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D4?style=flat)
![Language](https://img.shields.io/badge/Language-C%23-512BD4?style=flat)
![Framework](https://img.shields.io/badge/Framework-.NET_10-512BD4?style=flat)
![UI](https://img.shields.io/badge/UI-WinForms-0078D4?style=flat)

## 📌 Project Overview

An individual project for **Programming 3 & AI Tools** at the **University of Bielsko-Biała**.
The C# workflows are implemented and have passed the current automated checks.
Python face recognition and anti-spoofing are the next development phase.

## ✨ Features

| Role | Features |
| --- | --- |
| Administrator | Manage users, reset passwords, manage faculties/departments and courses, assign academicians, and manage registrations. |
| Academician | Search assigned courses and view their student rosters. |
| Student | Browse and filter courses, enroll, view registrations and ECTS, and cancel enrollment. |

- Email/password authentication with salted PBKDF2 hashes and role-based access.
- Multiple department affiliations per academician, with one primary affiliation.
- Courses shared across departments with one capacity and independent teaching assignments.
- Duplicate enrollment, full-course, linked-deletion, and last-administrator protection.
- Persistent local data and registration events that refresh open tables.

## 🛠️ Tech Stack

| Area | Technologies |
| --- | --- |
| Desktop | C#, .NET 10, Windows Forms |
| Application Logic | OOP, LINQ, Events |
| Storage | JSON text in a TXT file |
| Planned AI | Python, OpenCV, MediaPipe, ArcFace, PyTorch, FastAPI |

## 🚀 Getting Started

**Requirements:** Windows, .NET 10 SDK, and Visual Studio 2026 with the **.NET desktop development** workload.

```powershell
git clone https://github.com/codelyth/erasmus-course-manager.git
cd erasmus-course-manager
```

Open `ErasmusCourseManager.slnx` in Visual Studio and press **F5**.
On first launch, create the initial administrator, then sign in and add faculties,
departments, accounts, and courses. No default administrator credentials are included.

Data is stored per Windows user in
`%LocalAppData%\ErasmusCourseManager\Data\application-data.txt`.
The current version uses local storage without synchronization between computers.

## 🧪 Testing

The latest Windows run passed **106 core checks** and **18 UI scenarios**.
UI tests operate actual WinForms controls and handle native message boxes with isolated test data.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\ui-tests\Run-AllTests.ps1 -OpenReport
```

See the [test guide](ui-tests/README.md) for options and reports.
Physical input, multiple DPI settings, production-process startup, and AI evaluation are outside this suite.

## 🗺️ Roadmap

- [x] C# application, academic structure, authentication, and local persistence.
- [x] Automated core checks and WinForms UI scenarios.
- [ ] Face enrollment, recognition, and active/passive liveness checks.
- [ ] Python service integration and AI evaluation.
- [ ] Final DPI checks, documentation, and distribution package.

## 📚 Documentation

[Academic Structure](docs/Academic_Structure_Guide.md) ·
[Manual Acceptance Checklist](docs/CSharp_Acceptance_Checklist.md) ·
[UML Diagrams](docs/uml/)

## 👩‍💻 Author

**Yaprak Cihantimur** · [@codelyth](https://github.com/codelyth)
