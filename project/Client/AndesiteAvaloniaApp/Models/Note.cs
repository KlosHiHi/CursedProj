namespace AndesiteAvaloniaApp.Models;

public partial class Note
{
    public string NoteId { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Content { get; set; } = null!;

    public string? CategoryId { get; set; }

    public int IsCommented { get; set; }

    public string CreationTime { get; set; } = null!;

    public string LastChangeTime { get; set; } = null!;

    public int IsArchived { get; set; }

    public int IsDeleted { get; set; }

    public virtual Category? Category { get; set; }
}
