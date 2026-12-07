namespace Library.Api.Data

open Microsoft.EntityFrameworkCore

type LibraryDbContext(options: DbContextOptions<LibraryDbContext>) =
    inherit DbContext(options)

    [<DefaultValue>]
    val mutable users: DbSet<UserEntity>
    member this.Users with get() = this.users and set v = this.users <- v

    [<DefaultValue>]
    val mutable books: DbSet<BookEntity>
    member this.Books with get() = this.books and set v = this.books <- v

    [<DefaultValue>]
    val mutable borrowings: DbSet<BorrowingEntity>
    member this.Borrowings with get() = this.borrowings and set v = this.borrowings <- v

    override _.OnModelCreating(modelBuilder: ModelBuilder) =
        modelBuilder.Entity<BookEntity>().Property(fun b -> b.Price).HasColumnType("decimal(18,2)") |> ignore
        modelBuilder.Entity<BorrowingEntity>().Property(fun b -> b.AmountPaid).HasColumnType("decimal(18,2)") |> ignore