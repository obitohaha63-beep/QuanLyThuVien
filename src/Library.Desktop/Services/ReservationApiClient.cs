using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed operations for the waiting reservation queue and pickup flow.</summary>
public sealed class ReservationApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Loads reservations for staff processing.</summary>
    public Task<List<ReservationDto>> GetReservationsAsync()
        => Api.GetAsync<List<ReservationDto>>("api/reservations");

    /// <summary>Places the next available copy on hold for a waiting reservation.</summary>
    public Task MarkReadyAsync(int reservationId)
        => Api.PostAsync($"api/reservations/{reservationId}/hold");

    /// <summary>Confirms pickup of the held copy and creates the loan.</summary>
    public Task PostAsync(int reservationId)
        => Api.PostAsync($"api/reservations/{reservationId}/confirm");

    /// <summary>Cancels a reservation at the staff member's request.</summary>
    public Task CancelForStaffAsync(int reservationId)
        => Api.PostAsync($"api/reservations/staff/{reservationId}/cancel");
}
