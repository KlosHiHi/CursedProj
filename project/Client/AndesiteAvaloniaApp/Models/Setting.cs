namespace AndesiteAvaloniaApp.Models;

public partial class Setting
{
    public int Id { get; set; }

    public string? Token { get; set; }

    public string? LocaldbName { get; set; }

    public int? ColorTheme { get; set; }
}
