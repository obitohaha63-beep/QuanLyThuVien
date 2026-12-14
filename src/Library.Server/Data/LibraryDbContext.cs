using Library.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using BorrowRequestEntity = Library.Core.Domain.BorrowRequest;

namespace Library.Server.Data;
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public bool Active { get; set; } = true;
    public string Address { get; set; } = "";
    public string CardNumber { get; set; } = "";
    public DateOnly? CardExpiresOn { get; set; }
    public bool CardLocked { get; set; }
}
public class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Staff> StaffProfiles => Set<Staff>();
    public DbSet<BookCopy> Copies => Set<BookCopy>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<BookAuthor> BookAuthors => Set<BookAuthor>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanItem> LoanItems => Set<LoanItem>();
    public DbSet<PolicyVersion> PolicyVersions => Set<PolicyVersion>();
    public DbSet<ReaderFee> ReaderFees => Set<ReaderFee>();
    public DbSet<Fine> Fines => Set<Fine>();
    public DbSet<BorrowRequestEntity> BorrowRequests => Set<BorrowRequestEntity>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Review> Reviews => Set<Review>();

    /// <summary>Checks whether an email address is already registered before reader creation.</summary>
    public Task<bool> EmailExistsAsync(string email) => Users.AnyAsync(x => x.NormalizedEmail == email.ToUpperInvariant());

    /// <summary>Checks ISBN uniqueness with the exact one-parameter contract in the PRD.</summary>
    public Task<bool> IsbnExistsAsync(string isbn)
        => Books.AnyAsync(x => x.Isbn == isbn);

    /// <summary>Checks that a generated or user-entered barcode is unique.</summary>
    public Task<bool> BarcodeExistsAsync(string barcode) => Copies.AnyAsync(x => x.Code == barcode);

    /// <summary>Checks whether a reader has ever borrowed a particular book.</summary>
    public Task<bool> HasBorrowedBookAsync(string readerId, int bookId)
        => LoanItems.AnyAsync(x => x.Loan.ReaderId == readerId && x.BookCopy.BookId == bookId);

    /// <summary>Checks review eligibility using the reader profile GUID.</summary>
    public Task<bool> HasBorrowedBookAsync(Guid readerProfileId, int bookId)
        => LoanItems.AnyAsync(x => x.Loan.ReaderProfileId == readerProfileId && x.BookCopy.BookId == bookId);

    /// <summary>Checks whether the reader still owes any annual membership fee.</summary>
    public Task<bool> HasUnpaidFeeAsync(string readerId, int calendarYear)
        => ReaderFees.AnyAsync(x => x.ReaderId == readerId && !x.Paid
            && x.StartYear <= calendarYear && x.StartYear + x.Years > calendarYear);

    /// <summary>Checks the current membership-fee year by reader profile GUID.</summary>
    public Task<bool> HasUnpaidFeeAsync(Guid readerProfileId, int calendarYear)
        => ReaderFees.AnyAsync(x => x.ReaderProfileId == readerProfileId && !x.Paid
            && x.StartYear <= calendarYear && x.StartYear + x.Years > calendarYear);

    /// <summary>Checks annual fees for the current year using the profile-only signature in the PRD.</summary>
    public Task<bool> HasUnpaidFeeAsync(Guid readerProfileId)
        => HasUnpaidFeeAsync(readerProfileId, DateTime.UtcNow.Year);

    /// <summary>Checks whether the reader has an unpaid fine.</summary>
    public Task<bool> HasUnpaidFineAsync(string readerId)
        => Fines.AnyAsync(x => x.ReaderId == readerId && !x.Paid);

    /// <summary>Checks unpaid fines by reader profile GUID.</summary>
    public Task<bool> HasUnpaidFineAsync(Guid readerProfileId)
        => Fines.AnyAsync(x => x.ReaderProfileId == readerProfileId && !x.Paid);

    /// <summary>Gets the next available physical copy for a web borrow request.</summary>
    public Task<BookCopy?> GetAvailableCopyAsync(int bookId)
        => Copies.Include(x => x.Book).Where(x => x.BookId == bookId && x.Book.Active && x.Status == "AVAILABLE")
            .OrderBy(x => x.Code).FirstOrDefaultAsync();

    /// <summary>Loads the active loan item and its policy using the scanned copy barcode.</summary>
    public Task<LoanItem?> GetOpenLoanByBarcodeAsync(string barcode)
        => LoanItems.Include(x => x.BookCopy).Include(x => x.Loan).ThenInclude(x => x.PolicyVersion)
            .Include(x => x.Loan).ThenInclude(x => x.Items)
            .SingleOrDefaultAsync(x => x.BookCopy.Code == barcode && x.Status == "ON_LOAN");

    /// <summary>Searches and pages the catalog records used by the web and desktop book screens.</summary>
    public async Task<Page<BookDto>> SearchBooksAsync(string? q, int? category, int? author, bool available,
        int page, bool staff = false, int? publisher = null, int? yearFrom = null, int? yearTo = null, string? sort = null)
    {
        page = Math.Clamp(page, 1, 100000);
        var query = Books.AsNoTracking().Where(book => staff || book.Active);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(book => book.Title.Contains(q) || book.Isbn.Contains(q) || book.Authors.Any(x => x.Name.Contains(q)));
        if (category.HasValue) query = query.Where(book => book.CategoryId == category || book.Categories.Any(x => x.Id == category));
        if (author.HasValue) query = query.Where(book => book.Authors.Any(x => x.Id == author));
        if (publisher.HasValue) query = query.Where(book => book.PublisherId == publisher);
        if (yearFrom.HasValue) query = query.Where(book => book.Year >= yearFrom);
        if (yearTo.HasValue) query = query.Where(book => book.Year <= yearTo);
        if (available) query = query.Where(book => book.Copies.Any(x => x.Status == "AVAILABLE"));

        var total = await query.CountAsync();
        var ordered = sort switch
        {
            "year" => query.OrderByDescending(book => book.Year).ThenBy(book => book.Title),
            "popular" => query.OrderByDescending(book => LoanItems.Count(item => item.BookCopy.BookId == book.Id)).ThenBy(book => book.Title),
            _ => query.OrderBy(book => book.Title)
        };
        var items = await ordered.Skip((page - 1) * 6).Take(6).Select(book => new BookDto(
            book.Id, book.Title, book.Isbn, book.Year, book.Description, book.ImagePath,
            book.CategoryId, book.Category.Name, book.PublisherId, book.Publisher.Name,
            book.Authors.Select(x => x.Id).ToList(), string.Join(", ", book.Authors.Select(x => x.Name)),
            book.Active, book.Copies.Count, book.Copies.Count(copy => copy.Status == "AVAILABLE"))
            { PageCount = book.PageCount, Language = book.Language }).ToListAsync();
        return new(items, total, page, 6);
    }

    /// <summary>Queries the catalog from the filter model used in the Web sequence diagram.</summary>
    public async Task<PagedResult<BookListVm>> SearchBooksAsync(BookSearchVm filter)
    {
        var result = await SearchBooksAsync(filter.Q, filter.Category, filter.Author, filter.Available,
            filter.Page, staff: false, publisher: filter.Publisher, yearFrom: filter.YearFrom,
            yearTo: filter.YearTo, sort: filter.Sort);
        return new PagedResult<BookListVm>(result.Items.Select(book => new BookListVm(book)).ToList(),
            result.Total, result.PageNumber, result.Size);
    }

    /// <summary>Finds the library profile that belongs to an Identity account.</summary>
    public Task<Reader?> GetReaderProfileAsync(string accountId)
        => Readers.SingleOrDefaultAsync(x => x.AccountId == accountId);

    /// <summary>Finds the Identity account linked to a reader profile GUID.</summary>
    public Task<string?> GetReaderAccountIdAsync(Guid readerProfileId)
        => Readers.Where(x => x.Id == readerProfileId).Select(x => x.AccountId).SingleOrDefaultAsync();

    /// <summary>Finds the Identity account linked to a staff profile GUID.</summary>
    public Task<string?> GetStaffAccountIdAsync(Guid staffProfileId)
        => StaffProfiles.Where(x => x.Id == staffProfileId).Select(x => x.AccountId).SingleOrDefaultAsync();

    /// <summary>Starts a transaction at the DbContext boundary shown in the PRD diagram.</summary>
    public Task<IDbContextTransaction> BeginTransactionAsync()
        => Database.BeginTransactionAsync();

    /// <summary>Finds the staff profile that belongs to an Identity account.</summary>
    public Task<Staff?> GetStaffProfileAsync(string accountId)
        => StaffProfiles.SingleOrDefaultAsync(x => x.AccountId == accountId);

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.UseCollation("Vietnamese_100_CI_AI");
        b.Entity<Reader>().ToTable("Reader");
        b.Entity<Reader>().HasKey(x => x.Id);
        b.Entity<Reader>().Property(x => x.Id).HasColumnName("ReaderId");
        b.Entity<Reader>().HasIndex(x => x.AccountId).IsUnique();
        b.Entity<Reader>().HasIndex(x => x.CardCode).IsUnique();
        b.Entity<Reader>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Reader>().HasOne<ApplicationUser>().WithOne().HasForeignKey<Reader>(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Staff>().ToTable("Staff");
        b.Entity<Staff>().HasKey(x => x.Id);
        b.Entity<Staff>().Property(x => x.Id).HasColumnName("StaffId");
        b.Entity<Staff>().HasIndex(x => x.AccountId).IsUnique();
        b.Entity<Staff>().HasOne<ApplicationUser>().WithOne().HasForeignKey<Staff>(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Book>().HasIndex(x => x.Isbn).IsUnique();
        b.Entity<BookCopy>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Author>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Publisher>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Book>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        b.Entity<Book>().HasMany(x => x.Authors).WithMany(x => x.Books)
            .UsingEntity<BookAuthor>(
                right => right.HasOne(x => x.Author).WithMany(x => x.BookAuthors).HasForeignKey(x => x.AuthorId)
                    .HasConstraintName("FK_AuthorBook_Authors_AuthorsId"),
                left => left.HasOne(x => x.Book).WithMany(x => x.BookAuthors).HasForeignKey(x => x.BookId)
                    .HasConstraintName("FK_AuthorBook_Books_BooksId"),
                join =>
                {
                    join.ToTable("AuthorBook");
                    join.HasKey(x => new { x.AuthorId, x.BookId });
                    join.Property(x => x.AuthorId).HasColumnName("AuthorsId");
                    join.Property(x => x.BookId).HasColumnName("BooksId");
                });
        b.Entity<Book>().HasMany(x => x.Categories).WithMany().UsingEntity("BookCategories");
        b.Entity<ReaderFee>().HasIndex(x => new { x.ReaderId, x.StartYear, x.Years }).IsUnique();
        b.Entity<ReaderFee>().HasIndex(x => new { x.ReaderProfileId, x.StartYear, x.Years }).IsUnique();
        b.Entity<Review>().HasIndex(x => new { x.ReaderId, x.BookId }).IsUnique();
        b.Entity<Review>().HasIndex(x => new { x.ReaderProfileId, x.BookId }).IsUnique();
        b.Entity<BorrowRequestEntity>().ToTable("BorrowRequests");
        b.Entity<BorrowRequestEntity>().HasIndex(x => new { x.BookCopyId, x.Status }).HasFilter("[Status] = 'PENDING'").IsUnique();
        b.Entity<BorrowRequestEntity>().HasIndex(x => x.LoanId);
        b.Entity<Reservation>().HasIndex(x => new { x.ReaderId, x.BookId, x.Status });
        b.Entity<Loan>().Property(x => x.StaffId).HasMaxLength(450);
        b.Entity<Loan>().Property(x => x.ReaderId).HasColumnName("AccountId");
        b.Entity<Loan>().Property(x => x.StaffId).HasColumnName("StaffAccountId");
        b.Entity<Loan>().Property(x => x.ReaderProfileId).HasColumnName("ReaderId");
        b.Entity<Loan>().Property(x => x.StaffProfileId).HasColumnName("StaffId");
        b.Entity<Loan>().HasIndex(x => new { x.StaffId, x.RequestKey }).IsUnique();
        b.Entity<LoanItem>().HasIndex(x => x.BookCopyId).IsUnique().HasFilter("[Status] = 'ON_LOAN'");
        b.Entity<LoanItem>().ToTable(t => t.HasCheckConstraint("CK_LoanItem_Return", "([Status] = 'ON_LOAN' AND [ReturnedAt] IS NULL) OR ([Status] = 'RETURNED' AND [ReturnedAt] IS NOT NULL)"));
        b.Entity<BookCopy>().ToTable(t => t.HasCheckConstraint("CK_Copy_Status", "[Status] IN ('AVAILABLE','ON_LOAN','ON_HOLD','DAMAGED','LOST','INACTIVE')"));
        // Prevent duplicate fines of the same type for the same loan item
        b.Entity<Fine>().HasIndex(x => new { x.LoanItemId, x.Type }).IsUnique().HasFilter("[LoanItemId] IS NOT NULL");
        b.Entity<PolicyVersion>().ToTable("PolicyVersion");
        b.Entity<PolicyVersion>().Property(x => x.AnnualReaderFee).HasPrecision(18, 2);
        b.Entity<PolicyVersion>().Property(x => x.LateFinePerDay).HasPrecision(18, 2);
        b.Entity<PolicyVersion>().Property(x => x.DamagedFineRate).HasPrecision(18, 2);
        b.Entity<PolicyVersion>().Property(x => x.LostFineRate).HasPrecision(18, 2);
        b.Entity<ReaderFee>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<ReaderFee>().Property(x => x.ReaderId).HasColumnName("AccountId");
        b.Entity<ReaderFee>().Property(x => x.ReaderProfileId).HasColumnName("ReaderId");
        b.Entity<ReaderFee>().HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.PolicyVersionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Fine>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Fine>().Property(x => x.ReaderId).HasColumnName("AccountId");
        b.Entity<Fine>().Property(x => x.ReaderProfileId).HasColumnName("ReaderId");
        b.Entity<BorrowRequestEntity>().Property(x => x.ReaderId).HasColumnName("AccountId");
        b.Entity<BorrowRequestEntity>().Property(x => x.ReaderProfileId).HasColumnName("ReaderId");
        b.Entity<Reservation>().Property(x => x.ReaderId).HasColumnName("AccountId");
        b.Entity<Reservation>().Property(x => x.ReaderProfileId).HasColumnName("ReaderId");
        b.Entity<Review>().Property(x => x.ReaderId).HasColumnName("AccountId");
        b.Entity<Review>().Property(x => x.ReaderProfileId).HasColumnName("ReaderId");
        b.Entity<Loan>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Loan>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StaffId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Loan>().HasOne<Reader>().WithMany().HasForeignKey(x => x.ReaderProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Loan>().HasOne<Staff>().WithMany().HasForeignKey(x => x.StaffProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReaderFee>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReaderFee>().HasOne<Reader>().WithMany().HasForeignKey(x => x.ReaderProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Fine>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Fine>().HasOne<Reader>().WithMany().HasForeignKey(x => x.ReaderProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<BorrowRequestEntity>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<BorrowRequestEntity>().HasOne<Reader>().WithMany().HasForeignKey(x => x.ReaderProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<BorrowRequestEntity>().HasOne(x => x.Loan).WithMany().HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne<Reader>().WithMany().HasForeignKey(x => x.ReaderProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Review>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Review>().HasOne<Reader>().WithMany().HasForeignKey(x => x.ReaderProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Fine>().HasOne<LoanItem>().WithMany().HasForeignKey(x => x.LoanItemId).OnDelete(DeleteBehavior.Restrict);
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(x => x.GetForeignKeys())) fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
