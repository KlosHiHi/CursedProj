using AndesiteAvaloniaApp.Models;
using AndesiteAvaloniaApp.ViewModels;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AndesiteAvaloniaApp.Options
{
    public static class CategoryExtension
    {
        extension(CategoryDto category)
        {
            public PresentCategory? ToDto()
                => category is null ? null : new()
                {
                    CategoryId = category.CategoryId,
                    Name = category.Name,
                    IconPath = $"avares://AndesiteAvaloniaApp/Assets/Icons/categories/{category.IconName}.svg",
                };
        }

        extension(IEnumerable<CategoryDto> categories)
        {
            public IEnumerable<PresentCategory?> ToDtos()
                => categories.Select(ToDto);
        }

        extension(Category category)
        {
            public PresentCategory? ToPresent()
                => category is null ? null : new()
                {
                    CategoryId = Guid.Parse(category.CategoryId),
                    Name = category.Name,
                    IconPath = $"avares://AndesiteAvaloniaApp/Assets/Icons/categories/{category.IconName}.svg",
                };
        }

        extension(IEnumerable<Category> categories)
        {
            public IEnumerable<PresentCategory?> ToPresents()
                => categories.Select(ToPresent);
        }
    }
}
