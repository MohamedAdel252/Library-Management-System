namespace Library.Shared

open System

module LibraryRules =

    let borrowBook
        (customerName: string)
        (customerPhone: string)
        (allowedDays: int)
        (now: DateTime)
        (book: Book)
        : Result<Book * DateTime, string> =
        if String.IsNullOrWhiteSpace(customerName) then
            Error "Customer name is required."
        elif String.IsNullOrWhiteSpace(customerPhone) then
            Error "Customer phone number is required."
        elif allowedDays <= 0 then
            Error "Allowed borrowing duration must be at least 1 day."
        else
            match book.Status with
            | Borrowed _ -> Error $"Book '{book.Title}' is already borrowed."
            | Available ->
                let dueDate = now.AddDays(float allowedDays)
                let updated = {
                    book with
                        Status = Borrowed(customerName.Trim(), customerPhone.Trim(), now, dueDate)
                }
                Ok (updated, dueDate)

    let returnBook (book: Book) : Result<Book, string> =
        match book.Status with
        | Available -> Error $"Book '{book.Title}' is already available."
        | Borrowed _ -> Ok { book with Status = Available }

    let filterBooks (predicate: Book -> bool) (books: Map<int, Book>) : Book list =
        books
        |> Map.toList
        |> List.map snd
        |> List.filter predicate