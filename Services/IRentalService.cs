using ASPCoreFirstApp.Models.ViewModels;

namespace ASPCoreFirstApp.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(
        int movieId,
        int customerId);
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
}

public sealed record RentalResult(bool Succeeded, string? ErrorMessage = null);
