namespace Library.Api.Controllers

open System
open Microsoft.AspNetCore.Mvc
open Library.Shared
open Library.Api.Services.Interfaces

[<ApiController>]
[<Route("api/[controller]")>]
type BorrowingsController(borrowingService: IBorrowingService) =
    inherit ControllerBase()

    member private this.IsAdmin() =
        match this.Request.Headers.TryGetValue("X-User-Role") with
        | true, v -> v.ToString().Equals("Admin", StringComparison.OrdinalIgnoreCase)
        | _ -> false

    [<HttpGet>]
    member this.GetAll() =
        task {
            let! list = borrowingService.GetAllBorrowingsAsync()
            return this.Ok(list) :> IActionResult
        }

    [<HttpPost>]
    member this.Borrow([<FromBody>] dto: BorrowBookDto) =
        task {
            let! res = borrowingService.BorrowBookAsync(dto)
            match res with
            | Ok book -> return this.Ok(book) :> IActionResult
            | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpPut("{id:int}")>]
    member this.Update(id: int, [<FromBody>] dto: UpdateBorrowingDto) =
        task {
            if not (this.IsAdmin()) then
                return this.StatusCode(403, {| message = "Admin role required to edit borrowing history." |}) :> IActionResult
            else
                let! res = borrowingService.UpdateBorrowingAsync id dto
                match res with
                | Ok updated -> return this.Ok(updated) :> IActionResult
                | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpDelete("{id:int}")>]
    member this.Delete(id: int) =
        task {
            if not (this.IsAdmin()) then
                return this.StatusCode(403, {| message = "Admin role required to delete borrowing history." |}) :> IActionResult
            else
                let! res = borrowingService.DeleteBorrowingAsync(id)
                match res with
                | Ok () -> return this.NoContent() :> IActionResult
                | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpPost("stripe/checkout")>]
    member this.CreateStripeCheckout([<FromBody>] dto: CreateStripeCheckoutDto) =
        task {
            let! res = borrowingService.CreateStripeCheckoutAsync(dto)
            match res with
            | Ok data -> return this.Ok(data) :> IActionResult
            | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpPost("stripe/confirm")>]
    member this.ConfirmStripe([<FromBody>] dto: ConfirmStripeBorrowDto) =
        task {
            let! res = borrowingService.ConfirmStripeBorrowAsync(dto)
            match res with
            | Ok book -> return this.Ok(book) :> IActionResult
            | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }

    [<HttpPut("{bookId:int}/return")>]
    member this.ReturnBook(bookId: int) =
        task {
            let! res = borrowingService.ReturnBookAsync(bookId)
            match res with
            | Ok book -> return this.Ok(book) :> IActionResult
            | Error err -> return this.BadRequest({| message = err |}) :> IActionResult
        }