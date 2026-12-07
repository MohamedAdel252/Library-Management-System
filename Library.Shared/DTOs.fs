namespace Library.Shared

open System

[<CLIMutable>]
type LoginRequestDto = {
    Email: string
    Password: string
}

[<CLIMutable>]
type LoginResponseDto = {
    Id: int
    Name: string
    Email: string
    Role: string
}

[<CLIMutable>]
type CreateUserDto = {
    Name: string
    Email: string
    Password: string
    Role: string
}

[<CLIMutable>]
type UserDto = {
    Id: int
    Name: string
    Email: string
    Role: string
}

[<CLIMutable>]
type CreateBookDto = {
    Title: string
    Author: string
    Genre: string
    IsFree: bool
    Price: decimal
}

[<CLIMutable>]
type UpdateBookDto = {
    Title: string
    Author: string
    Genre: string
    IsFree: bool
    Price: decimal
}

[<CLIMutable>]
type BookDto = {
    Id: int
    Title: string
    Author: string
    Genre: string
    IsFree: bool
    PriceValue: decimal
    Price: string
    Status: string
    Borrower: string
    BorrowerPhone: string
    BorrowDate: string
    DueDate: string
}

[<CLIMutable>]
type BorrowBookDto = {
    BookId: int
    CustomerName: string
    CustomerPhone: string
    AllowedDays: int
    PaymentMethod: string
}

[<CLIMutable>]
type UpdateBorrowingDto = {
    CustomerName: string
    CustomerPhone: string
    AllowedDays: int
}

[<CLIMutable>]
type CreateStripeCheckoutDto = {
    BookId: int
    CustomerName: string
    CustomerPhone: string
    AllowedDays: int
}

[<CLIMutable>]
type StripeCheckoutResponseDto = {
    SessionId: string
    CheckoutUrl: string
}

[<CLIMutable>]
type ConfirmStripeBorrowDto = {
    SessionId: string
    BookId: int
    CustomerName: string
    CustomerPhone: string
    AllowedDays: int
}

[<CLIMutable>]
type BorrowingDto = {
    Id: int
    BookId: int
    BookTitle: string
    CustomerName: string
    CustomerPhone: string
    BorrowDate: string
    AllowedDays: int
    DueDate: string
    ReturnDate: string
    AmountPaid: string
    PaymentMethod: string
    Status: string
}

module DtoMapper =

    let formatPricing (pricing: BookPricing) : string =
        match pricing with
        | Free -> "Free"
        | Paid price -> $"{price:F2} EGP"

    let toUserDto (user: User) : UserDto =
        {
            Id = user.Id
            Name = user.Name
            Email = user.Email
            Role = match user.Role with Admin -> "Admin" | Cashier -> "Cashier"
        }

    let toBookDto (book: Book) : BookDto =
        let isFree, priceVal =
            match book.Pricing with
            | Free -> true, 0m
            | Paid p -> false, p
        let priceText = formatPricing book.Pricing
        match book.Status with
        | Available ->
            {
                Id = book.Id
                Title = book.Title
                Author = book.Author
                Genre = book.Genre
                IsFree = isFree
                PriceValue = priceVal
                Price = priceText
                Status = "Available"
                Borrower = "—"
                BorrowerPhone = "—"
                BorrowDate = "—"
                DueDate = "—"
            }
        | Borrowed(name, phone, borrowDate, dueDate) ->
            {
                Id = book.Id
                Title = book.Title
                Author = book.Author
                Genre = book.Genre
                IsFree = isFree
                PriceValue = priceVal
                Price = priceText
                Status = "Borrowed"
                Borrower = name
                BorrowerPhone = phone
                BorrowDate = borrowDate.ToString("yyyy-MM-dd HH:mm")
                DueDate = dueDate.ToString("yyyy-MM-dd")
            }