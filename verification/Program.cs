using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Repositories;
using ErasmusCourseManager.WinForms.Services;

// Runs the actual application services against isolated temporary files.
// Does not read or overwrite the user's normal application data.
int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAILED: " + name);
    Console.WriteLine("PASS: " + name);
    passed++;
}
void Reject<T>(Action action, string name) where T : Exception
{
    try { action(); }
    catch (T) { Check(true, name); return; }
    throw new Exception("FAILED (operation accepted): " + name);
}

string directory = Path.Combine(Path.GetTempPath(), "EcmCoreChecks", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
try
{
    string path = Path.Combine(directory, "application-data.txt");
    var repository = new FileRepository(path);
    var store = new AppDataStore(repository);
    var hasher = new PasswordHasher();
    var session = new UserSession(store);
    var structure = new AcademicStructureManager(store, session);
    var users = new UserManager(store, hasher, session, structure);
    var auth = new AuthService(store, hasher, session);
    var courses = new CourseManager(store, session, structure);
    var registrations = new RegistrationManager(store, session);
    const string password = "Verification123!";

    Check(users.NeedsInitialSetup, "Initial setup is required on a clean installation");
    users.CreateInitialAdministrator("Root Admin", "root@example.com", password);
    Check(!users.NeedsInitialSetup, "Initial setup closes after the first administrator");
    Reject<InvalidOperationException>(() => users.CreateInitialAdministrator("Other", "other@example.com", password),
        "Initial setup cannot create a second administrator");
    Reject<UnauthorizedAccessException>(() => courses.SearchCourses(), "Anonymous course listing is blocked");
    auth.LoginWithPassword("root@example.com", password);
    int faculty1 = structure.AddFaculty("ENG", "Engineering Faculty");
    int faculty2 = structure.AddFaculty("SCI", "Science Faculty");
    int d1 = structure.AddDepartment(faculty1, "CSE", "Computer Engineering");
    int d2 = structure.AddDepartment(faculty1, "EEE", "Electrical Engineering");
    int d3 = structure.AddDepartment(faculty2, "MAT", "Mathematics");
    users.AddAdministrator("Backup Admin", "backup@example.com", password);
    users.AddStudent("Student One", "one@example.com", password, "001", "University One");
    users.AddStudent("Student Two", "two@example.com", password, "002", "University Two");
    users.AddStudent("Student Three", "three@example.com", password, "003", "University Three");
    users.AddAcademician("Teacher One", "teacher1@example.com", password, new[] { d1, d2 }, d1);
    users.AddAcademician("Teacher Two", "teacher2@example.com", password, new[] { d3 }, d3);
    int Id(string email) => store.Users.Single(u => u.Email == email).Id;
    int s1 = Id("one@example.com"), s2 = Id("two@example.com"), s3 = Id("three@example.com");
    int a1 = Id("teacher1@example.com"), a2 = Id("teacher2@example.com");
    Reject<InvalidOperationException>(() => users.AddStudent("Duplicate", "ONE@example.com", password, "004", "Uni"),
        "Email uniqueness is case insensitive");
    Reject<InvalidOperationException>(() => users.AddStudent("Duplicate", "unique@example.com", password, "001", "Uni"),
        "Student numbers are unique");
    Reject<InvalidOperationException>(() => users.AddAdministrator("Bad", "invalid-address", password),
        "Invalid email addresses are rejected");
    courses.AddCourse("CS1", "Small Course", 1, 5, a1, new[] { d1, d2 }, d1);
    courses.AddCourse("CS2", "Larger Course", 2, 4, a2, new[] { d3 }, d3);
    courses.AddCourse("CS3", "Unassigned Course", 5, 3, null, new[] { d1, d3 }, d3);
    int c1 = store.Courses.Single(c => c.Code == "CS1").Id;
    int c2 = store.Courses.Single(c => c.Code == "CS2").Id;
    int c3 = store.Courses.Single(c => c.Code == "CS3").Id;
    Reject<InvalidOperationException>(() => courses.AddCourse("cs1", "Duplicate", 5, 5, null, new[] { d1 }, d1), "Course codes are unique");
    Reject<InvalidOperationException>(() => courses.AssignAcademician(c3, s1), "Students cannot be assigned as academicians");
    courses.AssignAcademician(c3, a1);
    Check(courses.GetCourseById(c3).AcademicianId == a1, "Academician assignment is saved");
    courses.AssignAcademician(c3, null);
    Check(courses.GetCourseById(c3).AcademicianId is null, "Academician assignment can be cleared");

    int created = 0, cancelled = 0;
    registrations.RegistrationCreated += (_, e) =>
    {
        if (!repository.Load().Registrations.Any(r => r.Id == e.Registration.Id))
            throw new Exception("Event preceded the save");
        created++;
    };
    registrations.RegistrationCancelled += (_, e) =>
    {
        if (repository.Load().Registrations.Any(r => r.Id == e.Registration.Id))
            throw new Exception("Cancellation event preceded the save");
        cancelled++;
    };
    registrations.RegisterStudent(s1, c1);
    Check(created == 1 && registrations.GetAvailableCapacity(c1) == 0, "Enrollment saves before its event and consumes capacity");
    Reject<InvalidOperationException>(() => registrations.RegisterStudent(s1, c1), "Duplicate enrollment is rejected");
    Reject<InvalidOperationException>(() => registrations.RegisterStudent(s2, c1), "A full course rejects another student");
    Check(created == 1, "Rejected registrations do not publish success events");
    registrations.RegisterStudent(s1, c2);
    registrations.RegisterStudent(s2, c2);
    Reject<InvalidOperationException>(() => courses.UpdateCourse(new Course(c2, "CS2", "Larger Course", 1, 4, a2, d3)),
        "Capacity cannot fall below current enrollment");
    Reject<InvalidOperationException>(() => courses.RemoveCourse(c1), "A course with registrations cannot be deleted");
    Reject<InvalidOperationException>(() => users.RemoveUser(s1), "A student with registrations cannot be deleted");
    var teacher = (Academician)users.GetUserById(a1);
    Reject<InvalidOperationException>(() => users.UpdateUser(new Academician(teacher.Id, teacher.FullName,
        teacher.Email, teacher.PasswordHash, false)), "An assigned academician cannot be deactivated");
    var spareStudent = (Student)users.GetUserById(s3);
    users.UpdateUser(new Student(spareStudent.Id, spareStudent.FullName, spareStudent.Email,
        spareStudent.PasswordHash, spareStudent.StudentNumber, spareStudent.HomeUniversity, false));
    Reject<InvalidOperationException>(() => registrations.RegisterStudent(s3, c3), "Inactive students cannot enroll");

    auth.LoginWithPassword("teacher1@example.com", password);
    Check(courses.SearchCourses().All(c => c.AcademicianId == a1), "Academicians only see assigned courses");
    Check(registrations.GetRegistrationSummaries(c1).Single().StudentId == s1, "Academicians can view their course roster");
    Reject<UnauthorizedAccessException>(() => registrations.GetRegistrationSummaries(c2), "Another academician's roster is blocked");
    Reject<UnauthorizedAccessException>(() => registrations.GetRegistrationSummaries(), "Academicians cannot list all registrations");
    Reject<UnauthorizedAccessException>(() => courses.GetCourseById(c2), "Direct access to another academician's course is blocked");
    Reject<UnauthorizedAccessException>(() => registrations.CancelRegistration(s1, c1), "Academicians cannot cancel student registrations");
    Reject<UnauthorizedAccessException>(() => users.SearchUsers(), "Academicians cannot list all user accounts");

    auth.LoginWithPassword("one@example.com", password);
    Check(registrations.GetRegistrationSummaries().All(r => r.StudentId == s1), "Student registration summaries are scoped to the current student");
    Check(courses.SearchCourseSummaries().Single(c => c.Id == c1).IsRegistered, "The catalogue shows the current student's enrollment status");
    Reject<UnauthorizedAccessException>(() => registrations.GetStudentRegistrations(s2), "Students cannot read another student's registrations");
    Reject<UnauthorizedAccessException>(() => registrations.RegisterStudent(s2, c3), "Students cannot enroll another student");
    Reject<UnauthorizedAccessException>(() => registrations.CancelRegistration(s2, c2), "Students cannot cancel another student's registration");
    Reject<UnauthorizedAccessException>(() => registrations.GetCourseRegistrations(c1), "Students cannot list a course's other students");
    Reject<UnauthorizedAccessException>(() => courses.AddCourse("NO", "Forbidden", 3, 3, null, new[] { d1 }, d1), "Students cannot create courses");
    Reject<UnauthorizedAccessException>(() => users.AddAdministrator("No", "no@example.com", password), "Students cannot create administrators");
    registrations.CancelRegistration(s1, c1);
    Check(cancelled == 1 && registrations.GetAvailableCapacity(c1) == 1, "Cancellation persists before the event and restores capacity");
    registrations.RegisterStudent(s1, c3);
    Check(registrations.GetStudentRegistrations(s1).Any(r => r.CourseId == c3), "Students can enroll themselves");
    auth.Logout();
    Reject<UnauthorizedAccessException>(() => registrations.GetRegistrationSummaries(), "Logout removes registration access");
    Reject<InvalidOperationException>(() => auth.LoginWithPassword("one@example.com", "WrongPassword"), "Incorrect passwords are rejected");
    Check(!session.IsLoggedIn, "Failed login does not leave an authenticated session");

    auth.LoginWithPassword("root@example.com", password);
    users.ChangePassword(s1, "NewPassword123!");
    Reject<InvalidOperationException>(() => auth.LoginWithPassword("one@example.com", password), "Old password fails after a reset");
    auth.LoginWithPassword("one@example.com", "NewPassword123!");
    Check(session.CurrentUser?.Id == s1, "New password works after a reset");
    auth.LoginWithPassword("root@example.com", password);
    users.RemoveUser(Id("backup@example.com"));
    var rootAdmin = (Administrator)session.RequireUser();
    Reject<InvalidOperationException>(() => users.RemoveUser(rootAdmin.Id), "The last active administrator cannot be deleted");
    Reject<InvalidOperationException>(() => users.UpdateUser(new Administrator(rootAdmin.Id,
        rootAdmin.FullName, rootAdmin.Email, rootAdmin.PasswordHash, false)), "The last active administrator cannot be deactivated");
    courses.RemoveCourse(c1);
    Check(!courses.SearchCourses().Any(c => c.Id == c1), "An empty course can be deleted");
    Check(registrations.GetRegistrationSummaries().Any(r => r.StudentId == s2), "Administrators can view all registrations");

    var reloaded = new AppDataStore(new FileRepository(path));
    Check(reloaded.Users.Count == store.Users.Count && reloaded.Courses.Count == store.Courses.Count
        && reloaded.Registrations.Count == store.Registrations.Count, "All three lists survive a disk round trip");
    var reloadSession = new UserSession(reloaded);
    var reloadAuth = new AuthService(reloaded, hasher, reloadSession);
    reloadAuth.LoginWithPassword("one@example.com", "NewPassword123!");
    Check(reloadSession.CurrentUser is Student, "Polymorphic student data and reset hash reload correctly");

    // Force a real filesystem failure without touching normal application data.
    string blockedParent = Path.Combine(directory, "blocked-parent");
    var failingStore = new AppDataStore(new FileRepository(Path.Combine(blockedParent, "data.txt")));
    var failingSession = new UserSession(failingStore);
    var failingStructure = new AcademicStructureManager(failingStore, failingSession);
    var failingUsers = new UserManager(failingStore, hasher, failingSession, failingStructure);
    failingUsers.CreateInitialAdministrator("Failure Admin", "failure@example.com", password);
    var failingAuth = new AuthService(failingStore, hasher, failingSession);
    failingAuth.LoginWithPassword("failure@example.com", password);
    failingUsers.AddStudent("Test Student", "test@example.com", password, "T1", "Uni");
    int ff = failingStructure.AddFaculty("F", "Failure Faculty");
    int fd = failingStructure.AddDepartment(ff, "D", "Failure Department");
    var failingCourses = new CourseManager(failingStore, failingSession, failingStructure);
    failingCourses.AddCourse("FAIL", "Save Failure", 5, 3, null, new[] { fd }, fd);
    var failingRegistrations = new RegistrationManager(failingStore, failingSession);
    int failingStudentId = failingStore.Users.OfType<Student>().Single().Id;
    int failingCourseId = failingStore.Courses.Single().Id;
    Directory.Delete(blockedParent, true);
    File.WriteAllText(blockedParent, "This file prevents directory creation.");
    int failureEvents = 0;
    failingRegistrations.RegistrationCreated += (_, _) => failureEvents++;
    Reject<IOException>(() => failingRegistrations.RegisterStudent(failingStudentId, failingCourseId), "Disk save failure is reported");
    Check(failingStore.Registrations.Count == 0 && failureEvents == 0, "Save failure leaves memory and success events unchanged");

    string corruptPath = Path.Combine(directory, "corrupt.txt");
    File.WriteAllText(corruptPath, "not-json");
    Reject<System.Text.Json.JsonException>(() => new AppDataStore(new FileRepository(corruptPath)), "Corrupt data is rejected instead of silently overwritten");
    Check(File.ReadAllText(corruptPath) == "not-json", "Failed load preserves the corrupt source file");
    // Academic structure and many-to-many relationship scenarios.
    auth.LoginWithPassword("root@example.com", password);
    Reject<InvalidOperationException>(() => structure.AddFaculty("eng", "Another Name"), "Faculty codes are case-insensitively unique");
    Reject<InvalidOperationException>(() => structure.AddFaculty("XX", "  Engineering   Faculty  "), "Faculty name uniqueness normalizes whitespace");
    Reject<InvalidOperationException>(() => structure.AddDepartment(faculty1, "cse", "Another Name"), "Department codes are unique within a faculty");
    Reject<InvalidOperationException>(() => structure.AddDepartment(faculty1, "XX", " Computer   Engineering "), "Department names normalize whitespace");
    int otherCse = structure.AddDepartment(faculty2, "CSE", "Computer Engineering");
    Check(otherCse != d1, "Different faculties can contain same-named departments");
    Reject<InvalidOperationException>(() => structure.AddDepartment(99999, "NO", "Missing Faculty"), "Departments cannot reference a missing faculty");
    Reject<InvalidOperationException>(() => structure.RemoveFaculty(faculty1), "Faculties containing departments cannot be deleted");
    Reject<InvalidOperationException>(() => structure.RemoveDepartment(d1), "Affiliated departments cannot be deleted");
    Reject<InvalidOperationException>(() => users.AddAcademician("Missing", "missing@example.com", password, Array.Empty<int>(), d1), "An academician needs at least one affiliation");
    Reject<InvalidOperationException>(() => users.AddAcademician("Wrong Primary", "wrong@example.com", password, new[] { d1 }, d3), "Primary academic affiliation must belong to the selected set");
    Reject<InvalidOperationException>(() => users.AddAcademician("Missing Reference", "badref@example.com", password, new[] { 99999 }, 99999), "Academic affiliations cannot reference a missing department");
    users.AddAcademician("Cross Faculty", "cross@example.com", password, new[] { d1, d3, d1 }, d3);
    int crossId = Id("cross@example.com");
    Check(structure.GetAcademicianAffiliations(crossId).Count == 2, "Duplicate affiliation input is deduplicated");
    Check(structure.GetAcademicianAffiliations(crossId).Single(a => a.IsPrimary).DepartmentId == d3, "Cross-faculty affiliation has exactly one selected primary");
    var cross = (Academician)users.GetUserById(crossId);
    users.UpdateUser(cross, new[] { d1, d2, d3 }, d1);
    Check(structure.GetAcademicianAffiliations(crossId).Count == 3
        && structure.GetAcademicianAffiliations(crossId).Single(a => a.IsPrimary).DepartmentId == d1,
        "Editing replaces affiliations and changes the primary atomically");
    users.ChangePassword(crossId, "CrossPassword123!");
    Check(structure.GetAcademicianAffiliations(crossId).Count == 3, "Password reset preserves all affiliations");
    users.RemoveUser(crossId);
    Check(!store.AcademicianDepartments.Any(a => a.AcademicianId == crossId), "Deleting an academician removes only their affiliation links");
    Reject<InvalidOperationException>(() => courses.AddCourse("BAD", "No Departments", 2, 3, null, Array.Empty<int>(), d1), "New courses require an owning/offered department");
    Reject<InvalidOperationException>(() => courses.AddCourse("BAD", "Wrong Owner", 2, 3, null, new[] { d1 }, d3), "Owning department must be one of the course offerings");
    courses.AddCourse("JOINT", "Joint Course", 1, 3, a1, new[] { d1, d3 }, d3);
    int jointId = store.Courses.Single(c => c.Code == "JOINT").Id;
    Check(courses.GetCourseById(jointId).AcademicianId == a1, "An academician can teach outside their affiliated faculty");
    var summary = courses.SearchCourseSummaries().Single(c => c.Id == jointId);
    Check(summary.DepartmentIds!.Count == 2 && summary.FacultyIds!.Count == 2, "Shared-course summaries supply department/faculty filter IDs");
    registrations.RegisterStudent(s1, jointId);
    Reject<InvalidOperationException>(() => registrations.RegisterStudent(s2, jointId), "Joint offerings share one capacity across departments");
    Check(store.Registrations.Count(r => r.CourseId == jointId) == 1, "Joint offerings do not duplicate course registrations");
    structure.UpdateFaculty(faculty2, "SCI", "Updated Science Faculty");
    structure.UpdateDepartment(d3, faculty2, "MATH", "Applied Mathematics");
    Check(courses.SearchCourseSummaries().Single(c => c.Id == jointId).Departments.Contains("Updated Science Faculty / Applied Mathematics"),
        "Renaming academic units updates course display through IDs");
    Check(structure.GetAcademicianDepartmentLabel(a2).Contains("Applied Mathematics"), "Department rename updates academician labels without rewriting profiles");
    structure.UpdateDepartment(otherCse, faculty1, "CSE2", "Computing Studies");
    Check(structure.GetDepartment(otherCse).FacultyId == faculty1, "A department can move between faculties without changing its ID");
    structure.RemoveDepartment(otherCse);
    int emptyFaculty = structure.AddFaculty("EMPTY", "Empty Faculty");
    structure.RemoveFaculty(emptyFaculty);
    Check(!store.Faculties.Any(f => f.Id == emptyFaculty), "Unreferenced academic units can be deleted");
    auth.LoginWithPassword("one@example.com", "NewPassword123!");
    Check(structure.GetDepartments().Any(d => d.Id == d3), "Students can read structure options for catalogue filtering");
    Reject<UnauthorizedAccessException>(() => structure.AddFaculty("NO", "Forbidden"), "Students cannot add faculties");
    Reject<UnauthorizedAccessException>(() => structure.UpdateDepartment(d1, faculty1, "NO", "Forbidden"), "Students cannot edit departments");
    Reject<UnauthorizedAccessException>(() => structure.GetAcademicianAffiliations(a1), "Students cannot enumerate private academic profile affiliations");

    var structuredReload = new AppDataStore(new FileRepository(path));
    Check(structuredReload.Departments.Count == store.Departments.Count
        && structuredReload.AcademicianDepartments.Count == store.AcademicianDepartments.Count
        && structuredReload.CourseDepartments.Count == store.CourseDepartments.Count,
        "Structure and both relationship sets survive save/load");

    // Build an actual version-1 JSON file using the previous on-disk format.
    string legacyPath = Path.Combine(directory, "legacy.txt");
    var legacyPayload = new
    {
        Users = new object[]
        {
            new Dictionary<string, object> { ["$type"] = "administrator", ["Id"] = 1,
                ["FullName"] = "Legacy Admin", ["Email"] = "legacyadmin@example.com",
                ["PasswordHash"] = hasher.Hash(password), ["IsActive"] = true },
            new Dictionary<string, object> { ["$type"] = "academician", ["Id"] = 2,
                ["FullName"] = "Legacy Teacher", ["Email"] = "legacyteacher@example.com",
                ["PasswordHash"] = hasher.Hash(password), ["IsActive"] = true,
                ["Department"] = "  Computer   Engineering " },
            new Dictionary<string, object> { ["$type"] = "academician", ["Id"] = 3,
                ["FullName"] = "Legacy Teacher Two", ["Email"] = "legacyteacher2@example.com",
                ["PasswordHash"] = hasher.Hash(password), ["IsActive"] = true,
                ["Department"] = "computer engineering" },
            new Dictionary<string, object> { ["$type"] = "student", ["Id"] = 4,
                ["FullName"] = "Legacy Student", ["Email"] = "legacystudent@example.com",
                ["PasswordHash"] = hasher.Hash(password), ["IsActive"] = true,
                ["StudentNumber"] = "LEGACY-001", ["HomeUniversity"] = "Legacy University" }
        },
        Courses = new[] { new Course(1, "OLD", "Legacy Course", 20, 5, 2) },
        Registrations = new[] { new Registration(1, 4, 1, DateTime.UtcNow) }
    };
    string legacyJson = System.Text.Json.JsonSerializer.Serialize(legacyPayload);
    File.WriteAllText(legacyPath, legacyJson);
    var legacyRepo = new FileRepository(legacyPath);
    var legacyStore = new AppDataStore(legacyRepo);
    Check(legacyStore.Faculties.Single().Name == "Imported Departments", "Migration preserves unknown faculty provenance in an import group");
    Check(legacyStore.Departments.Count == 1 && legacyStore.AcademicianDepartments.Count == 2,
        "Legacy department text is normalized and shared across academicians");
    Check(legacyStore.Courses.Single().DepartmentId is null && legacyStore.CourseDepartments.Count == 0,
        "Migration does not invent a department for existing courses");
    Check(legacyStore.Users.OfType<Student>().Single().StudentNumber == "LEGACY-001"
        && legacyStore.Registrations.Single().StudentId == 4
        && legacyStore.Registrations.Single().CourseId == 1,
        "Migration preserves existing students and their course registrations");
    var legacySession = new UserSession(legacyStore);
    new AuthService(legacyStore, hasher, legacySession).LoginWithPassword("legacyadmin@example.com", password);
    var legacyStructure = new AcademicStructureManager(legacyStore, legacySession);
    int realFaculty = legacyStructure.AddFaculty("REAL", "Real Faculty");
    Check(File.ReadAllText(legacyPath + ".pre-structure-v1.bak") == legacyJson, "First migration save preserves the exact original data backup");
    Check(legacyRepo.Load().SchemaVersion == AppData.CurrentSchemaVersion, "Saved migration has the new schema version");
    int importedDepartment = legacyStore.Departments.Single().Id;
    legacyStructure.UpdateDepartment(importedDepartment, realFaculty, "CSE", "Computer Engineering");
    Check(legacyStructure.GetAcademicianAffiliations(2).Single().DepartmentId == importedDepartment,
        "Moving an imported department preserves existing academic links");
    Check(legacyRepo.Load().Departments.Count == 1, "Repeated loading does not duplicate migrated departments");
    var legacyCourses = new CourseManager(legacyStore, legacySession, legacyStructure);
    var oldCourse = legacyCourses.GetCourseById(1);
    legacyCourses.UpdateCourse(new Course(oldCourse.Id, oldCourse.Code, oldCourse.Name, oldCourse.Capacity,
        oldCourse.Ects, oldCourse.AcademicianId, importedDepartment), new[] { importedDepartment });
    Check(legacyRepo.Load().Courses.Single().DepartmentId == importedDepartment, "Legacy courses can be explicitly classified after migration");

    string futurePath = Path.Combine(directory, "future.txt");
    File.WriteAllText(futurePath, "{\"SchemaVersion\":999}");
    Reject<InvalidDataException>(() => new FileRepository(futurePath).Load(), "Future schema versions are rejected without overwrite");

    // Regression checks for the exact failure seen in the Windows UI report.
    var standardOk = new Ecm.UiChecks.DialogButton((IntPtr)101, 1, "OK");
    var alternateOk = new Ecm.UiChecks.DialogButton((IntPtr)102, 2, "Tamam");
    var yes = new Ecm.UiChecks.DialogButton((IntPtr)106, 6, "Evet");
    var no = new Ecm.UiChecks.DialogButton((IntPtr)107, 7, "Hayır");
    var cancel = new Ecm.UiChecks.DialogButton((IntPtr)108, 2, "Cancel");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { standardOk }, 1) == standardOk,
        "Dialog driver resolves a standard OK control ID");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { alternateOk }, 1) == alternateOk,
        "Dialog driver resolves an OK-only window with alternate control ID");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { new Ecm.UiChecks.DialogButton((IntPtr)900, 99, "Localized") }, 1)?.Id == 99,
        "Single-button OK resolution does not depend on the display language");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { yes, no }, 6) == yes,
        "Yes confirmations still require the explicit Yes control");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { yes, no }, 7) == no,
        "No confirmations still require the explicit No control");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { yes, no }, 1) is null,
        "An ambiguous Yes/No dialog is never treated as an OK-only dialog");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { no }, 6) is null,
        "Missing Yes is not silently mapped to No");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { yes }, 7) is null,
        "Missing No is not silently mapped to Yes");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(Array.Empty<Ecm.UiChecks.DialogButton>(), 1) is null,
        "A dialog without visible buttons remains a driver failure");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { standardOk, cancel }, 1) == standardOk,
        "An exact OK control wins over a multiple-button fallback");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { alternateOk, no }, 1) is null,
        "A missing OK ID with multiple choices remains an error");

    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { yes }, 1) is null,
        "A single Yes control is never accepted as an OK-only response");
    Check(Ecm.UiChecks.DialogButtonSelector.Resolve(new[] { no }, 1) is null,
        "A single No control is never accepted as an OK-only response");
    Console.WriteLine($"\n{passed} checks passed. Temporary data only.");
}
finally
{
    Directory.Delete(directory, recursive: true);
}
