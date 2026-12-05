namespace ASPCoreFirstApp.Models.ViewModels;

public class CustomerListItemViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string MembershipTypeName { get; init; } = string.Empty;
    public int DiscountPercent { get; init; }
}
