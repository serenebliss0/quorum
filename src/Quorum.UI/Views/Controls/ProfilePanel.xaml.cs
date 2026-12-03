using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Quorum.Data.Models;
using Quorum.Logic.Services;
using Quorum.UI.Services;

namespace Quorum.UI.Views.Controls;

public partial class ProfilePanel : UserControl
{
    private IQuorumGateway? _gateway;
    private User? _user;
    private Action<OperationResult>? _onSaved;
    private string _pendingPhotoPath = string.Empty;

    public ProfilePanel()
    {
        InitializeComponent();
    }

    public void Bind(IQuorumGateway gateway, User user, Action<OperationResult> onSaved)
    {
        _gateway = gateway;
        _user = user;
        _onSaved = onSaved;
        _pendingPhotoPath = user.ProfilePhotoPath;

        FullNameBox.Text = user.FullName;
        UsernameBox.Text = user.Username;
        EmailBox.Text = user.Email;

        DepartmentCombo.ItemsSource = _gateway.GetConfiguredDepartments();
        DepartmentCombo.SelectedItem = DepartmentCombo.Items.Cast<string>()
            .FirstOrDefault(d => d.Equals(user.Department, StringComparison.OrdinalIgnoreCase))
            ?? DepartmentCombo.Items.Cast<string>().FirstOrDefault();

        if (user is Student student)
        {
            StudentDetailsGrid.Visibility = Visibility.Visible;
            MatricNumberBox.Text = student.MatricNumber;
            LevelCombo.ItemsSource = _gateway.GetConfiguredLevels();
            LevelCombo.SelectedItem = LevelCombo.Items.Cast<string>()
                .FirstOrDefault(l => l.Equals(student.Level, StringComparison.OrdinalIgnoreCase))
                ?? LevelCombo.Items.Cast<string>().FirstOrDefault();
        }
        else
        {
            StudentDetailsGrid.Visibility = Visibility.Collapsed;
        }

        RefreshAvatarAndHeader();
    }

    private void RefreshAvatarAndHeader()
    {
        if (_user is null) return;

        string name = string.IsNullOrWhiteSpace(FullNameBox.Text) ? _user.FullName : FullNameBox.Text.Trim();
        HeaderNameText.Text = name;

        string roleText = _user is Student student && !string.IsNullOrWhiteSpace(student.MatricNumber)
            ? $"@{_user.Username} · Student · {student.MatricNumber}"
            : $"@{_user.Username} · {_user.Role}";
        HeaderSubtitleText.Text = roleText;

        AvatarInitialsText.Text = GetInitials(name);

        if (!string.IsNullOrWhiteSpace(_pendingPhotoPath) && File.Exists(_pendingPhotoPath))
        {
            try
            {
                BitmapImage bitmap = new();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(_pendingPhotoPath, UriKind.Absolute);
                bitmap.EndInit();

                AvatarImageBrush.ImageSource = bitmap;
                AvatarPhotoEllipse.Visibility = Visibility.Visible;
                AvatarInitialsText.Visibility = Visibility.Collapsed;
                RemovePhotoBtn.Visibility = Visibility.Visible;
                return;
            }
            catch
            {
                // Fall back to initials if image cannot be decoded.
            }
        }

        AvatarImageBrush.ImageSource = null;
        AvatarPhotoEllipse.Visibility = Visibility.Collapsed;
        AvatarInitialsText.Visibility = Visibility.Visible;
        RemovePhotoBtn.Visibility = Visibility.Collapsed;
    }

    private static string GetInitials(string fullName)
    {
        string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "Q";
        if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
        return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
    }

    private void OnChoosePhotoClick(object sender, RoutedEventArgs e)
    {
        if (_gateway is null || _user is null) return;

        OpenFileDialog dialog = new()
        {
            Title = "Choose Profile Photo",
            Filter = "Image Files (*.png;*.jpg;*.jpeg;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.bmp"
        };

        if (dialog.ShowDialog() == true)
        {
            string savedPath = _gateway.SaveProfilePhoto(_user.Id, dialog.FileName);
            if (!string.IsNullOrWhiteSpace(savedPath))
            {
                _pendingPhotoPath = savedPath;
                RefreshAvatarAndHeader();
            }
        }
    }

    private void OnRemovePhotoClick(object sender, RoutedEventArgs e)
    {
        _pendingPhotoPath = string.Empty;
        RefreshAvatarAndHeader();
    }

    private void OnSaveProfileClick(object sender, RoutedEventArgs e)
    {
        if (_gateway is null || _user is null) return;

        OperationResult result = _gateway.UpdateUserProfile(
            _user,
            FullNameBox.Text,
            EmailBox.Text,
            DepartmentCombo.SelectedItem as string ?? string.Empty,
            _user is Student ? MatricNumberBox.Text : null,
            _user is Student ? LevelCombo.SelectedItem as string : null,
            _pendingPhotoPath);

        RefreshAvatarAndHeader();
        _onSaved?.Invoke(result);
    }
}
