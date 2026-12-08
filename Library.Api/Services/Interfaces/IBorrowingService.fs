namespace Library.Api.Services.Interfaces

open System.Threading.Tasks
open Library.Shared

type IBorrowingService =
    abstract member GetAllBorrowingsAsync: unit -> Task<BorrowingDto list>
    abstract member BorrowBookAsync: BorrowBookDto -> Task<Result<BookDto, string>>
    abstract member UpdateBorrowingAsync: int -> UpdateBorrowingDto -> Task<Result<BorrowingDto, string>>
    abstract member DeleteBorrowingAsync: int -> Task<Result<unit, string>>
    abstract member CreateStripeCheckoutAsync: CreateStripeCheckoutDto -> Task<Result<StripeCheckoutResponseDto, string>>
    abstract member ConfirmStripeBorrowAsync: ConfirmStripeBorrowDto -> Task<Result<BookDto, string>>
    abstract member ReturnBookAsync: int -> Task<Result<BookDto, string>>