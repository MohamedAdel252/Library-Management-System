namespace Library.Desktop

open System
open System.Net.Http
open System.Net.Http.Json
open System.Text.Json
open System.Threading.Tasks
open Library.Shared

[<CLIMutable>]
type ApiErrorResponse = {
    message: string
}

type LibraryApiClient(baseUrl: string, ?userRole: string) =
    let handler = new HttpClientHandler(
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    )
    let client = new HttpClient(handler, BaseAddress = Uri(baseUrl))
    let jsonOptions = JsonSerializerOptions(PropertyNameCaseInsensitive = true)

    do
        match userRole with
        | Some role when not (String.IsNullOrWhiteSpace(role)) ->
            client.DefaultRequestHeaders.Add("X-User-Role", role)
        | _ -> ()

    let parseError (response: HttpResponseMessage) =
        task {
            try
                let! err = response.Content.ReadFromJsonAsync<ApiErrorResponse>(jsonOptions)
                if not (obj.ReferenceEquals(err, null)) && not (String.IsNullOrWhiteSpace(err.message)) then
                    return err.message
                else
                    return $"Request failed with status {int response.StatusCode}"
            with _ ->
                return $"Request failed with status {int response.StatusCode}"
        }

    member _.LoginAsync(dto: LoginRequestDto) : Task<Result<LoginResponseDto, string>> =
        task {
            try
                let! response = client.PostAsJsonAsync("api/Users/login", dto)
                if response.IsSuccessStatusCode then
                    let! res = response.Content.ReadFromJsonAsync<LoginResponseDto>(jsonOptions)
                    return Ok res
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.GetBooksAsync(search: string option, genre: string option) : Task<Result<BookDto list, string>> =
        task {
            try
                let queryParams = ResizeArray<string>()
                match search with
                | Some s when not (String.IsNullOrWhiteSpace(s)) ->
                    queryParams.Add($"search={Uri.EscapeDataString(s.Trim())}")
                | _ -> ()

                match genre with
                | Some g when not (String.IsNullOrWhiteSpace(g)) && g <> "All Genres" ->
                    queryParams.Add($"genre={Uri.EscapeDataString(g.Trim())}")
                | _ -> ()

                let url =
                    if queryParams.Count = 0 then "api/Books"
                    else "api/Books?" + String.Join("&", queryParams)

                let! books = client.GetFromJsonAsync<BookDto array>(url, jsonOptions)
                return Ok (Array.toList books)
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.CreateBookAsync(dto: CreateBookDto) : Task<Result<BookDto, string>> =
        task {
            try
                let! response = client.PostAsJsonAsync("api/Books", dto)
                if response.IsSuccessStatusCode then
                    let! created = response.Content.ReadFromJsonAsync<BookDto>(jsonOptions)
                    return Ok created
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.UpdateBookAsync(id: int, dto: UpdateBookDto) : Task<Result<BookDto, string>> =
        task {
            try
                let! response = client.PutAsJsonAsync($"api/Books/{id}", dto)
                if response.IsSuccessStatusCode then
                    let! updated = response.Content.ReadFromJsonAsync<BookDto>(jsonOptions)
                    return Ok updated
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.DeleteBookAsync(id: int) : Task<Result<unit, string>> =
        task {
            try
                let! response = client.DeleteAsync($"api/Books/{id}")
                if response.IsSuccessStatusCode then
                    return Ok ()
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.GetAllBorrowingsAsync() : Task<Result<BorrowingDto list, string>> =
        task {
            try
                let! list = client.GetFromJsonAsync<BorrowingDto array>("api/Borrowings", jsonOptions)
                return Ok (Array.toList list)
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.BorrowBookAsync(dto: BorrowBookDto) : Task<Result<BookDto, string>> =
        task {
            try
                let! response = client.PostAsJsonAsync("api/Borrowings", dto)
                if response.IsSuccessStatusCode then
                    let! updated = response.Content.ReadFromJsonAsync<BookDto>(jsonOptions)
                    return Ok updated
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.UpdateBorrowingAsync(id: int, dto: UpdateBorrowingDto) : Task<Result<BorrowingDto, string>> =
        task {
            try
                let! response = client.PutAsJsonAsync($"api/Borrowings/{id}", dto)
                if response.IsSuccessStatusCode then
                    let! updated = response.Content.ReadFromJsonAsync<BorrowingDto>(jsonOptions)
                    return Ok updated
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.DeleteBorrowingAsync(id: int) : Task<Result<unit, string>> =
        task {
            try
                let! response = client.DeleteAsync($"api/Borrowings/{id}")
                if response.IsSuccessStatusCode then
                    return Ok ()
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.CreateStripeCheckoutAsync(dto: CreateStripeCheckoutDto) : Task<Result<StripeCheckoutResponseDto, string>> =
        task {
            try
                let! response = client.PostAsJsonAsync("api/Borrowings/stripe/checkout", dto)
                if response.IsSuccessStatusCode then
                    let! res = response.Content.ReadFromJsonAsync<StripeCheckoutResponseDto>(jsonOptions)
                    return Ok res
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.ConfirmStripeBorrowAsync(dto: ConfirmStripeBorrowDto) : Task<Result<BookDto, string>> =
        task {
            try
                let! response = client.PostAsJsonAsync("api/Borrowings/stripe/confirm", dto)
                if response.IsSuccessStatusCode then
                    let! updated = response.Content.ReadFromJsonAsync<BookDto>(jsonOptions)
                    return Ok updated
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }

    member _.ReturnBookAsync(bookId: int) : Task<Result<BookDto, string>> =
        task {
            try
                let! response = client.PutAsync($"api/Borrowings/{bookId}/return", null)
                if response.IsSuccessStatusCode then
                    let! updated = response.Content.ReadFromJsonAsync<BookDto>(jsonOptions)
                    return Ok updated
                else
                    let! msg = parseError response
                    return Error msg
            with ex ->
                return Error $"Connection error: {ex.Message}"
        }