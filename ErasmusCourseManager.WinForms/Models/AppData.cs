namespace ErasmusCourseManager.WinForms.Models;

public class AppData
{
    public const int CurrentSchemaVersion = 2;
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public List<Faculty> Faculties { get; init; } = new();
    public List<Department> Departments { get; init; } = new();
    public List<AcademicianDepartment> AcademicianDepartments { get; init; } = new();
    public List<CourseDepartment> CourseDepartments { get; init; } = new();

    public List<User> Users { get; init; } = new();
    public List<Course> Courses { get; init; } = new();
    public List<Registration> Registrations { get; init; } = new();
}