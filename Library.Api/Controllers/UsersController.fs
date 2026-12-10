namespace Library.Api.Controllers

open Microsoft.AspNetCore.Mvc
open Library.Shared
open Library.Api.Services.Interfaces

[<ApiController>]
[<Route("api/[controller]")>]
type UsersController(userService: IUserService) =
    inherit ControllerBase()

    [<HttpGet>]
    member this.GetAll() =
        task {
            let! users = userService.GetUsersAsync()
            return this.Ok(users) :> IActionResult
        }

    [<HttpPost("login")>]
    member this.Login([<FromBody>] dto: LoginRequestDto) =
        task {
            let! res = userService.AuthenticateAsync(dto)
            match res with
            | Ok user -> return this.Ok(user) :> IActionResult
            | Error err -> return this.Unauthorized({| message = err |}) :> IActionResult
        }