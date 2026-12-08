namespace Library.Api.Services.Implementations
 
open System
open System.Threading.Tasks
open Microsoft.Extensions.Configuration
open Stripe
open Stripe.Checkout
open Library.Shared
open Library.Api.FileHandling
open Library.Api.Repositories.Interfaces
open Library.Api.Services.Interfaces
 
type BorrowingService
    (
        bookRepo: IBookRepository,
        borrowingRepo: IBorrowingRepository,
        config: IConfiguration,
        logger: IFileLogger
    ) =
 
    
 
    let priceOf (book: Book) : decimal =
        match book.Pricing with
        | Free -> 0m
        | Paid p -> p
 
    let formatMoney (amount: decimal) : string =
        if amount = 0m then "Free" else $"{amount:F2} EGP"
 
    let formatPayment (pm: PaymentMethod) : string =
        match pm with
        | FreePayment -> "Free"
        | Cash -> "Cash"
        | PaymentMethod.Stripe -> "Stripe"
 
    let validateCustomer (name: string) (phone: string) (days: int) : Result<unit, string> =
        if String.IsNullOrWhiteSpace name then Error "Customer name is required."
        elif String.IsNullOrWhiteSpace phone then Error "Customer phone number is required."
        elif days <= 0 then Error "Allowed borrowing duration must be at least 1 day."
        else Ok ()
 
    let toBorrowingDto (titles: Map<int, string>) (b: Borrowing) : BorrowingDto =
        let status =
            match b.ReturnDate with
            | Some _ -> "Returned"
            | None -> if DateTime.Now > b.DueDate then "Overdue" else "Active"
        {
            Id = b.Id
            BookId = b.BookId
            BookTitle = titles |> Map.tryFind b.BookId |> Option.defaultValue "(deleted book)"
            CustomerName = b.CustomerName
            CustomerPhone = b.CustomerPhone
            BorrowDate = b.BorrowDate.ToString("yyyy-MM-dd HH:mm")
            AllowedDays = b.AllowedDays
            DueDate = b.DueDate.ToString("yyyy-MM-dd")
            ReturnDate =
                match b.ReturnDate with
                | Some d -> d.ToString("yyyy-MM-dd HH:mm")
                | None -> "—"
            AmountPaid = formatMoney b.AmountPaid
            PaymentMethod = formatPayment b.PaymentMethod
            Status = status
        }
 
    let loadTitles () : Task<Map<int, string>> =
        task {
            let! books = bookRepo.GetAllAsync()
            return books |> List.map (fun b -> b.Id, b.Title) |> Map.ofList
        }
 

    let completeBorrow
        (book: Book)
        (name: string)
        (phone: string)
        (days: int)
        (payment: PaymentMethod)
        (stripeSessionId: string option)
        : Task<Result<BookDto, string>> =
        task {
            let now = DateTime.Now
            match LibraryRules.borrowBook name phone days now book with
            | Error e ->
                logger.Log("WARN", "BORROW_FAILED", $"Book #{book.Id}: {e}")
                return Error e
            | Ok (updatedBook, dueDate) ->
                do! bookRepo.UpdateAsync updatedBook
                let borrowing : Borrowing =
                    {
                        Id = 0
                        BookId = book.Id
                        CustomerName = name.Trim()
                        CustomerPhone = phone.Trim()
                        BorrowDate = now
                        AllowedDays = days
                        DueDate = dueDate
                        ReturnDate = None
                        AmountPaid = priceOf book
                        PaymentMethod = payment
                        StripeSessionId = stripeSessionId
                    }
                let! _ = borrowingRepo.AddBorrowingAsync borrowing
                logger.Log("INFO", "BORROW", $"Book #{book.Id} '{book.Title}' borrowed by {name.Trim()} for {days} days ({formatPayment payment})")
                return Ok (DtoMapper.toBookDto updatedBook)
        }
 
    let stripeKey () : string option =
        match config.["Stripe:SecretKey"] with
        | null -> None
        | k when String.IsNullOrWhiteSpace k -> None
        | k -> Some k
 
  
 
    interface IBorrowingService with
 
        member _.GetAllBorrowingsAsync () =
            task {
                let! borrowings = borrowingRepo.GetAllAsync()
                let! titles = loadTitles ()
                return
                    borrowings
                    |> List.sortByDescending (fun b -> b.BorrowDate)
                    |> List.map (toBorrowingDto titles)
            }
 
        member _.BorrowBookAsync (dto: BorrowBookDto) =
            task {
                let! bookOpt = bookRepo.GetByIdAsync dto.BookId
                match bookOpt with
                | None -> return Error $"Book #{dto.BookId} not found."
                | Some book ->
                    match book.Pricing with
                    | Free ->
                        return! completeBorrow book dto.CustomerName dto.CustomerPhone dto.AllowedDays FreePayment None
                    | Paid _ ->
                        let pm = (if isNull dto.PaymentMethod then "" else dto.PaymentMethod).Trim()
                        if pm.Equals("Cash", StringComparison.OrdinalIgnoreCase) then
                            return! completeBorrow book dto.CustomerName dto.CustomerPhone dto.AllowedDays Cash None
                        elif pm.Equals("Stripe", StringComparison.OrdinalIgnoreCase) then
                            return Error "Stripe payments must go through the Stripe checkout."
                        else
                            return Error "Payment method is required for paid books (Cash)."
            }
 
        member _.ReturnBookAsync (bookId: int) =
            task {
                let! bookOpt = bookRepo.GetByIdAsync bookId
                match bookOpt with
                | None -> return Error $"Book #{bookId} not found."
                | Some book ->
                    match LibraryRules.returnBook book with
                    | Error e ->
                        logger.Log("WARN", "RETURN_FAILED", $"Book #{bookId}: {e}")
                        return Error e
                    | Ok updated ->
                        do! bookRepo.UpdateAsync updated
                        do! borrowingRepo.CloseActiveBorrowingAsync bookId DateTime.Now
                        logger.Log("INFO", "RETURN", $"Book #{bookId} '{book.Title}' returned")
                        return Ok (DtoMapper.toBookDto updated)
            }
 
        member _.UpdateBorrowingAsync (borrowingId: int) (dto: UpdateBorrowingDto) =
            task {
                match validateCustomer dto.CustomerName dto.CustomerPhone dto.AllowedDays with
                | Error e -> return Error e
                | Ok () ->
                    let! existing = borrowingRepo.GetByIdAsync borrowingId
                    match existing with
                    | None -> return Error $"Borrowing #{borrowingId} not found."
                    | Some b ->
                        let updated =
                            { b with
                                CustomerName = dto.CustomerName.Trim()
                                CustomerPhone = dto.CustomerPhone.Trim()
                                AllowedDays = dto.AllowedDays
                                DueDate = b.BorrowDate.AddDays(float dto.AllowedDays) }
                        do! borrowingRepo.UpdateBorrowingAsync updated
 
                        
                        if updated.ReturnDate.IsNone then
                            let! bookOpt = bookRepo.GetByIdAsync b.BookId
                            match bookOpt with
                            | Some book ->
                                let syncedBook =
                                    { book with
                                        Status =
                                            Borrowed(
                                                updated.CustomerName,
                                                updated.CustomerPhone,
                                                updated.BorrowDate,
                                                updated.DueDate
                                            ) }
                                do! bookRepo.UpdateAsync syncedBook
                            | None -> ()
 
                        let! titles = loadTitles ()
                        logger.Log("INFO", "UPDATE_BORROWING", $"Borrowing #{borrowingId} updated (allowed days = {dto.AllowedDays})")
                        return Ok (toBorrowingDto titles updated)
            }
 
        member _.DeleteBorrowingAsync (borrowingId: int) =
            task {
                let! existing = borrowingRepo.GetByIdAsync borrowingId
                match existing with
                | None -> return Error $"Borrowing #{borrowingId} not found."
                | Some b ->
                    if b.ReturnDate.IsNone then
                        return Error "This borrowing is still active. Return the book first."
                    else
                        do! borrowingRepo.DeleteBorrowingAsync borrowingId
                        logger.Log("INFO", "DELETE_BORROWING", $"Borrowing #{borrowingId} deleted")
                        return Ok ()
            }
 
   
 
        member _.CreateStripeCheckoutAsync (dto: CreateStripeCheckoutDto) =
            task {
                match stripeKey () with
                | None -> return Error "Stripe is not configured (missing 'Stripe:SecretKey' in appsettings)."
                | Some key ->
                    match validateCustomer dto.CustomerName dto.CustomerPhone dto.AllowedDays with
                    | Error e -> return Error e
                    | Ok () ->
                        let! bookOpt = bookRepo.GetByIdAsync dto.BookId
                        match bookOpt with
                        | None -> return Error $"Book #{dto.BookId} not found."
                        | Some book ->
                            match book.Pricing, book.Status with
                            | Free, _ -> return Error "This book is free; no payment is needed."
                            | _, Borrowed _ -> return Error $"Book '{book.Title}' is already borrowed."
                            | Paid price, Available ->
                                try
                                    let successUrl =
                                        match config.["Stripe:SuccessUrl"] with
                                        | null -> "https://example.com/success?session_id={CHECKOUT_SESSION_ID}"
                                        | u -> u
                                    let cancelUrl =
                                        match config.["Stripe:CancelUrl"] with
                                        | null -> "https://example.com/cancel"
                                        | u -> u
 
                                    let productData = SessionLineItemPriceDataProductDataOptions()
                                    productData.Name <- book.Title
 
                                    let priceData = SessionLineItemPriceDataOptions()
                                    priceData.Currency <- "egp"
                                    priceData.UnitAmount <- Nullable(int64 (price * 100m))
                                    priceData.ProductData <- productData
 
                                    let item = SessionLineItemOptions()
                                    item.PriceData <- priceData
                                    item.Quantity <- Nullable(1L)
 
                                    let options = SessionCreateOptions()
                                    options.Mode <- "payment"
                                    options.SuccessUrl <- successUrl
                                    options.CancelUrl <- cancelUrl
                                    options.LineItems <- ResizeArray<SessionLineItemOptions>([ item ])
 
                                    let client = StripeClient(key)
                                    let service = SessionService(client)
                                    let! session = service.CreateAsync(options)
 
                                    let response : StripeCheckoutResponseDto =
                                        { SessionId = session.Id; CheckoutUrl = session.Url }
                                    logger.Log("INFO", "STRIPE_CHECKOUT", $"Checkout session created for book #{book.Id}")
                                    return Ok response
                                with ex ->
                                    logger.Log("ERROR", "STRIPE_CHECKOUT_FAILED", ex.Message)
                                    return Error $"Stripe error: {ex.Message}"
            }
 
        member _.ConfirmStripeBorrowAsync (dto: ConfirmStripeBorrowDto) =
            task {
                match stripeKey () with
                | None -> return Error "Stripe is not configured (missing 'Stripe:SecretKey' in appsettings)."
                | Some key ->
                    match validateCustomer dto.CustomerName dto.CustomerPhone dto.AllowedDays with
                    | Error e -> return Error e
                    | Ok () ->
                        let! bookOpt = bookRepo.GetByIdAsync dto.BookId
                        match bookOpt with
                        | None -> return Error $"Book #{dto.BookId} not found."
                        | Some book ->
                            
                            let! all = borrowingRepo.GetAllAsync()
                            let alreadyUsed =
                                all |> List.exists (fun b -> b.StripeSessionId = Some dto.SessionId)
 
                            if alreadyUsed then
                                return Error "This payment session was already used."
                            else
                                let! verified =
                                    task {
                                        try
                                            let client = StripeClient(key)
                                            let service = SessionService(client)
                                            let! session = service.GetAsync(dto.SessionId)
                                            if session.PaymentStatus = "paid" then
                                                return Ok ()
                                            else
                                                return Error "Payment has not been completed."
                                        with ex ->
                                            logger.Log("ERROR", "STRIPE_CONFIRM_FAILED", ex.Message)
                                            return Error $"Stripe error: {ex.Message}"
                                    }
 
                                match verified with
                                | Error e -> return Error e
                                | Ok () ->
                                    return!
                                        completeBorrow
                                            book
                                            dto.CustomerName
                                            dto.CustomerPhone
                                            dto.AllowedDays
                                            PaymentMethod.Stripe
                                            (Some dto.SessionId)
            }
 