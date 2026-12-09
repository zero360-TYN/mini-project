namespace mini_project.ViewModels;

/// <summary>One selectable filter tab on the delivery dashboard.</summary>
public class OrderFilterOptionVM
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public int Count { get; set; }

    public bool IsSelected { get; set; }
}
