namespace Library.Api.Repositories.Implementations

open System.Linq
open Microsoft.EntityFrameworkCore
open Library.Api.Data
open Library.Api.Repositories.Interfaces

type UserRepository(db: LibraryDbContext) =

    interface IUserRepository with
        member _.GetAllAsync() =
            task {
                let! list = db.Users.AsNoTracking().OrderBy(fun u -> u.Id).ToListAsync()
                return Seq.toList list
            }

        member _.GetByIdAsync(id: int) =
            task {
                let! entity = db.Users.AsNoTracking().FirstOrDefaultAsync(fun u -> u.Id = id)
                if obj.ReferenceEquals(entity, null) then return None
                else return Some entity
            }

        member _.GetByEmailAndPasswordAsync (email: string) (password: string) =
            task {
                let normalized = email.Trim().ToLower()
                let! entity =
                    db.Users.AsNoTracking()
                        .FirstOrDefaultAsync(fun u -> u.Email.ToLower() = normalized && u.Password = password)
                if obj.ReferenceEquals(entity, null) then return None
                else return Some entity
            }

        member _.AddAsync(user: UserEntity) =
            task {
                let toInsert = { user with Id = 0 }
                db.Users.Add(toInsert) |> ignore
                let! _ = db.SaveChangesAsync()
                return toInsert
            }