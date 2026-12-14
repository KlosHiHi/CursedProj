namespace OxideClassLibrary.DTOs
{
    public class UserDto()
    {
        public Guid UserId { get; set; }
        public string Login { get; set; } = null!;
        public DateTime CreateTime { get; set; }
        public string? Email { get; set; }
        public bool IsVerify { get; set; }
        public int NotesCount { get; set; }
        public List<CategoryDto> UserCategories { get; set; } = [];
    }
}
