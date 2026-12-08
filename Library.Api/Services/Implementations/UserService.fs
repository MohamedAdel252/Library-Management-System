namespace Library.Api.Services.Implementations
 
open System
open System.Threading.Tasks
open Library.Shared
open Library.Api.Data
open Library.Api.FileHandling
open Library.Api.Repositories.Interfaces
open Library.Api.Services.Interfaces
 
type UserService(userRepo: IUserRepository, logger: IFileLogger) =
 
    let toUserDto (u: UserEntity) : UserDto =
        { Id = u.Id; Name = u.Name; Email = u.Email; Role = u.Role }
 
    let normalizeRole (role: string) : string option =
        if String.IsNullOrWhiteSpace role then None
        elif role.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase) then Some "Admin"
        elif role.Trim().Equals("Cashier", StringComparison.OrdinalIgnoreCase) then Some "Cashier"
        else None
 
    interface IUserService with
 
        member _.AuthenticateAsync (dto: LoginRequestDto) =
            task {
                if String.IsNullOrWhiteSpace dto.Email || String.IsNullOrWhiteSpace dto.Password then
                    return Error "Email and password are required."
                else
                    let! userOpt = userRepo.GetByEmailAndPasswordAsync (dto.Email.Trim()) dto.Password
                    match userOpt with
                    | Some u ->
                        let response : LoginResponseDto =
                            { Id = u.Id; Name = u.Name; Email = u.Email; Role = u.Role }
                        logger.Log("INFO", "LOGIN", $"{u.Email} signed in as {u.Role}")
                        return Ok response
                    | None ->
                        logger.Log("WARN", "LOGIN_FAILED", $"Failed sign-in attempt for {dto.Email.Trim()}")
                        return Error "Invalid email or password."
            }
 
        member _.GetUsersAsync () =
            task {
                let! users = userRepo.GetAllAsync()
                return users |> List.map toUserDto
            }
 
        member _.CreateUserAsync (dto: CreateUserDto) =
            task {
                if String.IsNullOrWhiteSpace dto.Name then
                    return Error "Name is required."
                elif String.IsNullOrWhiteSpace dto.Email then
                    return Error "Email is required."
                elif String.IsNullOrWhiteSpace dto.Password then
                    return Error "Password is required."
                else
                    match normalizeRole dto.Role with
                    | None -> return Error "Role must be 'Admin' or 'Cashier'."
                    | Some role ->
                        let! users = userRepo.GetAllAsync()
                        let email = dto.Email.Trim()
                        let exists =
                            users |> List.exists (fun u -> String.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase))
                        if exists then
                            return Error "A user with this email already exists."
                        else
                            let entity : UserEntity =
                                { Id = 0
                                  Name = dto.Name.Trim()
                                  Email = email
                                  Password = dto.Password
                                  Role = role }
                            let! saved = userRepo.AddAsync entity
                            logger.Log("INFO", "CREATE_USER", $"User {saved.Email} created with role {saved.Role}")
                            return Ok (toUserDto saved)
            }
 