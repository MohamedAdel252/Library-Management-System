namespace Library.Api.Controllers

open System
open Microsoft.AspNetCore.Mvc
open Library.Shared
open Library.Api.Services.Interfaces

[<ApiController>]
[<Route("api/[controller]")>]
type BooksController(bookService: IBookService) =
    inherit ControllerBase()

    member private this.IsAdmin() =
        match this.Request.Headers.TryGetValue("X-User-Role") with
        | true, v -> v.ToString().Equals("Admin", StringComparison.OrdinalIgnoreCase)
        | _ -> false

    [<HttpGet>]
    member this.GetAll([<FromQuery>] search: string, [<FromQuery>] genre: string) =
        task {
            let searchOpt = if String.IsNullOrWhiteSpace(search) then None else Some search
            let genreOpt = if String.IsNullOrWhiteSpace(genre) then None else Some genre
            let! books = bookService.GetBooksAsync searchOpt genreOpt
            return this.Ok(books) :> IActionResult
        }

    [<HttpGet("{id:int}")>]
    member this.GetById(id: int) =
        task {
            let! bookOpt = bookService.GetBookByIdAsync(id)
            match bookOpt with
            | Some book -> return this.Ok(book) :> IActionResult
            | None -> return this.NotFound({| message = $"Book #{id} not found." |}) :> IActionResult
        }

    [<HttpPost>]
    member this.Create([<FromBody>] dto: CreateBookDto) =
        task {
            if not (this.IsAdmin()) then
                return this.StatusCode(403, {| message = "Admin role required to add books." |}) :> IActionResult
            else
                let! res = bookService.CreateBookAsync(dto)
                match res with
                | Ok created -> return this.CreatedAtAction("GetById", {| id = created.Id |}, created) :> IActionResult
                | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpPut("{id:int}")>]
    member this.Update(id: int, [<FromBody>] dto: UpdateBookDto) =
        task {
            if not (this.IsAdmin()) then
                return this.StatusCode(403, {| message = "Admin role required to edit books." |}) :> IActionResult
            else
                let! res = bookService.UpdateBookAsync id dto
                match res with
                | Ok updated -> return this.Ok(updated) :> IActionResult
                | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpDelete("{id:int}")>]
    member this.Delete(id: int) =
        task {
            if not (this.IsAdmin()) then
                return this.StatusCode(403, {| message = "Admin role required to delete books." |}) :> IActionResult
            else
                let! res = bookService.DeleteBookAsync(id)
                match res with
                | Ok () -> return this.NoContent() :> IActionResult
                | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }