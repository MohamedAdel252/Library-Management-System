namespace Library.Api.Services.Interfaces

open System.Threading.Tasks
open Library.Shared

type IUserService =
    abstract member AuthenticateAsync: LoginRequestDto -> Task<Result<LoginResponseDto, string>>
    abstract member GetUsersAsync: unit -> Task<UserDto list>
    abstract member CreateUserAsync: CreateUserDto -> Task<Result<UserDto, string>>