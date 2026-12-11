namespace Library.Api

open System
open System.Linq
open Microsoft.AspNetCore.Builder
open Microsoft.Extensions.Configuration
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Hosting
open Microsoft.EntityFrameworkCore
open Library.Api.Data
open Library.Api.Repositories.Interfaces
open Library.Api.Repositories.Implementations
open Library.Api.Services.Interfaces
open Library.Api.Services.Implementations
open Library.Api.FileHandling

module Program =

    [<EntryPoint>]
    let main args =
        let builder = WebApplication.CreateBuilder(args)

        builder.Services.AddControllers() |> ignore
        builder.Services.AddEndpointsApiExplorer() |> ignore
        builder.Services.AddSwaggerGen() |> ignore
        builder.Services.AddSingleton<IFileLogger, FileLogger>() |> ignore

        let connStr = builder.Configuration.GetConnectionString("DefaultConnection")
        builder.Services.AddDbContext<LibraryDbContext>(fun options ->
            options.UseSqlServer(connStr) |> ignore
        ) |> ignore

        builder.Services.AddScoped<IUserRepository, UserRepository>() |> ignore
        builder.Services.AddScoped<IBookRepository, BookRepository>() |> ignore
        builder.Services.AddScoped<IBorrowingRepository, BorrowingRepository>() |> ignore

        builder.Services.AddScoped<IUserService, UserService>() |> ignore
        builder.Services.AddScoped<IBookService, BookService>() |> ignore
        builder.Services.AddScoped<IBorrowingService, BorrowingService>() |> ignore

        let app = builder.Build()
        let logger = app.Services.GetRequiredService<IFileLogger>()
        app.Lifetime.ApplicationStopping.Register(
            Action(fun () ->
                logger.Log("INFO", "System", "=== Session Ended / Application Stopped ===")
            )
        ) |> ignore

        using (app.Services.CreateScope()) (fun scope ->
            let db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>()
            db.Database.EnsureCreated() |> ignore

            if not (db.Users.Any()) then
                let seedUsers : UserEntity list = [
                    { Id = 0; Name = "Mohamed Adel (Admin)"; Email = "admin@library.com"; Password = "admin123"; Role = "Admin" }
                    { Id = 0; Name = "Desk Cashier"; Email = "cashier@library.com"; Password = "cashier123"; Role = "Cashier" }
                ]
                db.Users.AddRange(seedUsers)
                db.SaveChanges() |> ignore

            if not (db.Books.Any()) then
                let seedBooks : BookEntity list = [
                    {
                        Id = 0; Title = "Clean Code"; Author = "Robert C. Martin"; Genre = "Programming"
                        IsFree = true; Price = 0m; Status = "Available"
                        CurrentBorrowerName = ""; CurrentBorrowerPhone = ""
                        CurrentBorrowDate = Nullable(); CurrentDueDate = Nullable()
                    }
                    {
                        Id = 0; Title = "Domain Modeling Made Functional"; Author = "Scott Wlaschin"; Genre = "F# & Functional"
                        IsFree = false; Price = 60m; Status = "Available"
                        CurrentBorrowerName = ""; CurrentBorrowerPhone = ""
                        CurrentBorrowDate = Nullable(); CurrentDueDate = Nullable()
                    }
                    {
                        Id = 0; Title = "Designing Data-Intensive Applications"; Author = "Martin Kleppmann"; Genre = "Software Architecture"
                        IsFree = false; Price = 85m; Status = "Available"
                        CurrentBorrowerName = ""; CurrentBorrowerPhone = ""
                        CurrentBorrowDate = Nullable(); CurrentDueDate = Nullable()
                    }
                ]
                db.Books.AddRange(seedBooks)
                db.SaveChanges() |> ignore
        )

        if app.Environment.IsDevelopment() then
            app.UseSwagger() |> ignore
            app.UseSwaggerUI() |> ignore

        app.UseHttpsRedirection() |> ignore
        app.UseAuthorization() |> ignore
        app.MapControllers() |> ignore

        app.Run()
        0