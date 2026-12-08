namespace Library.Api.Services.Interfaces

open System.Threading.Tasks
open Library.Shared

type IBookService =
    abstract member GetBooksAsync: string option -> string option -> Task<BookDto list>
    abstract member GetBookByIdAsync: int -> Task<BookDto option>
    abstract member CreateBookAsync: CreateBookDto -> Task<Result<BookDto, string>>
    abstract member UpdateBookAsync: int -> UpdateBookDto -> Task<Result<BookDto, string>>
    abstract member DeleteBookAsync: int -> Task<Result<unit, string>>