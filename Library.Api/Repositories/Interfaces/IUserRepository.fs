namespace Library.Api.Repositories.Interfaces

open System.Threading.Tasks
open Library.Api.Data

type IUserRepository =
    abstract member GetAllAsync: unit -> Task<UserEntity list>
    abstract member GetByIdAsync: int -> Task<UserEntity option>
    abstract member GetByEmailAndPasswordAsync: string -> string -> Task<UserEntity option>
    abstract member AddAsync: UserEntity -> Task<UserEntity>