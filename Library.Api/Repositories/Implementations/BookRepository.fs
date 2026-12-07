namespace Library.Api.Repositories.Implementations

open System
open System.Linq
open Microsoft.EntityFrameworkCore
open Library.Shared
open Library.Api.Data
open Library.Api.Repositories.Interfaces

type BookRepository(db: LibraryDbContext) =

    let toDomain (e: BookEntity) : Book =
        let status =
            if e.Status = "Borrowed" && e.CurrentBorrowDate.HasValue && e.CurrentDueDate.HasValue then
                Borrowed(e.CurrentBorrowerName, e.CurrentBorrowerPhone, e.CurrentBorrowDate.Value, e.CurrentDueDate.Value)
            else
                Available
        let pricing =
            if e.IsFree || e.Price <= 0m then Free
            else Paid e.Price
        {
            Id = e.Id
            Title = e.Title
            Author = e.Author
            Genre = e.Genre
            Pricing = pricing
            Status = status
        }

    let toEntity (b: Book) : BookEntity =
        let isFree, price =
            match b.Pricing with
            | Free -> true, 0m
            | Paid p -> false, p
        match b.Status with
        | Available ->
            {
                Id = b.Id
                Title = b.Title
                Author = b.Author
                Genre = b.Genre
                IsFree = isFree
                Price = price
                Status = "Available"
                CurrentBorrowerName = ""
                CurrentBorrowerPhone = ""
                CurrentBorrowDate = Nullable()
                CurrentDueDate = Nullable()
            }
        | Borrowed(name, phone, borrowDt, dueDt) ->
            {
                Id = b.Id
                Title = b.Title
                Author = b.Author
                Genre = b.Genre
                IsFree = isFree
                Price = price
                Status = "Borrowed"
                CurrentBorrowerName = name
                CurrentBorrowerPhone = phone
                CurrentBorrowDate = Nullable(borrowDt)
                CurrentDueDate = Nullable(dueDt)
            }

    interface IBookRepository with
        member _.GetAllAsync() =
            task {
                let! entities = db.Books.AsNoTracking().OrderBy(fun b -> b.Id).ToListAsync()
                return entities |> Seq.map toDomain |> Seq.toList
            }

        member _.GetByIdAsync(id: int) =
            task {
                let! entity = db.Books.AsNoTracking().FirstOrDefaultAsync(fun b -> b.Id = id)
                if obj.ReferenceEquals(entity, null) then return None
                else return Some (toDomain entity)
            }

        member _.AddAsync(book: Book) =
            task {
                let entity = toEntity { book with Id = 0 }
                db.Books.Add(entity) |> ignore
                let! _ = db.SaveChangesAsync()
                return toDomain entity
            }

        member _.UpdateAsync(book: Book) =
            task {
                let! existing = db.Books.FirstOrDefaultAsync(fun b -> b.Id = book.Id)
                if not (obj.ReferenceEquals(existing, null)) then
                    let updated = toEntity book
                    db.Entry(existing).CurrentValues.SetValues(updated)
                    let! _ = db.SaveChangesAsync()
                    ()
            }

        member _.DeleteAsync(id: int) =
            task {
                let! pastBorrowings = db.Borrowings.Where(fun br -> br.BookId = id).ToListAsync()
                if pastBorrowings.Count > 0 then
                    db.Borrowings.RemoveRange(pastBorrowings)
                let! existing = db.Books.FirstOrDefaultAsync(fun b -> b.Id = id)
                if not (obj.ReferenceEquals(existing, null)) then
                    db.Books.Remove(existing) |> ignore
                let! _ = db.SaveChangesAsync()
                ()
            }