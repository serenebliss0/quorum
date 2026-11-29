using System.Windows;
using System.Windows.Controls;
using Quorum.Data.Models;
using Quorum.Logic.Services;
using Quorum.UI.Services;

namespace Quorum.UI.Views;

public partial class StudentView : UserControl, IResponsiveView
{
    private readonly IQuorumGateway _gateway;
    private readonly User _currentUser;
    private readonly Action _onLogout;
    private readonly List<NavItemEntry> _navItems;
    private bool _isWindowCompact;
    private bool _isUserCollapsed;

    public StudentView(IQuorumGateway gateway, User currentUser, Action onLogout)
    {
        InitializeComponent();
        _gateway = gateway;
        _currentUser = currentUser;
        _onLogout = onLogout;

        _navItems =
        [
            new NavItemEntry(BrowseNavBtn, BrowseIndicator, BrowseIcon, BrowseNavLabel, BrowsePage),
            new NavItemEntry(MyCoursesNavBtn, MyCoursesIndicator, MyCoursesIcon, MyCoursesNavLabel, MyCoursesPage),
            new NavItemEntry(ProfileNavBtn, ProfileIndicator, ProfileIcon, ProfileNavLabel, ProfilePage)
        ];

        ProfilePage.Bind(_gateway, _currentUser, OnProfileSaved);
        RefreshWorkspace();
        SelectPage(0, "Browse Courses");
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
            LogoutLabel,
            CreditSummaryCard);
    }

    private void RefreshWorkspace()
    {
        List<CourseDisplayItem> available = _gateway.BrowseCourses();
        if (EligibleOnlyCheckBox.IsChecked == true && _currentUser is Student eligStudent)
        {
            available = available.Where(c =>
                (c.Department == "All Departments" || c.Department.Equals(eligStudent.Department, StringComparison.OrdinalIgnoreCase)) &&
                (c.Level == "All Levels" || c.Level.Equals(eligStudent.Level, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
        List<RegistrationDisplayItem> mine = _gateway.GetStudentRegistrations(_currentUser.Id);
        AcademicPolicy policy = _gateway.GetPolicy();

        AvailableCoursesGrid.ItemsSource = available;
        MyCoursesGrid.ItemsSource = mine;

        int totalCredits = mine.Sum(r => r.Credits);
        string creditText = $"{totalCredits} / {policy.MaxCredits} Credits";
        CreditTotalText.Text = creditText;
        HeaderCreditPill.Text = creditText;

        if (_currentUser is Student student)
        {
            string dept = string.IsNullOrWhiteSpace(student.Department) ? "No department set" : student.Department;
            string level = string.IsNullOrWhiteSpace(student.Level) ? "Level unset" : student.Level;
            StudentIdentityText.Text = $"{student.FullName} · Matric: {student.MatricNumber} · {dept} · {level}";
        }
        else
        {
            StudentIdentityText.Text = _currentUser.FullName;
        }

        if (_gateway.IsBelowMinCredits(_currentUser.Id))
        {
            MinCreditsWarningText.Text = $"Credit load ({totalCredits}) is below configured MinCredits ({policy.MinCredits}).";
            MinCreditsWarningBanner.Visibility = Visibility.Visible;
        }
        else
        {
            MinCreditsWarningBanner.Visibility = Visibility.Collapsed;
        }
    }

    private void OnProfileSaved(OperationResult result)
    {
        ShowResult(result);
        RefreshWorkspace();
    }

    private void ShowResult(OperationResult result)
    {
        StatusBannerText.Text = result.Message;
        StatusBanner.Visibility = Visibility.Visible;
    }

    private void OnRegisterClick(object sender, RoutedEventArgs e)
    {
        if (AvailableCoursesGrid.SelectedItem is not CourseDisplayItem selected)
        {
            ShowResult(OperationResult.Failure("Select a course to register."));
            return;
        }

        OperationResult result = _gateway.Register(_currentUser.Id, selected.Code);
        ShowResult(result);
        RefreshWorkspace();
    }

    private void OnDropClick(object sender, RoutedEventArgs e)
    {
        if (MyCoursesGrid.SelectedItem is not RegistrationDisplayItem selected)
        {
            ShowResult(OperationResult.Failure("Select a registered course to drop."));
            return;
        }

        OperationResult result = _gateway.Drop(_currentUser.Id, selected.CourseCode);
        ShowResult(result);
        RefreshWorkspace();
    }

    private void SelectPage(int index, string title)
    {
        PageHeadingText.Text = title;
        NavRailHelper.SelectPage(this, index, _navItems, WorkspaceScroll);
    }

    private void OnFilterChanged(object sender, RoutedEventArgs e) => RefreshWorkspace();

    private void OnSelectBrowseNav(object sender, RoutedEventArgs e) => SelectPage(0, "Browse Courses");
    private void OnSelectMyCoursesNav(object sender, RoutedEventArgs e) => SelectPage(1, "My Courses");
    private void OnSelectProfileNav(object sender, RoutedEventArgs e) => SelectPage(2, "My Profile");

    private void OnLogoutClick(object sender, RoutedEventArgs e) => _onLogout();
}
