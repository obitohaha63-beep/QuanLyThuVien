namespace Library.Desktop.Services;

/// <summary>Creates one set of typed clients that share the authenticated desktop session.</summary>
public sealed class DesktopApiClients(LibraryApiClient session)
{
    public AuthApiClient Auth { get; } = new(session);
    public BookApiClient Books { get; } = new(session);
    public BorrowApiClient Borrowing { get; } = new(session);
    public CopyApiClient Copies { get; } = new(session);
    public FeeApiClient Fees { get; } = new(session);
    public FineApiClient Fines { get; } = new(session);
    public MetadataApiClient Metadata { get; } = new(session);
    public PolicyApiClient Policies { get; } = new(session);
    public ReaderApiClient Readers { get; } = new(session);
    public ReportApiClient Reports { get; } = new(session);
    public ReservationApiClient Reservations { get; } = new(session);
    public StaffApiClient Staff { get; } = new(session);
}
