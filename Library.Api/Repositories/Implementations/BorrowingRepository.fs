namespace Library.Api.Repositories.Implementations

open System
open System.Linq
open Microsoft.EntityFrameworkCore
open Library.Shared
open Library.Api.Data
open Library.Api.Repositories.Interfaces

type BorrowingRepository(db: LibraryDbContext) =

    let parsePaymentMethod (pm: string) =
        match pm with
        | "Cash" -> Cash
        | "Stripe" -> Stripe
        | _ -> FreePayment

    let formatPaymentMethod (pm: PaymentMethod) =
        match pm with
        | FreePayment -> "Free"
        | Cash -> "Cash"
        | Stripe -> "Stripe"

    let toDomain (e: BorrowingEntity) : Borrowing =
        {
            Id = e.Id
            BookId = e.BookId
            CustomerName = e.CustomerName
            CustomerPhone = e.CustomerPhone
            BorrowDate = e.BorrowDate
            AllowedDays = e.AllowedDays
            DueDate = e.DueDate
            ReturnDate = if e.ReturnDate.HasValue then Some e.ReturnDate.Value else None
            AmountPaid = e.AmountPaid
            PaymentMethod = parsePaymentMethod e.PaymentMethod
            StripeSessionId = if String.IsNullOrWhiteSpace(e.StripeSessionId) then None else Some e.StripeSessionId
        }

    interface IBorrowingRepository with
        member _.GetAllAsync() =
            task {
                let! list = db.Borrowings.AsNoTracking().OrderByDescending(fun b -> b.BorrowDate).ToListAsync()
                return list |> Seq.map toDomain |> Seq.toList
            }

        member _.GetByIdAsync(id: int) =
            task {
                let! entity = db.Borrowings.AsNoTracking().FirstOrDefaultAsync(fun b -> b.Id = id)
                if obj.ReferenceEquals(entity, null) then return None
                else return Some (toDomain entity)
            }

        member _.AddBorrowingAsync(br: Borrowing) =
            task {
                let entity : BorrowingEntity = {
                    Id = 0
                    BookId = br.BookId
                    CustomerName = br.CustomerName
                    CustomerPhone = br.CustomerPhone
                    BorrowDate = br.BorrowDate
                    AllowedDays = br.AllowedDays
                    DueDate = br.DueDate
                    ReturnDate = match br.ReturnDate with Some dt -> Nullable(dt) | None -> Nullable()
                    AmountPaid = br.AmountPaid
                    PaymentMethod = formatPaymentMethod br.PaymentMethod
                    StripeSessionId = br.StripeSessionId |> Option.defaultValue ""
                }
                db.Borrowings.Add(entity) |> ignore
                let! _ = db.SaveChangesAsync()
                return toDomain entity
            }

        member _.UpdateBorrowingAsync(br: Borrowing) =
            task {
                let! existing = db.Borrowings.FirstOrDefaultAsync(fun b -> b.Id = br.Id)
                if not (obj.ReferenceEquals(existing, null)) then
                    let updated : BorrowingEntity = {
                        existing with
                            CustomerName = br.CustomerName
                            CustomerPhone = br.CustomerPhone
                            AllowedDays = br.AllowedDays
                            DueDate = br.DueDate
                    }
                    db.Entry(existing).CurrentValues.SetValues(updated)
                    let! _ = db.SaveChangesAsync()
                    ()
            }

        member _.DeleteBorrowingAsync(id: int) =
            task {
                let! existing = db.Borrowings.FirstOrDefaultAsync(fun b -> b.Id = id)
                if not (obj.ReferenceEquals(existing, null)) then
                    db.Borrowings.Remove(existing) |> ignore
                    let! _ = db.SaveChangesAsync()
                    ()
            }

        member _.CloseActiveBorrowingAsync (bookId: int) (returnDate: DateTime) =
            task {
                let! active =
                    db.Borrowings
                        .Where(fun b -> b.BookId = bookId && not b.ReturnDate.HasValue)
                        .OrderByDescending(fun b -> b.BorrowDate)
                        .FirstOrDefaultAsync()
                if not (obj.ReferenceEquals(active, null)) then
                    let updated = { active with ReturnDate = Nullable(returnDate) }
                    db.Entry(active).CurrentValues.SetValues(updated)
                    let! _ = db.SaveChangesAsync()
                    ()
            }