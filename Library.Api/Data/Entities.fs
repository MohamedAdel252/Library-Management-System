namespace Library.Api.Data

open System
open System.ComponentModel.DataAnnotations

[<CLIMutable>]
type UserEntity = {
    [<Key>]
    Id: int
    Name: string
    Email: string
    Password: string
    Role: string
}

[<CLIMutable>]
type BookEntity = {
    [<Key>]
    Id: int
    Title: string
    Author: string
    Genre: string
    IsFree: bool
    Price: decimal
    Status: string
    CurrentBorrowerName: string
    CurrentBorrowerPhone: string
    CurrentBorrowDate: Nullable<DateTime>
    CurrentDueDate: Nullable<DateTime>
}

[<CLIMutable>]
type BorrowingEntity = {
    [<Key>]
    Id: int
    BookId: int
    CustomerName: string
    CustomerPhone: string
    BorrowDate: DateTime
    AllowedDays: int
    DueDate: DateTime
    ReturnDate: Nullable<DateTime>
    AmountPaid: decimal
    PaymentMethod: string
    StripeSessionId: string
}