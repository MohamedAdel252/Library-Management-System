namespace Library.Api.Repositories.Interfaces

open System.Threading.Tasks
open Library.Shared

type IBookRepository =
    abstract member GetAllAsync: unit -> Task<Book list>
    abstract member GetByIdAsync: int -> Task<Book option>
    abstract member AddAsync: Book -> Task<Book>
    abstract member UpdateAsync: Book -> Task<unit>
    abstract member DeleteAsync: int -> Task<unit>