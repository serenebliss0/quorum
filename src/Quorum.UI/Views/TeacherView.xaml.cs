using System.Windows;
using System.Windows.Controls;
using Quorum.Data.Models;
using Quorum.Logic.Services;
using Quorum.UI.Services;

namespace Quorum.UI.Views;

public partial class TeacherView : UserControl, IResponsiveView
{
    private readonly IQuorumGateway _gateway;
    private readonly User _currentUser;
    private readonly Action _onLogout;
    private readonly List<NavItemEntry> _navItems;
    private bool _isWindowCompact;
    private bool _isUserCollapsed;

    public TeacherView(IQuorumGateway gateway, User currentUser, Action onLogout)
    {
        InitializeComponent();
        _gateway = gateway;
        _currentUser = currentUser;
        _onLogout = onLogout;

        _navItems =
        [
            new NavItemEntry(CoursesNavBtn, CoursesIndicator, CoursesIcon, CoursesNavLabel, CoursesPage),
            new NavItemEntry(CreateNavBtn, CreateIndicator, CreateIcon, CreateNavLabel, CreateCoursePage),
            new NavItemEntry(EnrolmentsNavBtn, EnrolmentsIndicator, EnrolmentsIcon, EnrolmentsNavLabel, EnrolmentsPage),
            new NavItemEntry(FacultyNavBtn, FacultyIndicator, FacultyIcon, FacultyNavLabel, FacultyPage),
            new NavItemEntry(ProfileNavBtn, ProfileIndicator, ProfileIcon, ProfileNavLabel, ProfilePage)
        ];

        ProfilePage.Bind(_gateway, _currentUser, OnProfileSaved);
        RefreshCourses();
        SelectPage(0, "My Courses");
    }

    public void SetCompactMode(bool isCompact)
    {
        _isWindowCompact = isCompact;
        ApplyRailState();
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

    private void RefreshCourses()
    {
        string dept = string.IsNullOrWhiteSpace(_currentUser.Department) ? "No department set" : _currentUser.Department;
        string email = string.IsNullOrWhiteSpace(_currentUser.Email) ? "No email set" : _currentUser.Email;
        TeacherIdentityText.Text = $"{_currentUser.FullName} · {dept} · {email}";

        List<CourseDisplayItem> myCourses = _gateway.GetTeacherCourses(_currentUser);
        TeacherCoursesGrid.ItemsSource = myCourses;
        EnrolmentCourseCombo.ItemsSource = myCourses;
        AssignCoTeacherCourseCombo.ItemsSource = myCourses;

        if (myCourses.Count > 0)
        {
            if (TeacherCoursesGrid.SelectedItem is null) TeacherCoursesGrid.SelectedIndex = 0;
            if (EnrolmentCourseCombo.SelectedItem is null) EnrolmentCourseCombo.SelectedIndex = 0;
            if (AssignCoTeacherCourseCombo.SelectedItem is null) AssignCoTeacherCourseCombo.SelectedIndex = 0;
        }

        List<CourseDisplayItem> allCourses = _gateway.BrowseCourses();
        AllCourseFacultyGrid.ItemsSource = allCourses;
        if (allCourses.Count > 0 && AllCourseFacultyGrid.SelectedItem is null)
            AllCourseFacultyGrid.SelectedIndex = 0;

        AssignCoTeacherCombo.ItemsSource = _gateway.GetTeachers(_currentUser)
            .Where(t => t.Id != _currentUser.Id)
            .ToList();
        if (AssignCoTeacherCombo.Items.Count > 0 && AssignCoTeacherCombo.SelectedItem is null)
            AssignCoTeacherCombo.SelectedIndex = 0;

        CourseDepartmentCombo.ItemsSource = new[] { "All Departments" }.Concat(_gateway.GetConfiguredDepartments()).ToList();
        if (CourseDepartmentCombo.Items.Count > 0 && CourseDepartmentCombo.SelectedItem is null)
            CourseDepartmentCombo.SelectedIndex = 0;

        CourseLevelCombo.ItemsSource = new[] { "All Levels" }.Concat(_gateway.GetConfiguredLevels()).ToList();
        if (CourseLevelCombo.Items.Count > 0 && CourseLevelCombo.SelectedItem is null)
            CourseLevelCombo.SelectedIndex = 0;
    }

    private void OnTeacherCourseSelected(object sender, SelectionChangedEventArgs e)
    {
        if (TeacherCoursesGrid.SelectedItem is not CourseDisplayItem selected) return;
        EnrolmentCourseCombo.SelectedItem = selected;
    }

    private void OnEnrolmentCourseChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EnrolmentCourseCombo.SelectedItem is not CourseDisplayItem selected) return;
        EnrolmentsHeadingText.Text = $"Enrolled Students — {selected.Code}";
        EnrolledStudentsGrid.ItemsSource = _gateway.GetCourseEnrolments(_currentUser, selected.Code);
    }

    private void OnFacultyCourseSelected(object sender, SelectionChangedEventArgs e)
    {
        if (AllCourseFacultyGrid.SelectedItem is not CourseDisplayItem selected) return;
        SelectedFacultyHeading.Text = $"Teachers on {selected.Code} · Co-Teacher Assignment";
        SelectedCourseTeachersGrid.ItemsSource = _gateway.GetCourseTeachers(selected.Code);
    }

    private void OnCreateCourseClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(CourseCapacityBox.Text, out int capacity) ||
            !int.TryParse(CourseMinToRunBox.Text, out int minToRun))
        {
            ShowResult(OperationResult.Failure("Capacity and MinToRun must be whole numbers."));
            return;
        }

        OperationResult result = _gateway.CreateCourse(
            _currentUser,
            CourseCodeBox.Text,
            CourseTitleBox.Text,
            capacity,
            minToRun,
            CourseDepartmentCombo.SelectedItem as string ?? string.Empty,
            CourseLevelCombo.SelectedItem as string ?? string.Empty);

        ShowResult(result);

        if (result.IsSuccess)
        {
            CourseCodeBox.Clear();
            CourseTitleBox.Clear();
            CourseCapacityBox.Clear();
            CourseMinToRunBox.Clear();
            RefreshCourses();
        }
    }

    private void OnAssignCoTeacherClick(object sender, RoutedEventArgs e)
    {
        if (AssignCoTeacherCourseCombo.SelectedItem is not CourseDisplayItem course ||
            AssignCoTeacherCombo.SelectedItem is not TeacherDisplayItem teacher)
        {
            ShowResult(OperationResult.Failure("Select a course and a fellow teacher first."));
            return;
        }

        OperationResult result = _gateway.AssignCoTeacher(_currentUser, course.Code, teacher.Id);
        ShowResult(result);
        if (result.IsSuccess)
        {
            RefreshCourses();
            SelectedCourseTeachersGrid.ItemsSource = _gateway.GetCourseTeachers(course.Code);
        }
    }

    private void OnProfileSaved(OperationResult result)
    {
        ShowResult(result);
        RefreshCourses();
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

    private void OnSelectCoursesNav(object sender, RoutedEventArgs e) => SelectPage(0, "My Courses");
    private void OnSelectCreateNav(object sender, RoutedEventArgs e) => SelectPage(1, "Create Course");
    private void OnSelectEnrolmentsNav(object sender, RoutedEventArgs e) => SelectPage(2, "Enrolled Students");
    private void OnSelectFacultyNav(object sender, RoutedEventArgs e) => SelectPage(3, "Course Teachers");
    private void OnSelectProfileNav(object sender, RoutedEventArgs e) => SelectPage(4, "My Profile");

    private void OnLogoutClick(object sender, RoutedEventArgs e) => _onLogout();
}
