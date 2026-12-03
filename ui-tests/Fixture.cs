using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Repositories;
using ErasmusCourseManager.WinForms.Services;

namespace Ecm.UiChecks;

internal sealed class Fixture
{
    public const string Password = "UiChecks123!";
    public const string AdminEmail = "admin@ui.example";
    public AppServices Services { get; private set; }
    public int Faculty1 { get; private set; }
    public int Faculty2 { get; private set; }
    public int Department1 { get; private set; }
    public int Department2 { get; private set; }
    public int Department3 { get; private set; }
    public int Student1 { get; private set; }
    public int Student2 { get; private set; }
    public int Teacher1 { get; private set; }
    public int Teacher2 { get; private set; }
    public int Tiny { get; private set; }
    public int Other { get; private set; }
    public int Open { get; private set; }
    public AppData Data => new FileRepository().Load();

    public Fixture(bool seed = true, bool full = true, bool fillTiny = false, bool fillOther = false)
    {
        Services = new AppServices();
        if (!seed) return;
        Services.Users.CreateInitialAdministrator("UI Admin", AdminEmail, Password);
        Services.Auth.LoginWithPassword(AdminEmail, Password);
        if (full)
        {
            Faculty1 = Services.Structure.AddFaculty("ENG", "Engineering Faculty");
            Faculty2 = Services.Structure.AddFaculty("SCI", "Science Faculty");
            Department1 = Services.Structure.AddDepartment(Faculty1, "CSE", "Computer Engineering");
            Department2 = Services.Structure.AddDepartment(Faculty1, "EEE", "Electrical Engineering");
            Department3 = Services.Structure.AddDepartment(Faculty2, "MAT", "Mathematics");
            Services.Users.AddStudent("UI Student One", "one@ui.example", Password, "UI-001", "University One");
            Services.Users.AddStudent("UI Student Two", "two@ui.example", Password, "UI-002", "University Two");
            Services.Users.AddStudent("UI Inactive Student", "inactive@ui.example", Password, "UI-003", "University Three");
            Services.Users.AddAcademician("UI Teacher One", "teacher1@ui.example", Password,
                new[] { Department1, Department2 }, Department1);
            Services.Users.AddAcademician("UI Teacher Two", "teacher2@ui.example", Password,
                new[] { Department3 }, Department3);
            var users = Services.Users.SearchUsers();
            Student1 = users.Single(u => u.Email == "one@ui.example").Id;
            Student2 = users.Single(u => u.Email == "two@ui.example").Id;
            Teacher1 = users.Single(u => u.Email == "teacher1@ui.example").Id;
            Teacher2 = users.Single(u => u.Email == "teacher2@ui.example").Id;
            var inactive = (Student)users.Single(u => u.Email == "inactive@ui.example");
            Services.Users.UpdateUser(new Student(inactive.Id, inactive.FullName, inactive.Email,
                inactive.PasswordHash, inactive.StudentNumber, inactive.HomeUniversity, false));
            Services.Courses.AddCourse("TINY", "Shared Small Course", 1, 5, Teacher1,
                new[] { Department1, Department2, Department3 }, Department3);
            Services.Courses.AddCourse("OTHER", "Other Teacher Course", 3, 4, Teacher2,
                new[] { Department3 }, Department3);
            Services.Courses.AddCourse("OPEN", "Unassigned Open Course", 5, 3, null,
                new[] { Department1 }, Department1);
            Tiny = Data.Courses.Single(c => c.Code == "TINY").Id;
            Other = Data.Courses.Single(c => c.Code == "OTHER").Id;
            Open = Data.Courses.Single(c => c.Code == "OPEN").Id;
            Services.Registrations.RegisterStudent(Student2, Other);
            if (fillTiny) Services.Registrations.RegisterStudent(Student1, Tiny);
            if (fillOther) Services.Registrations.RegisterStudent(Student1, Other);
        }
        Services.Auth.Logout();
    }
    public void Reload() => Services = new AppServices();
}
