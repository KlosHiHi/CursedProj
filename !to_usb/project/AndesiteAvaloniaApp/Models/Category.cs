using System.Collections.Generic;

namespace AndesiteAvaloniaApp.Models;

public partial class Category
{
    public string CategoryId { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string IconName { get; set; } = null!;

    public virtual ICollection<Draft> Drafts { get; set; } = new List<Draft>();

    public virtual ICollection<Note> Notes { get; set; } = new List<Note>();
}
