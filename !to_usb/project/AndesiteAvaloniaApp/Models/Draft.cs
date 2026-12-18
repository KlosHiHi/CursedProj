using System;
using System.Collections.Generic;

namespace AndesiteAvaloniaApp.Models;

public partial class Draft
{
    public string DraftId { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? CategoryId { get; set; }

    public string LastChangeTime { get; set; } = null!;

    public string CreationTime { get; set; } = null!;

    public int IsArchived { get; set; }

    public int IsDeleted { get; set; }

    public virtual Category? Category { get; set; }
}
