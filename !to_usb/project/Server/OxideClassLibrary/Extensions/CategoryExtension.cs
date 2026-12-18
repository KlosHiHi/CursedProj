using OxideClassLibrary.DTOs;
using OxideClassLibrary.Models;

namespace OxideClassLibrary.Extensions
{
    public static class CategoryExtension
    {
        extension(Category category)
        {
            public CategoryDto? ToDto()
                => category is null ? null : new()
                {
                    CategoryId = category.CategoryId,
                    IconName = category.IconName,
                    Name = category.Name,
                };
        }

        extension(IEnumerable<Category> categories)
        {
            public IEnumerable<CategoryDto?> ToDtos()
                => categories.Select(ToDto);
        }
    }
}
