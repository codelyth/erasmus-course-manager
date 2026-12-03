using ErasmusCourseManager.WinForms.Configuration;
using ErasmusCourseManager.WinForms.Forms;
using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using System.Text.Json;
using static Ecm.UiChecks.UiDriver;

namespace Ecm.UiChecks;

internal sealed partial class Scenarios
{
    private readonly UiDriver U;
    public Scenarios(UiDriver driver) => U = driver;
    public List<(string Name, Func<Task> Run)> All => new()
    {
        ("01-Initial-Setup", InitialSetup),
        ("02-Login-And-Logout", LoginAndLogout),
        ("03-Faculty-Department-Management", AcademicStructure),
        ("04-User-Creation-And-Validation", UserCreation),
        ("05-User-Editing-And-Deletion", UserEditing),
        ("06-Password-Reset", PasswordReset),
        ("07-Course-Management", CourseManagement),
        ("08-Catalogue-Filters", CatalogueFilters),
        ("09-Student-Enrollment-And-Cancellation", StudentEnrollment),
        ("10-Full-Course-Rejection", FullCourse),
        ("11-Administrator-Registrations", AdminRegistrations),
        ("12-Academician-Roster", AcademicRoster),
        ("13-Linked-Deletion-And-Capacity", LinkedRules),
        ("14-Empty-States-And-Inline-Department", EmptyAndInline),
        ("15-Restart-Persistence", RestartPersistence),
        ("16-Legacy-Migration", LegacyMigration),
        ("17-Save-Failure-Feedback", SaveFailure),
        ("18-Window-Resize-Smoke", WindowResize)
    };

    private async Task<(LoginForm Login, DashboardForm Dashboard)> Login(Fixture f,
        string email = Fixture.AdminEmail, string password = Fixture.Password)
    {
        var login = new LoginForm(f.Services);
        await U.Show(login);
        await U.SetText(login, "_email", email);
        await U.SetText(login, "_password", password);
        var dashboard = await U.Open<DashboardForm>(login, "Sign In");
        U.Assert(f.Services.Session.IsLoggedIn && dashboard.Visible, "Successful UI login opens the dashboard");
        return (login, dashboard);
    }
    private async Task SignOut(LoginForm login, DashboardForm dashboard)
    {
        await U.Click(dashboard, "Sign Out");
        await U.Until(() => !dashboard.Visible && login.Visible, "Sign Out did not return to login");
    }
    private async Task SelectUser(UserManagementForm form, string email)
    {
        await U.SetText(form, "_search", email);
        await U.SelectRow(Field<DataGridView>(form, "_grid"), row => Equals(Property(row, "Email"), email));
    }
    private async Task SelectCourse(object form, string code, string field = "_grid") =>
        await U.SelectRow(Field<DataGridView>(form, field), row => Equals(Property(row, "Code"), code));
    private async Task Pick(DepartmentPicker picker, int[] ids, int primary)
    {
        var list = Field<CheckedListBox>(picker, "_departments");
        for (int i = 0; i < list.Items.Count; i++)
            list.SetItemChecked(i, ids.Contains(((DepartmentOption)list.Items[i]!).Id));
        await U.SelectId(picker, "_primary", primary);
    }
    private async Task FillUser(UserEditorForm editor, string name, string email,
        string password = Fixture.Password, string number = "UI-NEW")
    {
        await U.SetText(editor, "_name", name);
        await U.SetText(editor, "_email", email);
        await U.SetText(editor, "_password", password);
        await U.SetText(editor, "_confirmPassword", password);
        if (Field<ComboBox>(editor, "_role").SelectedIndex == 0)
        {
            await U.SetText(editor, "_studentNumber", number);
            await U.SetText(editor, "_university", "Test Home University");
        }
    }
    private async Task FillCourse(CourseEditorForm editor, Fixture f, string code, string name,
        int capacity = 2, int ects = 6)
    {
        await U.SetText(editor, "_code", code);
        await U.SetText(editor, "_name", name);
        Field<NumericUpDown>(editor, "_capacity").Value = capacity;
        Field<NumericUpDown>(editor, "_ects").Value = ects;
        await Pick(Field<DepartmentPicker>(editor, "_departments"), new[] { f.Department1, f.Department3 }, f.Department1);
    }
    private async Task Save(Form editor) { await U.Click(editor, "Save"); await U.Gone(editor); }
    private void NoPasswords(DataGridView grid)
    {
        U.Assert(grid.Columns.Cast<DataGridViewColumn>().All(c => !c.DataPropertyName.Contains("password", StringComparison.OrdinalIgnoreCase)),
            "The table has no password/hash column");
        U.Assert(Rows(grid).All(row => row.GetType().GetProperty("PasswordHash") is null),
            "The table's bound view rows exclude password hashes");
    }

    private async Task InitialSetup()
    {
        var f = new Fixture(seed: false);
        U.Assert(f.Services.Users.NeedsInitialSetup, "A clean installation needs initial setup");
        var setup = new InitialSetupForm(f.Services.Users);
        await U.Show(setup, modal: true);
        await U.SetText(setup, "_password", Fixture.Password);
        await U.SetText(setup, "_confirmPassword", "Mismatch123!");
        await U.Click(setup, "Create Administrator");
        U.Assert(Field<Label>(setup, "_error").Text.Contains("match"), "Password mismatch is shown in the setup screen");
        await U.SetText(setup, "_fullName", "UI Admin");
        await U.SetText(setup, "_email", "invalid-address");
        await U.SetText(setup, "_confirmPassword", Fixture.Password);
        await U.Click(setup, "Create Administrator");
        U.Assert(Field<Label>(setup, "_error").Text.Contains("email", StringComparison.OrdinalIgnoreCase), "Invalid email prevents setup completion");
        await U.SetText(setup, "_email", Fixture.AdminEmail);
        await U.SetText(setup, "_password", "short");
        await U.SetText(setup, "_confirmPassword", "short");
        await U.Click(setup, "Create Administrator");
        U.Assert(Field<Label>(setup, "_error").Text.Contains("8"), "Short setup password is rejected");
        await U.SetText(setup, "_password", Fixture.Password);
        await U.SetText(setup, "_confirmPassword", Fixture.Password);
        U.Snapshot(setup, "setup");
        await U.Click(setup, "Create Administrator");
        await U.Gone(setup);
        U.Assert(f.Data.Users.OfType<Administrator>().Count() == 1, "Setup saves exactly one administrator");
        f.Reload();
        U.Assert(!f.Services.Users.NeedsInitialSetup, "A fresh service instance skips initial setup after saving");
        await Login(f);
    }

    private async Task LoginAndLogout()
    {
        var f = new Fixture();
        var login = new LoginForm(f.Services);
        await U.Show(login);
        await U.Click(login, "Sign In");
        U.Assert(Field<Label>(login, "_error").Text.Contains("Enter"), "Blank login fields show an error");
        await U.SetText(login, "_email", Fixture.AdminEmail);
        await U.SetText(login, "_password", "Incorrect123!");
        await U.Click(login, "Sign In");
        U.Assert(Field<Label>(login, "_error").Text.Contains("Invalid"), "Wrong password shows a login error");
        U.Assert(!f.Services.Session.IsLoggedIn, "Failed login does not authenticate the user");
        await U.SetText(login, "_email", "inactive@ui.example");
        await U.SetText(login, "_password", Fixture.Password);
        await U.Click(login, "Sign In");
        U.Assert(!f.Services.Session.IsLoggedIn && login.Visible, "Inactive accounts cannot enter the dashboard");
        var show = Descendants(login).OfType<CheckBox>().Single(c => c.Text == "Show Password");
        show.Checked = true;
        U.Assert(!Field<TextBox>(login, "_password").UseSystemPasswordChar, "Show Password unmasks the input");
        show.Checked = false;
        U.Assert(Field<TextBox>(login, "_password").UseSystemPasswordChar, "Password input can be masked again");
        await U.SetText(login, "_email", " ADMIN@UI.EXAMPLE ");
        await U.SetText(login, "_password", Fixture.Password);
        var dashboard = await U.Open<DashboardForm>(login, "Sign In");
        U.Assert(HasButton(dashboard, "Manage Users") && HasButton(dashboard, "Manage Courses"), "Admin buttons are visible after case-insensitive login");
        U.Assert(!login.Visible, "Login is hidden while the dashboard is open");
        U.Snapshot(dashboard, "admin-dashboard");
        await SignOut(login, dashboard);
        U.Assert(!f.Services.Session.IsLoggedIn, "Sign Out clears the session");
        U.Assert(Field<TextBox>(login, "_password").Text == "", "Password field is cleared after authentication");
        await U.Close(login);
    }

    private async Task AcademicStructure()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        var units = await U.Open<AcademicStructureForm>(dashboard, "Academic Structure");
        var editor = await U.Open<AcademicUnitEditorForm>(units, "Add Faculty");
        await U.SetText(editor, "_code", "BUS"); await U.SetText(editor, "_name", "Business Faculty");
        await Save(editor);
        U.Assert(f.Data.Faculties.Any(x => x.Code == "BUS"), "Faculty creation through the form is persisted");
        editor = await U.Open<AcademicUnitEditorForm>(units, "Add Faculty");
        await U.SetText(editor, "_code", "bus"); await U.SetText(editor, "_name", "Another Faculty");
        await U.Popup(editor, "Save", "Add Faculty", "already exists");
        U.Assert(editor.Visible && f.Data.Faculties.Count == 3, "Duplicate faculty code leaves the editor open without saving");
        await U.Click(editor, "Cancel"); await U.Gone(editor);
        int bus = f.Data.Faculties.Single(x => x.Code == "BUS").Id;
        editor = await U.Open<AcademicUnitEditorForm>(units, "Add Department");
        await U.SelectId(editor, "_faculty", bus);
        await U.SetText(editor, "_code", "FIN"); await U.SetText(editor, "_name", "Finance");
        await Save(editor);
        int finance = f.Data.Departments.Single(x => x.Code == "FIN").Id;
        U.Assert(f.Data.Departments.Single(x => x.Id == finance).FacultyId == bus, "Department is created under the selected faculty");
        Field<TabControl>(units, "_tabs").SelectedIndex = 1;
        await U.SelectRow(Field<DataGridView>(units, "_departments"), row => (int)Property(row, "Id")! == finance);
        editor = await U.Open<AcademicUnitEditorForm>(units, "Edit Selected");
        await U.SelectId(editor, "_faculty", f.Faculty2);
        await U.SetText(editor, "_name", "Finance And Economics"); await Save(editor);
        U.Assert(f.Data.Departments.Single(x => x.Id == finance).FacultyId == f.Faculty2, "Moving a department preserves its ID");
        await U.SetText(units, "_search", "Finance And Economics");
        U.Assert(Rows(Field<DataGridView>(units, "_departments")).Count == 1, "Department search filters the displayed rows");
        await U.SelectRow(Field<DataGridView>(units, "_departments"), _ => true);
        await U.Popup(units, "Delete Selected", "Delete Academic Unit", "Delete", NativeDialogs.No);
        U.Assert(f.Data.Departments.Any(x => x.Id == finance), "Rejecting deletion keeps the department");
        await U.Popup(units, "Delete Selected", "Delete Academic Unit", "Delete", NativeDialogs.Yes);
        U.Assert(!f.Data.Departments.Any(x => x.Id == finance), "An unreferenced department can be deleted through the UI");
        await U.SetText(units, "_search", "");
        Field<TabControl>(units, "_tabs").SelectedIndex = 0;
        await U.SelectRow(Field<DataGridView>(units, "_faculties"), row => (int)Property(row, "Id")! == f.Faculty1);
        await U.Popups(units, "Delete Selected", ("Delete Academic Unit", "Delete", NativeDialogs.Yes),
            ("Academic Structure", "departments first", NativeDialogs.Ok));
        U.Assert(f.Data.Faculties.Any(x => x.Id == f.Faculty1), "Deleting a non-empty faculty is blocked with an explanation");
        await U.SelectRow(Field<DataGridView>(units, "_faculties"), row => (int)Property(row, "Id")! == bus);
        await U.Popup(units, "Delete Selected", "Delete Academic Unit", "Delete", NativeDialogs.Yes);
        U.Assert(!f.Data.Faculties.Any(x => x.Id == bus), "An empty faculty can be deleted");
        U.Snapshot(units, "structure");
    }

    private async Task UserCreation()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        var users = await U.Open<UserManagementForm>(dashboard, "Manage Users");
        var editor = await U.Open<UserEditorForm>(users, "Add User");
        await FillUser(editor, "UI New Student", "invalid", number: "UI-NEW");
        await U.Popup(editor, "Save", "Could Not Save User", "email");
        await FillUser(editor, "UI New Student", "new@ui.example", "short");
        await U.Popup(editor, "Save", "Could Not Save User", "8");
        await FillUser(editor, "UI New Student", "new@ui.example");
        await U.SetText(editor, "_confirmPassword", "Mismatch123!");
        await U.Popup(editor, "Save", "Could Not Save User", "match");
        await FillUser(editor, "UI New Student", "ONE@UI.EXAMPLE");
        await U.Popup(editor, "Save", "Could Not Save User", "already in use");
        await FillUser(editor, "UI New Student", "new@ui.example", number: "UI-001");
        await U.Popup(editor, "Save", "Could Not Save User", "student number");
        await FillUser(editor, "UI New Student", "new@ui.example"); await Save(editor);
        U.Assert(f.Data.Users.OfType<Student>().Any(s => s.Email == "new@ui.example" && s.StudentNumber == "UI-NEW"),
            "Student creation saves profile and student-specific fields");
        await U.SelectText(users, "_roleFilter", "Student");
        U.Assert(Rows(Field<DataGridView>(users, "_grid")).All(row => Equals(Property(row, "Role"), "Student")), "User role filter displays only the selected role");
        await U.SelectText(users, "_roleFilter", "All roles");
        editor = await U.Open<UserEditorForm>(users, "Add User");
        await U.SelectText(editor, "_role", "Academician");
        await FillUser(editor, "UI Cross Faculty Teacher", "cross@ui.example");
        await U.Popup(editor, "Save", "Could Not Save User", "primary department");
        var picker = Field<DepartmentPicker>(editor, "_department");
        await Pick(picker, new[] { f.Department1, f.Department3 }, f.Department3);
        U.Assert(Field<ComboBox>(picker, "_primary").Items.Count == 2, "Primary department options are restricted to checked affiliations");
        U.Assert(!Field<TextBox>(editor, "_studentNumber").Visible, "Student fields are hidden for academician accounts");
        await FillUser(editor, "UI Cross Faculty Teacher", "cross@ui.example"); await Save(editor);
        int cross = f.Data.Users.Single(u => u.Email == "cross@ui.example").Id;
        U.Assert(f.Data.AcademicianDepartments.Count(a => a.AcademicianId == cross) == 2
            && f.Data.AcademicianDepartments.Single(a => a.AcademicianId == cross && a.IsPrimary).DepartmentId == f.Department3,
            "Academic creation saves two affiliations and the selected primary");
        editor = await U.Open<UserEditorForm>(users, "Add User");
        await U.SelectText(editor, "_role", "Administrator");
        await FillUser(editor, "UI New Admin", "newadmin@ui.example"); await Save(editor);
        U.Assert(f.Data.Users.OfType<Administrator>().Count() == 2, "Administrators can create another administrator through the UI");
        await U.SetText(users, "_search", "UI-NEW");
        U.Assert(Rows(Field<DataGridView>(users, "_grid")).Count == 1, "Student number search finds the correct account");
        NoPasswords(Field<DataGridView>(users, "_grid"));
        U.Snapshot(users, "users");
    }

    private async Task UserEditing()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        var users = await U.Open<UserManagementForm>(dashboard, "Manage Users");
        await SelectUser(users, "one@ui.example");
        var editor = await U.Open<UserEditorForm>(users, "Edit");
        U.Assert(!Field<ComboBox>(editor, "_role").Enabled, "Existing account roles cannot be changed in the editor");
        await U.SetText(editor, "_name", "UI Updated Student");
        await U.SetText(editor, "_email", "updated@ui.example");
        await U.SetText(editor, "_studentNumber", "UI-UPDATED");
        await U.SetText(editor, "_university", "Updated University");
        Field<CheckBox>(editor, "_active").Checked = false;
        await Save(editor);
        var updated = f.Data.Users.OfType<Student>().Single(s => s.Id == f.Student1);
        U.Assert(updated.FullName == "UI Updated Student" && updated.Email == "updated@ui.example"
            && updated.StudentNumber == "UI-UPDATED" && updated.HomeUniversity == "Updated University" && !updated.IsActive,
            "Editing saves name, email, student number, home university and inactive status");
        await SelectUser(users, "updated@ui.example");
        editor = await U.Open<UserEditorForm>(users, "Edit");
        Field<CheckBox>(editor, "_active").Checked = true; await Save(editor);
        U.Assert(f.Data.Users.Single(s => s.Id == f.Student1).IsActive, "An inactive account can be reactivated");
        await SelectUser(users, "teacher1@ui.example");
        editor = await U.Open<UserEditorForm>(users, "Edit");
        var picker = Field<DepartmentPicker>(editor, "_department");
        U.Assert(picker.SelectedIds.Count == 2 && picker.PrimaryId == f.Department1, "Academic editor restores existing affiliations and primary department");
        await Pick(picker, new[] { f.Department1, f.Department2, f.Department3 }, f.Department3);
        await Save(editor);
        U.Assert(f.Data.AcademicianDepartments.Count(a => a.AcademicianId == f.Teacher1) == 3
            && f.Data.AcademicianDepartments.Single(a => a.AcademicianId == f.Teacher1 && a.IsPrimary).DepartmentId == f.Department3,
            "Editing updates academic affiliations and primary department");
        await SelectUser(users, "updated@ui.example");
        await U.Popup(users, "Delete", "Delete User", "Delete the account", NativeDialogs.No);
        U.Assert(f.Data.Users.Any(u => u.Id == f.Student1), "Cancelling user deletion keeps the account");
        await U.Popup(users, "Delete", "Delete User", "Delete the account", NativeDialogs.Yes);
        U.Assert(!f.Data.Users.Any(u => u.Id == f.Student1), "Confirmed deletion removes an unregistered student");
    }

    private async Task PasswordReset()
    {
        var f = new Fixture(); var (login, dashboard) = await Login(f);
        var users = await U.Open<UserManagementForm>(dashboard, "Manage Users");
        await SelectUser(users, "one@ui.example");
        var reset = await U.Open<ResetPasswordForm>(users, "Reset Password");
        await U.SetText(reset, "_password", "NewUiPassword123!");
        await U.SetText(reset, "_confirm", "Mismatch123!");
        await U.Popup(reset, "Reset Password", "Could Not Reset Password", "match");
        await U.SetText(reset, "_password", "short"); await U.SetText(reset, "_confirm", "short");
        await U.Popup(reset, "Reset Password", "Could Not Reset Password", "8");
        await U.SetText(reset, "_password", "NewUiPassword123!"); await U.SetText(reset, "_confirm", "NewUiPassword123!");
        await U.Popup(reset, "Reset Password", "Password Reset Successful", "reset successfully");
        await U.Gone(reset);
        U.Assert(Field<Label>(users, "_status").Text.Contains("successfully"), "Password reset has both a visible success dialog and status feedback");
        await U.Close(users); await SignOut(login, dashboard);
        await U.SetText(login, "_email", "one@ui.example"); await U.SetText(login, "_password", Fixture.Password);
        await U.Click(login, "Sign In");
        U.Assert(!f.Services.Session.IsLoggedIn && Field<Label>(login, "_error").Text.Contains("Invalid"), "Old password fails through the login screen after reset");
        await U.SetText(login, "_password", "NewUiPassword123!");
        dashboard = await U.Open<DashboardForm>(login, "Sign In");
        U.Assert(f.Services.Session.CurrentUser?.Id == f.Student1, "New password signs in as the correct student");
        U.Assert(!HasButton(dashboard, "Manage Users") && HasButton(dashboard, "My Registrations"), "Password reset does not change the user's role");
    }

    private async Task CourseManagement()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses");
        var editor = await U.Open<CourseEditorForm>(courses, "Add Course");
        await U.Popup(editor, "Save", "Could Not Save Course", "owning department");
        await FillCourse(editor, f, "TINY", "Duplicate Course");
        await U.Popup(editor, "Save", "Could Not Save Course", "already exists");
        await FillCourse(editor, f, "UI-NEW", "UI Created Course");
        await U.SelectId(editor, "_academician", f.Teacher2);
        await Save(editor);
        var course = f.Data.Courses.Single(c => c.Code == "UI-NEW");
        U.Assert(course.AcademicianId == f.Teacher2 && course.DepartmentId == f.Department1
            && f.Data.CourseDepartments.Count(c => c.CourseId == course.Id) == 2,
            "New course saves a cross-department teacher, owner and shared offerings");
        await U.SetText(courses, "_search", "UI-NEW");
        U.Assert(Rows(Field<DataGridView>(courses, "_grid")).Count == 1, "Course search filters by code");
        await SelectCourse(courses, "UI-NEW");
        editor = await U.Open<CourseEditorForm>(courses, "Edit Course");
        U.Assert(Field<DepartmentPicker>(editor, "_departments").SelectedIds.Count == 2, "Course editor restores shared department selections");
        await U.SetText(editor, "_name", "UI Edited Course");
        Field<NumericUpDown>(editor, "_capacity").Value = 7;
        Field<NumericUpDown>(editor, "_ects").Value = 8;
        await U.SelectId(editor, "_academician", null); await Save(editor);
        course = f.Data.Courses.Single(c => c.Id == course.Id);
        U.Assert(course.Name == "UI Edited Course" && course.Capacity == 7 && course.Ects == 8 && course.AcademicianId is null,
            "Editing saves course values and clears the instructor assignment");
        await SelectCourse(courses, "UI-NEW");
        await U.Popup(courses, "Delete Course", "Delete Course", "Delete", NativeDialogs.No);
        U.Assert(f.Data.Courses.Any(c => c.Id == course.Id), "Cancelling course deletion preserves the course");
        await U.Popup(courses, "Delete Course", "Delete Course", "Delete", NativeDialogs.Yes);
        U.Assert(!f.Data.Courses.Any(c => c.Id == course.Id)
            && !f.Data.CourseDepartments.Any(c => c.CourseId == course.Id), "Deleting an empty course also removes its offering links");
        await U.SetText(courses, "_search", ""); U.Snapshot(courses, "courses");
    }

    private async Task CatalogueFilters()
    {
        var f = new Fixture(fillTiny: true); var (_, dashboard) = await Login(f, "two@ui.example");
        var grid = Field<DataGridView>(dashboard, "_courses");
        U.Assert(Rows(grid).Count == 3, "Students see the complete course catalogue");
        await U.SetText(dashboard, "_search", "shared");
        U.Assert(Rows(grid).Count == 1 && Equals(Property(Rows(grid)[0], "Code"), "TINY"), "Catalogue name search is case insensitive");
        await U.SetText(dashboard, "_search", "NO-SUCH-COURSE");
        U.Assert(Rows(grid).Count == 0 && Field<Label>(dashboard, "_status").Text.Contains("No courses"), "No-match search gives an empty state");
        await U.SetText(dashboard, "_search", "");
        var filters = Field<AcademicFilters>(dashboard, "_academicFilters");
        await U.SelectId(filters, "_faculty", f.Faculty1);
        U.Assert(Rows(grid).Count == 2, "Faculty filter includes joint courses offered to that faculty");
        U.Assert(Field<ComboBox>(filters, "_department").Items.Cast<object>().All(o =>
            UiDriver.Property(o, "Id") is null || (int)UiDriver.Property(o, "Id")! != f.Department3), "Department options follow the selected faculty");
        await U.SelectId(filters, "_department", f.Department2);
        U.Assert(Rows(grid).Count == 1 && Equals(Property(Rows(grid)[0], "Code"), "TINY"), "Department filter includes a shared course under a non-owning department");
        await U.SelectId(filters, "_faculty", f.Faculty2);
        await U.SelectId(filters, "_department", f.Department3);
        U.Assert(Rows(grid).Count == 2, "The same joint course appears under its second faculty");
        await U.SelectId(filters, "_faculty", null);
        Field<CheckBox>(dashboard, "_availableOnly").Checked = true; await U.Settle();
        U.Assert(Rows(grid).Count == 2 && Rows(grid).All(row => (int)Property(row, "Available")! > 0), "Available Places Only hides full courses");
        NoPasswords(grid); U.Snapshot(dashboard, "catalogue-filters");
    }

    private async Task StudentEnrollment()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f, "one@ui.example");
        U.Assert(!HasButton(dashboard, "Manage Courses") && !HasButton(dashboard, "Academic Structure"), "Student administration controls are absent");
        await SelectCourse(dashboard, "TINY", "_courses");
        await U.Popups(dashboard, "Enroll In Course", ("Enroll In Course", "Enroll", NativeDialogs.Yes),
            ("Registration Successful", "registered successfully", NativeDialogs.Ok));
        U.Assert(f.Data.Registrations.Any(r => r.StudentId == f.Student1 && r.CourseId == f.Tiny), "Student enrollment is saved through the UI");
        var row = Rows(Field<DataGridView>(dashboard, "_courses")).Single(r => (int)Property(r, "Id")! == f.Tiny);
        U.Assert((int)Property(row, "Available")! == 0 && Equals(Property(row, "RegistrationStatus"), "Registered"),
            "Registration event refreshes capacity and registration status in the open catalogue");
        await U.Popups(dashboard, "Enroll In Course", ("Enroll In Course", "Enroll", NativeDialogs.Yes),
            ("Erasmus Course Manager", "already registered", NativeDialogs.Ok));
        U.Assert(f.Data.Registrations.Count(r => r.StudentId == f.Student1 && r.CourseId == f.Tiny) == 1, "Duplicate UI enrollment does not create another record");
        var registrations = await U.Open<RegistrationsForm>(dashboard, "My Registrations");
        var grid = Field<DataGridView>(registrations, "_grid");
        U.Assert(Rows(grid).Count == 1 && Rows(grid).All(r => (int)Property(r, "StudentId")! == f.Student1), "My Registrations shows only the current student's records");
        U.Assert(Field<Label>(registrations, "_status").Text.Contains("Displayed ECTS: 5"), "Personal registration view calculates displayed ECTS");
        U.Assert(!HasButton(registrations, "Register Student"), "Students cannot register other students from their registration view");
        await U.SetText(registrations, "_search", "OTHER");
        U.Assert(Rows(grid).Count == 0, "Personal course search does not reveal another student's course");
        await U.SetText(registrations, "_search", "");
        await U.SelectRow(grid, _ => true);
        await U.Popup(registrations, "Cancel Registration", "Cancel Registration", "Cancel", NativeDialogs.No);
        U.Assert(f.Data.Registrations.Any(r => r.StudentId == f.Student1 && r.CourseId == f.Tiny), "Declining cancellation preserves enrollment");
        await U.Popup(registrations, "Cancel Registration", "Cancel Registration", "Cancel", NativeDialogs.Yes);
        U.Assert(Rows(grid).Count == 0 && !f.Data.Registrations.Any(r => r.StudentId == f.Student1), "Confirmed cancellation removes only this student's enrollment");
        U.Assert(f.Data.Registrations.Any(r => r.StudentId == f.Student2), "Cancelling a personal registration preserves other students' records");
        await U.Close(registrations);
        row = Rows(Field<DataGridView>(dashboard, "_courses")).Single(r => (int)Property(r, "Id")! == f.Tiny);
        U.Assert((int)Property(row, "Available")! == 1 && Equals(Property(row, "RegistrationStatus"), "Not Registered"), "Cancellation refreshes the catalogue and restores its place");
        U.Snapshot(dashboard, "student-dashboard");
    }

    private async Task FullCourse()
    {
        var f = new Fixture(fillTiny: true); var (_, dashboard) = await Login(f, "two@ui.example");
        await SelectCourse(dashboard, "TINY", "_courses");
        int before = f.Data.Registrations.Count;
        await U.Popups(dashboard, "Enroll In Course", ("Enroll In Course", "Enroll", NativeDialogs.Yes),
            ("Erasmus Course Manager", "course is full", NativeDialogs.Ok));
        U.Assert(f.Data.Registrations.Count == before && !f.Data.Registrations.Any(r => r.StudentId == f.Student2 && r.CourseId == f.Tiny),
            "A full shared course rejects another student without a false success");
        Field<CheckBox>(dashboard, "_availableOnly").Checked = true; await U.Settle();
        U.Assert(Rows(Field<DataGridView>(dashboard, "_courses")).All(r => (int)Property(r, "Id")! != f.Tiny),
            "The full course disappears under the availability filter");
    }

    private async Task AdminRegistrations()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        var registrations = await U.Open<RegistrationsForm>(dashboard, "Manage Registrations");
        var grid = Field<DataGridView>(registrations, "_grid");
        U.Assert(Rows(grid).Count == 1 && HasButton(registrations, "Register Student"), "Administrator sees all records and enrollment controls");
        var enrollment = await U.Open<EnrollmentForm>(registrations, "Register Student");
        var studentOptions = Field<ComboBox>(enrollment, "_student");
        int inactiveId = f.Data.Users.Single(u => u.Email == "inactive@ui.example").Id;
        U.Assert(studentOptions.Items.Cast<object>().All(o => !Equals(Property(o, "Id"), inactiveId)), "Inactive students are absent from enrollment choices");
        await U.SelectId(enrollment, "_student", f.Student1); await U.SelectId(enrollment, "_course", f.Tiny);
        await U.Click(enrollment, "Register Student"); await U.Gone(enrollment);
        U.Assert(Rows(grid).Count == 2 && f.Data.Registrations.Any(r => r.StudentId == f.Student1 && r.CourseId == f.Tiny), "Administrator enrollment saves and refreshes the open registration table");
        enrollment = await U.Open<EnrollmentForm>(registrations, "Register Student");
        await U.SelectId(enrollment, "_student", f.Student1); await U.SelectId(enrollment, "_course", f.Tiny);
        await U.Popup(enrollment, "Register Student", "Could Not Register Student", "already registered");
        U.Assert(enrollment.Visible, "Duplicate enrollment leaves the administrator editor open for correction");
        await U.SelectId(enrollment, "_student", f.Student2);
        await U.Popup(enrollment, "Register Student", "Could Not Register Student", "course is full");
        await U.Click(enrollment, "Cancel"); await U.Gone(enrollment);
        await U.SelectId(registrations, "_courseFilter", f.Tiny);
        U.Assert(Rows(grid).Count == 1 && (int)Property(Rows(grid)[0], "CourseId")! == f.Tiny, "Administrator course filter narrows the registration list");
        await U.SetText(registrations, "_search", "UI-001");
        U.Assert(Rows(grid).Count == 1, "Registration search recognizes student numbers");
        await U.SetText(registrations, "_search", "two@ui.example");
        U.Assert(Rows(grid).Count == 0, "Search and course filter are applied together");
        await U.SetText(registrations, "_search", ""); await U.SelectRow(grid, _ => true);
        await U.Popup(registrations, "Cancel Registration", "Cancel Registration", "Cancel", NativeDialogs.Yes);
        U.Assert(!f.Data.Registrations.Any(r => r.CourseId == f.Tiny), "Administrator can cancel a selected student's registration");
        await U.SelectId(registrations, "_courseFilter", null);
        U.Assert(Rows(grid).Count == 1 && (int)Property(Rows(grid)[0], "StudentId")! == f.Student2, "Cancellation preserves another student's unrelated enrollment");
        NoPasswords(grid); U.Snapshot(registrations, "admin-registrations");
    }

    private async Task AcademicRoster()
    {
        var f = new Fixture(fillTiny: true); var (_, dashboard) = await Login(f, "teacher1@ui.example");
        var catalogue = Field<DataGridView>(dashboard, "_courses");
        U.Assert(Rows(catalogue).Count == 1 && Equals(Property(Rows(catalogue)[0], "Code"), "TINY"), "Academician catalogue shows only assigned courses");
        U.Assert(!HasButton(dashboard, "Enroll In Course") && !HasButton(dashboard, "Manage Users")
            && !HasButton(dashboard, "Manage Courses"), "Academic dashboard hides student/admin mutations");
        await SelectCourse(dashboard, "TINY", "_courses");
        var roster = await U.Open<RegistrationsForm>(dashboard, "View Students");
        var grid = Field<DataGridView>(roster, "_grid");
        U.Assert(Rows(grid).Count == 1 && (int)Property(Rows(grid)[0], "StudentId")! == f.Student1, "View Students lists only the selected assigned course's students");
        U.Assert(!HasButton(roster, "Cancel Registration") && !HasButton(roster, "Register Student"), "Academic roster is read-only");
        U.Assert(!Field<ComboBox>(roster, "_courseFilter").Enabled, "Course roster cannot switch to an unauthorized course");
        U.Assert(grid.Columns.Cast<DataGridViewColumn>().Any(c => c.DataPropertyName == "StudentNumber")
            && grid.Columns.Cast<DataGridViewColumn>().Any(c => c.DataPropertyName == "HomeUniversity"), "Roster exposes student number and home university fields");
        await U.SetText(roster, "_search", "UI-001");
        U.Assert(Rows(grid).Count == 1, "Academic roster search recognizes student number");
        await U.SetText(roster, "_search", "two@ui.example");
        U.Assert(Rows(grid).Count == 0, "Academic roster search cannot reveal another course's student");
        await U.SetText(roster, "_search", ""); NoPasswords(grid); U.Snapshot(roster, "academic-roster");
    }

    private async Task LinkedRules()
    {
        var f = new Fixture(fillTiny: true, fillOther: true); var (_, dashboard) = await Login(f);
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses");
        await SelectCourse(courses, "TINY");
        await U.Popups(courses, "Delete Course", ("Delete Course", "Delete", NativeDialogs.Yes),
            ("Course Management", "registrations before deleting", NativeDialogs.Ok));
        U.Assert(f.Data.Courses.Any(c => c.Id == f.Tiny), "A registered course cannot be deleted from the UI");
        await SelectCourse(courses, "OTHER");
        var editor = await U.Open<CourseEditorForm>(courses, "Edit Course");
        Field<NumericUpDown>(editor, "_capacity").Value = 1;
        await U.Popup(editor, "Save", "Could Not Save Course", "enrollment count");
        U.Assert(f.Data.Courses.Single(c => c.Id == f.Other).Capacity == 3, "Capacity cannot be reduced below the two current registrations");
        await U.Click(editor, "Cancel"); await U.Gone(editor); await U.Close(courses);
        var users = await U.Open<UserManagementForm>(dashboard, "Manage Users");
        await SelectUser(users, "one@ui.example");
        await U.Popups(users, "Delete", ("Delete User", "Delete the account", NativeDialogs.Yes),
            ("User Management", "registrations before deleting", NativeDialogs.Ok));
        U.Assert(f.Data.Users.Any(u => u.Id == f.Student1), "A registered student cannot be deleted");
        await SelectUser(users, "teacher1@ui.example");
        var userEditor = await U.Open<UserEditorForm>(users, "Edit");
        Field<CheckBox>(userEditor, "_active").Checked = false;
        await U.Popup(userEditor, "Save", "Could Not Save User", "Unassign");
        U.Assert(f.Data.Users.Single(u => u.Id == f.Teacher1).IsActive, "An assigned academician cannot be deactivated");
        await U.Click(userEditor, "Cancel"); await U.Gone(userEditor);
        await SelectUser(users, Fixture.AdminEmail);
        await U.Popups(users, "Delete", ("Delete User", "Delete the account", NativeDialogs.Yes),
            ("User Management", "last active administrator", NativeDialogs.Ok));
        U.Assert(f.Data.Users.OfType<Administrator>().Count() == 1, "The last administrator cannot be deleted");
        userEditor = await U.Open<UserEditorForm>(users, "Edit");
        Field<CheckBox>(userEditor, "_active").Checked = false;
        await U.Popup(userEditor, "Save", "Could Not Save User", "last active administrator");
        U.Assert(f.Services.Session.IsLoggedIn, "Rejected administrator deactivation keeps the session active");
        await U.Click(userEditor, "Cancel"); await U.Gone(userEditor); await U.Close(users);
        var units = await U.Open<AcademicStructureForm>(dashboard, "Academic Structure");
        Field<TabControl>(units, "_tabs").SelectedIndex = 1;
        await U.SelectRow(Field<DataGridView>(units, "_departments"), row => (int)Property(row, "Id")! == f.Department1);
        await U.Popups(units, "Delete Selected", ("Delete Academic Unit", "Delete", NativeDialogs.Yes),
            ("Academic Structure", "linked to academics or courses", NativeDialogs.Ok));
        U.Assert(f.Data.Departments.Any(d => d.Id == f.Department1), "A referenced academic department cannot be deleted");
    }

    private async Task EmptyAndInline()
    {
        var f = new Fixture(full: false); var (login, dashboard) = await Login(f);
        U.Assert(Rows(Field<DataGridView>(dashboard, "_courses")).Count == 0, "An empty course catalogue opens without crashing");
        await U.Popup(dashboard, "View Students", "Erasmus Course Manager", "Select a course");
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses");
        await U.Popup(courses, "Edit Course", "Course Management", "Select a course");
        await U.Popup(courses, "Delete Course", "Course Management", "Select a course");
        await U.Close(courses);
        var registrations = await U.Open<RegistrationsForm>(dashboard, "Manage Registrations");
        await U.Popup(registrations, "Cancel Registration", "Registrations", "Select a registration");
        var enrollment = await U.Open<EnrollmentForm>(registrations, "Register Student");
        U.Assert(!Button(enrollment, "Register Student").Enabled, "Enrollment is disabled when students/courses are missing");
        await U.Click(enrollment, "Cancel"); await U.Gone(enrollment); await U.Close(registrations);
        var users = await U.Open<UserManagementForm>(dashboard, "Manage Users");
        await U.SelectText(users, "_roleFilter", "Academician");
        await U.Popup(users, "Edit", "User Management", "Select a user");
        var editor = await U.Open<UserEditorForm>(users, "Add User");
        await U.SelectText(editor, "_role", "Academician");
        var picker = Field<DepartmentPicker>(editor, "_department");
        U.Assert(Field<CheckedListBox>(picker, "_departments").Items.Count == 0, "Academic editor initially shows an empty department list");
        await U.Click(picker, "Add Department");
        var faculty = await U.Form<AcademicUnitEditorForm>(form => form.Text == "Add Faculty");
        await U.SetText(faculty, "_code", "NEW"); await U.SetText(faculty, "_name", "New Faculty"); await Save(faculty);
        var department = await U.Form<AcademicUnitEditorForm>(form => form.Text == "Add Department");
        await U.SetText(department, "_code", "DEP"); await U.SetText(department, "_name", "New Department"); await Save(department);
        U.Assert(picker.SelectedIds.Count == 1 && picker.PrimaryId == picker.SelectedIds[0], "Inline creation adds and selects the first department and primary affiliation");
        department = await U.Open<AcademicUnitEditorForm>(picker, "Add Department");
        await U.SetText(department, "_code", "dep"); await U.SetText(department, "_name", "Other Department");
        await U.Popup(department, "Save", "Add Department", "already has a department");
        await U.SetText(department, "_code", "PHY"); await U.SetText(department, "_name", "Physics"); await Save(department);
        U.Assert(picker.SelectedIds.Count == 2 && f.Data.Departments.Count == 2, "Additional inline departments are reusable saved choices");
        await U.Click(editor, "Cancel"); await U.Gone(editor);
        U.Assert(f.Data.Users.Count == 1 && f.Data.Departments.Count == 2, "Cancelling the account keeps independently added academic units without creating an account");
        editor = await U.Open<UserEditorForm>(users, "Add User"); await U.SelectText(editor, "_role", "Academician");
        picker = Field<DepartmentPicker>(editor, "_department");
        U.Assert(Field<CheckedListBox>(picker, "_departments").Items.Count == 2, "A subsequent academician form sees previously added departments");
        var first = f.Data.Departments[0].Id;
        await Pick(picker, new[] { first }, first);
        await FillUser(editor, "UI Unassigned Teacher", "unassigned@ui.example"); await Save(editor);
        await U.Close(users); await SignOut(login, dashboard); await U.Close(login);
        var (_, academicDashboard) = await Login(f, "unassigned@ui.example");
        U.Assert(Rows(Field<DataGridView>(academicDashboard, "_courses")).Count == 0, "An academician with no assigned courses gets an empty dashboard");
        await U.Popup(academicDashboard, "View Students", "Erasmus Course Manager", "Select a course");
    }

    private async Task RestartPersistence()
    {
        var f = new Fixture(); var (login, dashboard) = await Login(f);
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses");
        var editor = await U.Open<CourseEditorForm>(courses, "Add Course");
        await FillCourse(editor, f, "PERSIST", "Persistent UI Course"); await Save(editor); await U.Close(courses);
        int courseId = f.Data.Courses.Single(c => c.Code == "PERSIST").Id;
        var registrations = await U.Open<RegistrationsForm>(dashboard, "Manage Registrations");
        var enrollment = await U.Open<EnrollmentForm>(registrations, "Register Student");
        await U.SelectId(enrollment, "_student", f.Student1); await U.SelectId(enrollment, "_course", courseId);
        await U.Click(enrollment, "Register Student"); await U.Gone(enrollment); await U.Close(registrations);
        var users = await U.Open<UserManagementForm>(dashboard, "Manage Users"); await SelectUser(users, "one@ui.example");
        var reset = await U.Open<ResetPasswordForm>(users, "Reset Password");
        await U.SetText(reset, "_password", "PersistPassword123!"); await U.SetText(reset, "_confirm", "PersistPassword123!");
        await U.Popup(reset, "Reset Password", "Password Reset Successful", "reset successfully"); await U.Gone(reset);
        await U.Close(users); await SignOut(login, dashboard); await U.Close(login);
        f.Reload();
        U.Assert(!f.Services.Users.NeedsInitialSetup, "Reloaded data does not reopen administrator setup");
        var (_, reopened) = await Login(f, "one@ui.example", "PersistPassword123!");
        var row = Rows(Field<DataGridView>(reopened, "_courses")).Single(r => Equals(Property(r, "Code"), "PERSIST"));
        U.Assert(Equals(Property(row, "RegistrationStatus"), "Registered") && (int)Property(row, "Available")! == 1,
            "A new store/form instance loads saved course values and enrollment status");
        var personal = await U.Open<RegistrationsForm>(reopened, "My Registrations");
        U.Assert(Rows(Field<DataGridView>(personal, "_grid")).Count == 1
            && Equals(Property(Rows(Field<DataGridView>(personal, "_grid"))[0], "CourseCode"), "PERSIST"),
            "Personal registrations survive closing and reopening all application services/forms");
    }

    private async Task LegacyMigration()
    {
        var f = new Fixture(seed: false);
        var hash = new PasswordHasher().Hash(Fixture.Password);
        var payload = new
        {
            Users = new object[]
            {
                new Dictionary<string, object> { ["$type"] = "administrator", ["Id"] = 1,
                    ["FullName"] = "Legacy Admin", ["Email"] = Fixture.AdminEmail, ["PasswordHash"] = hash, ["IsActive"] = true },
                new Dictionary<string, object> { ["$type"] = "academician", ["Id"] = 2,
                    ["FullName"] = "Legacy Teacher", ["Email"] = "legacyteacher@ui.example", ["PasswordHash"] = hash,
                    ["IsActive"] = true, ["Department"] = "Computer Engineering" },
                new Dictionary<string, object> { ["$type"] = "student", ["Id"] = 3,
                    ["FullName"] = "Legacy Student", ["Email"] = "legacystudent@ui.example", ["PasswordHash"] = hash,
                    ["IsActive"] = true, ["StudentNumber"] = "OLD-001", ["HomeUniversity"] = "Legacy University" }
            },
            Courses = new[] { new Course(1, "LEGACY", "Legacy Course", 20, 5, 2) },
            Registrations = new[] { new Registration(1, 3, 1, DateTime.UtcNow) }
        };
        string original = JsonSerializer.Serialize(payload);
        File.WriteAllText(AppSettings.DataFilePath, original); f.Reload();
        var (_, dashboard) = await Login(f);
        var row = Rows(Field<DataGridView>(dashboard, "_courses")).Single();
        U.Assert(Equals(Property(row, "Departments"), "Not Classified"), "Legacy courses appear without an invented department");
        var units = await U.Open<AcademicStructureForm>(dashboard, "Academic Structure");
        U.Assert(Rows(Field<DataGridView>(units, "_faculties")).Any(r => Equals(Property(r, "Name"), "Imported Departments")), "Legacy academic departments are visible under the import group");
        var editor = await U.Open<AcademicUnitEditorForm>(units, "Add Faculty");
        await U.SetText(editor, "_code", "REAL"); await U.SetText(editor, "_name", "Real Faculty"); await Save(editor);
        U.Assert(File.ReadAllText(AppSettings.DataFilePath + ".pre-structure-v1.bak") == original, "First migrated save backs up the exact original JSON");
        int facultyId = f.Data.Faculties.Single(x => x.Code == "REAL").Id;
        int departmentId = f.Data.Departments.Single().Id;
        Field<TabControl>(units, "_tabs").SelectedIndex = 1;
        await U.SelectRow(Field<DataGridView>(units, "_departments"), _ => true);
        editor = await U.Open<AcademicUnitEditorForm>(units, "Edit Selected");
        await U.SelectId(editor, "_faculty", facultyId); await U.SetText(editor, "_code", "CSE"); await Save(editor);
        U.Assert(f.Data.AcademicianDepartments.Single().DepartmentId == departmentId, "Moving imported departments preserves academic affiliation IDs");
        await U.Close(units);
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses"); await SelectCourse(courses, "LEGACY");
        var courseEditor = await U.Open<CourseEditorForm>(courses, "Edit Course");
        await Pick(Field<DepartmentPicker>(courseEditor, "_departments"), new[] { departmentId }, departmentId); await Save(courseEditor);
        U.Assert(f.Data.Courses.Single().DepartmentId == departmentId && f.Data.Registrations.Single().StudentId == 3,
            "Classifying a legacy course preserves existing student registrations");
        using var document = JsonDocument.Parse(File.ReadAllText(AppSettings.DataFilePath));
        U.Assert(document.RootElement.GetProperty("SchemaVersion").GetInt32() == 2, "UI changes save the migrated schema version");
    }

    private async Task SaveFailure()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses");
        var editor = await U.Open<CourseEditorForm>(courses, "Add Course");
        await FillCourse(editor, f, "FAILSAVE", "Must Not Be Saved");
        string dataDirectory = TestStorage.CurrentDirectory;
        string preserved = dataDirectory + ".preserved";
        // Both paths are inside this run's generated test directory.
        Directory.Move(dataDirectory, preserved);
        File.WriteAllText(dataDirectory, "A file blocks test directory creation.");
        try
        {
            await U.Popup(editor, "Save", "Could Not Save Course");
            U.Assert(editor.Visible && editor.DialogResult != DialogResult.OK, "Save failure keeps the editor open without success");
            U.Assert(!f.Services.Courses.SearchCourses().Any(c => c.Code == "FAILSAVE"), "A UI save failure leaves the live store unchanged");
        }
        finally
        {
            if (File.Exists(dataDirectory)) File.Delete(dataDirectory);
            if (Directory.Exists(preserved)) Directory.Move(preserved, dataDirectory);
        }
        U.Assert(!f.Data.Courses.Any(c => c.Code == "FAILSAVE"), "Save failure does not alter the preserved test data file");
        await U.Click(editor, "Cancel"); await U.Gone(editor);
    }

    private async Task WindowResize()
    {
        var f = new Fixture(); var (_, dashboard) = await Login(f);
        dashboard.Size = dashboard.MinimumSize; await U.Settle();
        var grid = Field<DataGridView>(dashboard, "_courses");
        U.Assert(grid.Visible && grid.Width > 200 && grid.Height > 80, "Catalogue grid remains usable at the minimum window size");
        U.Assert(Descendants(dashboard).OfType<FlowLayoutPanel>().Any(p => p.AutoScroll), "Dashboard action bar supports overflow scrolling");
        U.Snapshot(dashboard, "minimum-dashboard");
        dashboard.Size = new Size(1400, 900); await U.Settle();
        U.Assert(grid.Height > 200, "Catalogue expands when the window is enlarged");
        var courses = await U.Open<CourseManagementForm>(dashboard, "Manage Courses");
        var editor = await U.Open<CourseEditorForm>(courses, "Add Course");
        editor.Size = editor.MinimumSize; await U.Settle();
        var fields = Descendants(editor).OfType<FlowLayoutPanel>().First(p => p.AutoScroll);
        U.Assert(fields.AutoScroll && Field<DepartmentPicker>(editor, "_departments").Height > 100, "Long editor fields use a scrollable container");
        U.Assert(Field<NumericUpDown>(editor, "_capacity").Minimum == 1 && Field<NumericUpDown>(editor, "_ects").Minimum == 1,
            "Numeric inputs prevent zero/negative capacity and ECTS values");
        fields.ScrollControlIntoView(Field<DepartmentPicker>(editor, "_departments")); await U.Settle();
        U.Snapshot(editor, "minimum-course-editor");
        // This is a geometry smoke check, not a visual/pixel-perfect assertion.
    }
}
