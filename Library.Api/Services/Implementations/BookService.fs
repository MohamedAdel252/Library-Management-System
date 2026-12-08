namespace Library.Api.Services.Implementations
 
open System
open System.Threading.Tasks
open Library.Shared
open Library.Api.FileHandling
open Library.Api.Repositories.Interfaces
open Library.Api.Services.Interfaces
 
type BookService(bookRepo: IBookRepository, logger: IFileLogger) =
 
    let validate (title: string) (author: string) (genre: string) (isFree: bool) (price: decimal) : Result<unit, string> =
        if String.IsNullOrWhiteSpace title then Error "Title is required."
        elif String.IsNullOrWhiteSpace author then Error "Author is required."
        elif String.IsNullOrWhiteSpace genre then Error "Genre is required."
        elif (not isFree) && price <= 0m then Error "Price must be greater than zero for paid books."
        else Ok ()
 
    let toPricing (isFree: bool) (price: decimal) : BookPricing =
        if isFree then Free else Paid price
 
    interface IBookService with
 
        member _.GetBooksAsync (search: string option) (genre: string option) =
            task {
                let! books = bookRepo.GetAllAsync()
 
                let filtered =
                    books
                    |> List.filter (fun b ->
                        match search with
                        | Some s ->
                            b.Title.Contains(s, StringComparison.OrdinalIgnoreCase)
                            || b.Author.Contains(s, StringComparison.OrdinalIgnoreCase)
                        | None -> true)
                    |> List.filter (fun b ->
                        match genre with
                        | Some g -> String.Equals(b.Genre, g, StringComparison.OrdinalIgnoreCase)
                        | None -> true)
 
                return filtered |> List.map DtoMapper.toBookDto
            }
 
        member _.GetBookByIdAsync (bookId: int) =
            task {
                let! bookOpt = bookRepo.GetByIdAsync bookId
                return bookOpt |> Option.map DtoMapper.toBookDto
            }
 
        member _.CreateBookAsync (dto: CreateBookDto) =
            task {
                match validate dto.Title dto.Author dto.Genre dto.IsFree dto.Price with
                | Error e ->
                    logger.Log("WARN", "ADD_BOOK_FAILED", e)
                    return Error e
                | Ok () ->
                    let book : Book =
                        {
                            Id = 0
                            Title = dto.Title.Trim()
                            Author = dto.Author.Trim()
                            Genre = dto.Genre.Trim()
                            Pricing = toPricing dto.IsFree dto.Price
                            Status = Available
                        }
                    let! saved = bookRepo.AddAsync book
                    logger.Log("INFO", "ADD_BOOK", $"Book #{saved.Id} '{saved.Title}' by {saved.Author} added")
                    return Ok (DtoMapper.toBookDto saved)
            }
 
        member _.UpdateBookAsync (bookId: int) (dto: UpdateBookDto) =
            task {
                let! existing = bookRepo.GetByIdAsync bookId
                match existing with
                | None -> return Error $"Book #{bookId} not found."
                | Some book ->
                    match validate dto.Title dto.Author dto.Genre dto.IsFree dto.Price with
                    | Error e ->
                        logger.Log("WARN", "UPDATE_BOOK_FAILED", $"Book #{bookId}: {e}")
                        return Error e
                    | Ok () ->
                        let updated =
                            { book with
                                Title = dto.Title.Trim()
                                Author = dto.Author.Trim()
                                Genre = dto.Genre.Trim()
                                Pricing = toPricing dto.IsFree dto.Price }
                        do! bookRepo.UpdateAsync updated
                        logger.Log("INFO", "UPDATE_BOOK", $"Book #{bookId} '{updated.Title}' updated")
                        return Ok (DtoMapper.toBookDto updated)
            }
 
        member _.DeleteBookAsync (bookId: int) =
            task {
                let! existing = bookRepo.GetByIdAsync bookId
                match existing with
                | None -> return Error $"Book #{bookId} not found."
                | Some book ->
                    match book.Status with
                    | Borrowed _ ->
                        logger.Log("WARN", "DELETE_BOOK_FAILED", $"Book #{bookId} is currently borrowed")
                        return Error $"Book '{book.Title}' is currently borrowed and cannot be deleted."
                    | Available ->
                        do! bookRepo.DeleteAsync bookId
                        logger.Log("INFO", "DELETE_BOOK", $"Book #{bookId} '{book.Title}' deleted")
                        return Ok ()
            }
 