// File: Models/ViewModels/ProfileViewModel.cs
using System.ComponentModel.DataAnnotations;

namespace EventPlanner.Models.ViewModels;

public class ProfileViewModel
{
    public string Login { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RegistrationDate { get; set; } = string.Empty;
    public string? LastLoginDate { get; set; }
    public bool IsPublic { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Введите текущий пароль")]
    [DataType(DataType.Password)]
    [Display(Name = "Текущий пароль")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите новый пароль")]
    [StringLength(100, MinimumLength = 6,
        ErrorMessage = "Минимум 6 символов")]
    [DataType(DataType.Password)]
    [Display(Name = "Новый пароль")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Повторите новый пароль")]
    [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    [Display(Name = "Повторите пароль")]
    public string ConfirmPassword { get; set; } = string.Empty;
}