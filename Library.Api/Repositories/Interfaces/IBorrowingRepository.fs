namespace Library.Api.Repositories.Interfaces

open System
open System.Threading.Tasks
open Library.Shared

type IBorrowingRepository =
    abstract member GetAllAsync: unit -> Task<Borrowing list>
    abstract member GetByIdAsync: int -> Task<Borrowing option>
    abstract member AddBorrowingAsync: Borrowing -> Task<Borrowing>
    abstract member UpdateBorrowingAsync: Borrowing -> Task<unit>
    abstract member DeleteBorrowingAsync: int -> Task<unit>
    abstract member CloseActiveBorrowingAsync: int -> DateTime -> Task<unit>