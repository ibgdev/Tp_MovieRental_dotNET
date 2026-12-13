namespace ASPCoreFirstApp.Models.ViewModels;

public class RentalHistoryItemVm
{
    public int RentalId { get; init; }
    public string MovieTitle { get; init; } = string.Empty;
    public DateTime RentedAt { get; init; }
}
