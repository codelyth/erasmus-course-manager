namespace ErasmusCourseManager.WinForms.Models;

// Composite keys: (AcademicianId, DepartmentId) and (CourseId, DepartmentId).
public record AcademicianDepartment(int AcademicianId, int DepartmentId, bool IsPrimary);
public record CourseDepartment(int CourseId, int DepartmentId);
public record DepartmentOption(int Id, int FacultyId, string Code, string Name, string Faculty)
{
    public string Label => $"{Faculty} / {Name} ({Code})";
    public override string ToString() => Label;
}
