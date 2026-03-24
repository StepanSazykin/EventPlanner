// File: Models/ViewModels/CreateEventViewModel.cs
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventPlanner.Models.ViewModels;

public class CreateEventViewModel
{
    [Required(ErrorMessage = "Название обязательно")]
    [StringLength(100, ErrorMessage = "Максимум 100 символов")]
    [Display(Name = "Название")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [StringLength(4000)]
    public string? Description { get; set; }

    [Display(Name = "Цель")]
    [StringLength(255)]
    public string? Goal { get; set; }

    [Display(Name = "Категория")]
    public int? CategoryId { get; set; }

    [Display(Name = "Место проведения")]
    [StringLength(255)]
    public string? VenueName { get; set; }

    // Список категорий для выпадающего списка
    public List<SelectListItem> Categories { get; set; } = [];
}