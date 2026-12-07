namespace Library.Shared

open System

type BookPricing =
    | Free
    | Paid of price: decimal

type BookStatus =
    | Available
    | Borrowed of customerName: string * customerPhone: string * borrowDate: DateTime * dueDate: DateTime

type PaymentMethod =
    | FreePayment
    | Cash
    | Stripe

type Book = {
    Id: int
    Title: string
    Author: string
    Genre: string
    Pricing: BookPricing
    Status: BookStatus
}

type Borrowing = {
    Id: int
    BookId: int
    CustomerName: string
    CustomerPhone: string
    BorrowDate: DateTime
    AllowedDays: int
    DueDate: DateTime
    ReturnDate: DateTime option
    AmountPaid: decimal
    PaymentMethod: PaymentMethod
    StripeSessionId: string option
}

type UserRole =
    | Admin
    | Cashier

type User = {
    Id: int
    Name: string
    Email: string
    Role: UserRole
}