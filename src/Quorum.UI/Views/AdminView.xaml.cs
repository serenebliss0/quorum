using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Quorum.Data.Models;
using Quorum.Logic.Services;
using Quorum.UI.Services;

namespace Quorum.UI.Views;

public partial class AdminView : UserControl, IResponsiveView
{
    private readonly IQuorumGateway _gateway;
    private readonly User _currentUser;
    private readonly Action _onLogout;
    private readonly Action<string> _onInstitutionUpdated;
    private readonly List<NavItemEntry> _navItems;
    private bool _isWindowCompact;
    private bool _isUserCollapsed;

    public AdminView(
        IQuorumGateway gateway,
        User currentUser,
        Action onLogout,
        Action<string> onInstitutionUpdated)
    {
        InitializeComponent();
        _gateway = gateway;
        _currentUser = currentUser;
        _onLogout = onLogout;
        _onInstitutionUpdated = onInstitutionUpdated;

        _navItems =
        [
            new NavItemEntry(CoursesNavBtn, CoursesIndicator, CoursesIcon, CoursesNavLabel, CoursesPage),
            new NavItemEntry(CreateCourseNavBtn, CreateCourseIndicator, CreateCourseIcon, CreateCourseNavLabel, CreateCoursePage),
            new NavItemEntry(EnrolmentsNavBtn, EnrolmentsIndicator, EnrolmentsIcon, EnrolmentsNavLabel, EnrolmentsPage),
            new NavItemEntry(TeachersNavBtn, TeachersIndicator, TeachersIcon, TeachersNavLabel, TeachersPage),
            new NavItemEntry(StudentsNavBtn, StudentsIndicator, StudentsIcon, StudentsNavLabel, StudentsPage),
            new NavItemEntry(PolicyNavBtn, PolicyIndicator, PolicyIcon, PolicyNavLabel, PolicyPage),
            new NavItemEntry(ProfileNavBtn, ProfileIndicator, ProfileIcon, ProfileNavLabel, ProfilePage)
        ];

        ProfilePage.Bind(_gateway, _currentUser, OnProfileSaved);
        LoadData();
        SelectPage(0, "All Courses");
    }

    public void SetCompactMode(bool isCompact)
    {
        _isWindowCompact = isCompact;
        ApplyRailState();

        if (isCompact)
        {
            TeacherSplitGap.Width = new GridLength(0);
            TeacherSplitRight.Width = new GridLength(0);
            Grid.SetRow(TeacherListPanel, 1);
            Grid.SetColumn(TeacherListPanel, 0);
            TeacherListPanel.Margin = new Thickness(0, 14, 0, 0);

            StudentSplitGap.Width = new GridLength(0);
            StudentSplitRight.Width = new GridLength(0);
            Grid.SetRow(StudentListPanel, 1);
            Grid.SetColumn(StudentListPanel, 0);
            StudentListPanel.Margin = new Thickness(0, 14, 0, 0);
        }
        else
        {
            TeacherSplitGap.Width = new GridLength(16);
            TeacherSplitRight.Width = new GridLength(1.3, GridUnitType.Star);
            Grid.SetRow(TeacherListPanel, 0);
            Grid.SetColumn(TeacherListPanel, 2);
            TeacherListPanel.Margin = new Thickness(0);

            StudentSplitGap.Width = new GridLength(16);
            StudentSplitRight.Width = new GridLength(1.35, GridUnitType.Star);
            Grid.SetRow(StudentListPanel, 0);
            Grid.SetColumn(StudentListPanel, 2);
            StudentListPanel.Margin = new Thickness(0);
        }
    }

    private void OnToggleNavClick(object sender, RoutedEventArgs e)
    {
        _isUserCollapsed = !_isUserCollapsed;
        ApplyRailState();
    }

    private void ApplyRailState()
    {
        bool collapsed = _isWindowCompact || _isUserCollapsed;
        NavRailHelper.ApplyRailState(
            NavColumn,
            RailGrid,
            collapsed,
            ToggleNavBtn,
            ToggleNavIcon,
            CollapseNavLabel,
            _navItems,
            LogoutBtn,
            LogoutIcon,
            LogoutLabel);
    }

    private void LoadData()
    {
        string email = string.IsNullOrWhiteSpace(_currentUser.Email) ? "No email set" : _currentUser.Email;
        AdminIdentityText.Text = $"Administrator · {_currentUser.FullName} · {email}";

        List<CourseDisplayItem> courses = _gateway.BrowseCourses();
        AllCoursesGrid.ItemsSource = courses;
        CourseFilterCombo.ItemsSource = courses;
        CoTeacherCourseCombo.ItemsSource = courses;

        if (courses.Count > 0)
        {
            AllCoursesGrid.SelectedIndex = 0;
            CourseFilterCombo.SelectedIndex = 0;
            CoTeacherCourseCombo.SelectedIndex = 0;
        }

        InstitutionNameBox.Text = _gateway.GetInstitutionName();
        List<TeacherDisplayItem> teachers = _gateway.GetTeachers(_currentUser);
        TeachersGrid.ItemsSource = teachers;
        CoTeacherPickerCombo.ItemsSource = teachers;
        if (teachers.Count > 0 && CoTeacherPickerCombo.SelectedItem is null)
            CoTeacherPickerCombo.SelectedIndex = 0;

        StudentsGrid.ItemsSource = _gateway.GetStudents(_currentUser);

        AcademicPolicy policy = _gateway.GetPolicy();
        MinCreditsBox.Text = policy.MinCredits.ToString();
        MaxCreditsBox.Text = policy.MaxCredits.ToString();
        RegistrationStartPicker.SelectedDate = policy.RegistrationStart;
        RegistrationEndPicker.SelectedDate = policy.RegistrationEnd;
        AllowedEmailDomainBox.Text = policy.AllowedEmailDomain;
        DepartmentsBox.Text = string.Join(", ", policy.Departments);
        LevelsBox.Text = string.Join(", ", policy.Levels);

        TeacherDepartmentCombo.ItemsSource = policy.Departments;
        if (TeacherDepartmentCombo.Items.Count > 0) TeacherDepartmentCombo.SelectedIndex = 0;

        StudentDepartmentCombo.ItemsSource = policy.Departments;
        if (StudentDepartmentCombo.Items.Count > 0) StudentDepartmentCombo.SelectedIndex = 0;

        StudentLevelCombo.ItemsSource = policy.Levels;
        if (StudentLevelCombo.Items.Count > 0) StudentLevelCombo.SelectedIndex = 0;

        AdminCourseDepartmentCombo.ItemsSource = new[] { "All Departments" }.Concat(policy.Departments).ToList();
        AdminCourseDepartmentCombo.SelectedIndex = 0;

        AdminCourseLevelCombo.ItemsSource = new[] { "All Levels" }.Concat(policy.Levels).ToList();
        AdminCourseLevelCombo.SelectedIndex = 0;
    }

    private void OnCourseRowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (AllCoursesGrid.SelectedItem is not CourseDisplayItem selected) return;
        SelectedCourseLabel.Text = $"Selected: {selected.Code}";
        EditCreditsBox.Text = selected.Credits.ToString();
    }

    private void OnCourseFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CourseFilterCombo.SelectedItem is not CourseDisplayItem selected) return;
        AllEnrolmentsGrid.ItemsSource = _gateway.GetCourseEnrolments(_currentUser, selected.Code);
    }

    private void OnUpdateCreditsClick(object sender, RoutedEventArgs e)
    {
        if (AllCoursesGrid.SelectedItem is not CourseDisplayItem selected)
        {
            ShowResult(OperationResult.Failure("Select a course first."));
            return;
        }

        if (!int.TryParse(EditCreditsBox.Text, out int credits))
        {
            ShowResult(OperationResult.Failure("Credits must be a whole number from 1 to 6."));
            return;
        }

        OperationResult result = _gateway.UpdateCourseCredits(_currentUser, selected.Code, credits);
        ShowResult(result);
        if (result.IsSuccess) LoadData();
    }

    private void OnCreateCourseClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(AdminCourseCapacityBox.Text, out int capacity) ||
            !int.TryParse(AdminCourseMinToRunBox.Text, out int minToRun))
        {
            ShowResult(OperationResult.Failure("Capacity and MinToRun must be whole numbers."));
            return;
        }

        OperationResult result = _gateway.CreateCourse(
            _currentUser,
            AdminCourseCodeBox.Text,
            AdminCourseTitleBox.Text,
            capacity,
            minToRun,
            AdminCourseDepartmentCombo.SelectedItem as string ?? string.Empty,
            AdminCourseLevelCombo.SelectedItem as string ?? string.Empty);

        ShowResult(result);
        if (result.IsSuccess)
        {
            AdminCourseCodeBox.Clear();
            AdminCourseTitleBox.Clear();
            AdminCourseCapacityBox.Clear();
            AdminCourseMinToRunBox.Clear();
            LoadData();
        }
    }

    private void OnSaveInstitutionClick(object sender, RoutedEventArgs e)
    {
        OperationResult result = _gateway.SaveInstitutionName(_currentUser, InstitutionNameBox.Text);
        ShowResult(result);
        if (result.IsSuccess)
        {
            _onInstitutionUpdated(_gateway.GetInstitutionName());
        }
    }

    private void OnAddTeacherClick(object sender, RoutedEventArgs e)
    {
        OperationResult result = _gateway.AddTeacherByAdmin(
            _currentUser,
            TeacherFullNameBox.Text,
            TeacherUsernameBox.Text,
            TeacherPasswordBox.Password,
            TeacherEmailBox.Text,
            TeacherDepartmentCombo.SelectedItem as string ?? string.Empty);

        ShowResult(result);
        if (result.IsSuccess)
        {
            TeacherFullNameBox.Clear();
            TeacherUsernameBox.Clear();
            TeacherEmailBox.Clear();
            TeacherPasswordBox.Clear();
            LoadData();
        }
    }

    private void OnAssignCoTeacherClick(object sender, RoutedEventArgs e)
    {
        if (CoTeacherCourseCombo.SelectedItem is not CourseDisplayItem course ||
            CoTeacherPickerCombo.SelectedItem is not TeacherDisplayItem teacher)
        {
            ShowResult(OperationResult.Failure("Select a course and a teacher first."));
            return;
        }

        OperationResult result = _gateway.AssignCoTeacher(_currentUser, course.Code, teacher.Id);
        ShowResult(result);
        if (result.IsSuccess) LoadData();
    }

    private void OnSavePolicyClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(MinCreditsBox.Text, out int minCredits) ||
            !int.TryParse(MaxCreditsBox.Text, out int maxCredits) ||
            RegistrationStartPicker.SelectedDate is null ||
            RegistrationEndPicker.SelectedDate is null)
        {
            ShowResult(OperationResult.Failure("Enter valid credit limits and registration dates."));
            return;
        }

        AcademicPolicy policy = new()
        {
            MinCredits = minCredits,
            MaxCredits = maxCredits,
            RegistrationStart = RegistrationStartPicker.SelectedDate.Value,
            RegistrationEnd = RegistrationEndPicker.SelectedDate.Value,
            AllowedEmailDomain = AllowedEmailDomainBox.Text,
            Departments = DepartmentsBox.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Levels = LevelsBox.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        };

        OperationResult result = _gateway.SavePolicy(_currentUser, policy);
        ShowResult(result);
        if (result.IsSuccess)
        {
            LoadData();
            ProfilePage.Bind(_gateway, _currentUser, OnProfileSaved);
        }
    }

    private void OnAddStudentClick(object sender, RoutedEventArgs e)
    {
        OperationResult result = _gateway.AddStudentByAdmin(
            _currentUser,
            StudentFullNameBox.Text,
            StudentUsernameBox.Text,
            StudentPasswordBox.Password,
            StudentMatricBox.Text,
            StudentEmailBox.Text,
            StudentDepartmentCombo.SelectedItem as string ?? string.Empty,
            StudentLevelCombo.SelectedItem as string ?? string.Empty);

        ShowResult(result);
        if (result.IsSuccess)
        {
            StudentFullNameBox.Clear();
            StudentUsernameBox.Clear();
            StudentMatricBox.Clear();
            StudentEmailBox.Clear();
            StudentPasswordBox.Clear();
            LoadData();
        }
    }

    private void OnImportStudentsCsvClick(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            Title = "Import Students CSV",
            Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true) return;

        string csvContent = File.ReadAllText(dialog.FileName);
        OperationResult result = _gateway.ImportStudentsFromCsv(_currentUser, csvContent);
        ShowResult(result);
        if (result.IsSuccess) LoadData();
    }

    private void OnProfileSaved(OperationResult result)
    {
        ShowResult(result);
        LoadData();
    }

    private void ShowResult(OperationResult result)
    {
        StatusBannerText.Text = result.Message;
        StatusBanner.Visibility = Visibility.Visible;
    }

    private void SelectPage(int index, string title)
    {
        PageHeadingText.Text = title;
        NavRailHelper.SelectPage(this, index, _navItems, WorkspaceScroll);
    }

    private void OnSelectCoursesNav(object sender, RoutedEventArgs e) => SelectPage(0, "All Courses");
    private void OnSelectCreateCourseNav(object sender, RoutedEventArgs e) => SelectPage(1, "Create Course");
    private void OnSelectEnrolmentsNav(object sender, RoutedEventArgs e) => SelectPage(2, "All Enrolments");
    private void OnSelectTeachersNav(object sender, RoutedEventArgs e) => SelectPage(3, "Teachers & Faculty");
    private void OnSelectStudentsNav(object sender, RoutedEventArgs e) => SelectPage(4, "Students & CSV Import");
    private void OnSelectPolicyNav(object sender, RoutedEventArgs e) => SelectPage(5, "Settings & Policy");
    private void OnSelectProfileNav(object sender, RoutedEventArgs e) => SelectPage(6, "My Profile");

    private void OnLogoutClick(object sender, RoutedEventArgs e) => _onLogout();
}
