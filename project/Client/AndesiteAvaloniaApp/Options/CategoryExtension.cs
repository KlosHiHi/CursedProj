using AndesiteAvaloniaApp.ViewModels;
using OxideClassLibrary.DTOs;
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
                    IconPath = $"avares://AndesiteAvaloniaApp/Assets/Icons/{category.IconName}.svg",
                };
        }

        extension(IEnumerable<CategoryDto> categories)
        {
            public IEnumerable<PresentCategory?> ToDtos()
                => categories.Select(ToDto);
        }
    }
}
