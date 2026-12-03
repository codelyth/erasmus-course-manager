namespace ErasmusCourseManager.WinForms.Models;

// Read-only table data. Capacity is derived from registrations, never stored twice.
public record CourseSummary(
    int Id, string Code, string Name, int Ects, int Capacity,
    int Enrolled, int Available, string Academician, bool IsRegistered = false, string Departments = "",
    IReadOnlyList<int>? DepartmentIds = null, IReadOnlyList<int>? FacultyIds = null)
{
    public string RegistrationStatus => IsRegistered ? "Registered" : "Not Registered";
}
