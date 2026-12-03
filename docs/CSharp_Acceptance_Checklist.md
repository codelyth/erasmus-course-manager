# C# Acceptance Checklist

This update is based on the source ZIP supplied on 25 November plus the password-reset confirmation fix. It preserves Title Case control captions and avoids long dashes.

## Installation

1. Stop the running application.
2. Copy the `ErasmusCourseManager.WinForms` folder into your existing repository, replacing matching source files. Keep the existing `.git` folder and any existing documentation/AI assets.
3. Copy `README.md`, `verification`, and the new documentation alongside the project. The included solution adds the verifier as a second project; it can also be run without changing your existing solution.
4. Set `ErasmusCourseManager.WinForms` as the startup project in Visual Studio.
5. Build and press F5. Existing accounts/data use the same path and file format. Do not delete the data file.

## Verified in the Development Environment

- Windows-targeted cross-build with .NET SDK 10.0.404: 0 warnings, 0 errors.
- Core verification console: 93 passing checks.
- Tests use temporary directories, not normal application data.
- Windows forms were not rendered or clicked in this Linux environment.

## Administrator

- [ ] Sign in with your existing administrator account.
- [ ] Manage Users: confirm the existing accounts and password reset success message.
- [ ] Create two active students and two academicians for the scenarios below.
- [ ] Academic Structure: add two faculties and at least one department per faculty.
- [ ] Add an academician with two affiliations from different faculties and select one primary department.
- [ ] Manage Courses: select offered departments and an owning department, set capacity 1, and assign an academician from a different department.
- [ ] Edit the name/ECTS/capacity and verify the updated values.
- [ ] Assign a different academician, then choose Not Assigned, then reassign the first.
- [ ] Duplicate course code, including different letter case, is rejected.
- [ ] Manage Registrations: enroll the first student in the capacity-1 course.
- [ ] Enrollment of the second student is rejected because the course is full.
- [ ] Duplicate enrollment of the first student is rejected.
- [ ] View Students shows student number, email, university, and registration date.
- [ ] Search and filter the all-registrations view by student or course.
- [ ] Course/student deletion is rejected while registrations exist.
- [ ] Cancelling the registration restores the available place.
- [ ] An empty test course can be deleted after confirmation.
- [ ] Registration events refresh the open catalogue and registration list.

## Student

- [ ] Sign in as an active student; administration buttons are absent.
- [ ] Search courses and toggle Available Places Only.
- [ ] Select a course and choose Enroll In Course; confirm success.
- [ ] Registration Status changes to Registered.
- [ ] My Registrations shows only this student's courses and displayed ECTS total.
- [ ] Cancel Registration restores capacity and clears registration status.
- [ ] Empty searches/lists and actions with no selected row give clear feedback.

## Academician

- [ ] Sign in as the academician assigned to the course.
- [ ] Only assigned courses appear.
- [ ] Select a course and open View Students.
- [ ] Search the roster by name, student number, email, or course.
- [ ] Enrollment/cancellation and administration controls are absent.
- [ ] An academician with no assigned courses sees an empty list without a crash.

## Persistence and Layout

- [ ] Close/reopen the app; course edits and registrations remain saved.
- [ ] Sign Out returns to the login screen; dashboard X exits the application.
- [ ] Test resizing and Windows scaling at 100%, 125%, and 150% where available.
- [ ] Check that action buttons, tables, editor fields, and scrollbars remain usable.

## Main Files and Responsibilities

- `CourseEditorForm`: one form for creation, editing, and academician assignment.
- `CourseManagementForm`: administrator course list and delete flow.
- `EnrollmentForm`: administrator student/course selection.
- `RegistrationsForm`: shared, role-restricted personal registrations, all registrations, and course rosters.
- `DashboardForm`: role actions, catalogue, student enrollment, and event subscriptions.
- `CourseSummary` and `RegistrationSummary`: display data without password hashes.
- `FormLayout`: common grid, form field, button, and list layout helpers.
- `FileRepository`: optional file path for isolated verification; default production path unchanged.

## Academic Structure Update

- [ ] Old academic department names appear under Imported Departments.
- [ ] Move an imported department to its actual faculty; existing affiliations remain linked.
- [ ] Existing course records can still be browsed before classification.
- [ ] Editing a legacy course requires choosing offered and owning departments.
- [ ] Add Department in an academician/course editor makes the new option available in subsequent editors and after restart.
- [ ] Changing the checked departments keeps the primary dropdown restricted to checked choices.
- [ ] Course filters show a shared course under every offered department/faculty.
- [ ] A shared course uses one capacity across all departments.
- [ ] A referenced department cannot be deleted; an empty department/faculty can be deleted.
- [ ] A renamed faculty/department is reflected in profiles and course tables.
- [ ] Before the first migrated save, the exact old data is backed up as application-data.txt.pre-structure-v1.bak.
- [ ] Check the enlarged editors and department picker at 100%, 125%, and 150% scaling.

## Remaining Outside C# Workflows

Python/AI face recognition, liveness detection, anti-spoofing, model training/fine-tuning, integration, and final academic report/demo remain future work. Shared multi-computer server deployment is outside this local TXT-based version.
