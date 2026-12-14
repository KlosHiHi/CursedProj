namespace OxideClassLibrary.DTOs
{
    public class CategoryDto
    {
        public Guid CategoryId { get; set; }
        public string Name { get; set; } = null!;
        public string IconName { get; set; } = null!;
    }
    public class CategoryInsert
    {
        public string Name { get; set; } = null!;
        public string IconName { get; set; } = null!;
    }
}
