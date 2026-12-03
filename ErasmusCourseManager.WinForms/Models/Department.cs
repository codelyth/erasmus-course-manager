namespace ErasmusCourseManager.WinForms.Models;

public record Department
{
    public int Id { get; }
    public int FacultyId { get; }
    public string Code { get; }
    public string Name { get; }

    public Department(int id, int facultyId, string code, string name)
    {
        if (id <= 0 || facultyId <= 0)
            throw new ArgumentException("Department and faculty IDs must be positive.");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Department code and name are required.");
        Id = id;
        FacultyId = facultyId;
        Code = code.Trim();
        Name = name.Trim();
    }
}
