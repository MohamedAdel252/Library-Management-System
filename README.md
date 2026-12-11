<div align="center">

<!-- Animated Wave Header -->
<img src="https://capsule-render.vercel.app/api?type=waving&color=0:0f172a,50:312e81,100:512bd4&height=220&section=header&text=Library%20Management%20System&fontSize=44&fontColor=ffffff&fontAlignY=38&desc=Functional%20F%23%20%E2%80%A2%20.NET%2010%20Full-Stack%20Architecture&descAlignY=58&descSize=18&animation=fadeIn" width="100%" />

<!-- Animated Typing SVG -->
<a href="https://git.io/typing-svg">
  <img src="https://readme-typing-svg.demolab.com?font=Fira+Code&weight=600&size=20&duration=3000&pause=1000&color=6366F1&center=true&vCenter=true&multiline=false&width=750&height=45&lines=Pure+Functional+Core+%2B+Imperative+Shell+in+F%23;ASP.NET+Core+REST+API+%2B+SQL+Server+%2B+EF+Core;Stripe+Checkout+%26+Role-Based+Access+Control;Thread-Safe+File+Logging+%26+Windows+Forms+GUI" alt="Typing SVG" />
</a>

<br/>

<!-- Tech Stack Badges -->
![F#](https://img.shields.io/badge/F%23-378BBA?style=for-the-badge&logo=fsharp&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-0F172A?style=for-the-badge&logo=dotnet&logoColor=38BDF8)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10.0.15-6D28D9?style=for-the-badge&logo=databricks&logoColor=white)
![Stripe](https://img.shields.io/badge/Stripe-635BFF?style=for-the-badge&logo=stripe&logoColor=white)
![Windows Forms](https://img.shields.io/badge/Windows%20Forms-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Swagger](https://img.shields.io/badge/Swagger-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)

<br/>

[Key Features](#-key-features) •
[System Architecture](#-system-architecture) •
[Functional Programming](#-functional-programming-paradigm) •
[Project Structure](#-project-structure) •
[Getting Started](#-getting-started) •
[API Reference](#-api-reference)

</div>

---

> [!IMPORTANT]
> **Architectural Philosophy — Functional Core, Imperative Shell:**  
> All business rules, domain models, and state transitions live inside **`Library.Shared`** as **100% pure, immutable F# code** with zero database or UI side effects. Persistence (`EF Core`), external payments (`Stripe`), file I/O (`System.IO`), and desktop rendering (`Windows Forms`) are isolated in outer shells.

---

## ✨ Key Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>📚 Core Library Engine</h3>
      <ul>
        <li><b>Book Catalog Management:</b> Add, edit, delete, and browse books with Title, Author, Genre, and Free/Paid pricing tiers.</li>
        <li><b>Instant Search & Filtering:</b> Case-insensitive search across titles & authors combined with genre filtering.</li>
        <li><b>Smart Borrowing Workflow:</b> Tracks customer details, borrow timestamps, allowed duration, and auto-calculated due dates.</li>
        <li><b>Double-Borrowing Guard:</b> Pattern-matched state transitions strictly prevent borrowing an already checked-out book.</li>
        <li><b>Live Availability Status:</b> Real-time <code>Available</code> / <code>Borrowed</code> badges with active borrower metadata.</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>🚀 Production-Grade Extensions</h3>
      <ul>
        <li><b>Role-Based Access Control (RBAC):</b> Authenticated <code>Admin</code> & <code>Cashier</code> roles enforced via <code>X-User-Role</code> request headers.</li>
        <li><b>Stripe Checkout Integration:</b> Full support for free loans, cash payments, and online Stripe sessions with server-side verification.</li>
        <li><b>Thread-Safe Audit Logging:</b> Timestamped session log files (<code>Logs/log_*.txt</code>) protected by <code>lock</code> synchronization and stream-based search.</li>
        <li><b>Interactive API Docs:</b> Integrated Swagger / OpenAPI UI for testing every endpoint directly in Development mode.</li>
        <li><b>Auto Database Seeding:</b> Automatic SQL Server schema creation and initial users/books seeding on startup.</li>
      </ul>
    </td>
  </tr>
</table>

---

## 🏗️ System Architecture

```text
+-----------------------------------------------------------------------------------+
|                        LIBRARY.SHARED (Pure Functional Core)                      |
|   [ DomainTypes.fs ]  --->  [ LibraryRules.fs ]  --->  [ DTOs.fs & Mappers ]      |
+-----------------------------------------------------------------------------------+
          ^                                                               ^
          | (Immutable Domain Models & Pure Rules)                        |
          |                                                               |
+-----------------------------------+           +-----------------------------------+
|  LIBRARY.DESKTOP (Windows Forms)  |           |   LIBRARY.API (ASP.NET Core 10)   |
|                                   |           |                                   |
|  +-----------------------------+  |           |  +-----------------------------+  |
|  |   LoginForm & MainForm      |  |           |  |       REST Controllers      |  |
|  +-----------------------------+  |           |  | (Users, Books, Borrowings)  |  |
|                 |                 |           |  +-----------------------------+  |
|                 v                 |           |                 |                 |
|  +-----------------------------+  | HTTP/JSON |                 v                 |
|  |      LibraryApiClient       |--+---------->|  +-----------------------------+  |
|  +-----------------------------+  | + Role    |  |        Service Layer        |  |
|                                   |  Header   |  | (Validation, RBAC, Stripe)  |  |
+-----------------------------------+           |  +-----------------------------+  |
                                                |        |        |        |        |
                         +----------------------+        |        |        +--------+
                         v                               v                          v
            +-------------------------+     +-------------------------+     +---------------+
            |   EF Core Repositories  |     |   FileLogger (lock)     |     | Stripe.NET    |
            +-------------------------+     +-------------------------+     +---------------+
                         |                               |                          |
                         v                               v                          v
            +-------------------------+     +-------------------------+     +---------------+
            |       SQL Server        |     |     Logs/log_*.txt      |     |    Stripe     |
            |  (LibraryManagementDb)  |     |  (UTF-8 Audit Logs)     |     |   Checkout    |
            +-------------------------+     +-------------------------+     +---------------+
```

---

## 🧩 Functional Programming Paradigm

This project demonstrates idiomatic F# concepts throughout the domain and service layers:

| FP Concept | Implementation in Codebase |
| :--- | :--- |
| **Immutable Data & Records** | `Book`, `Borrowing`, `User`, and all DTOs are immutable F# records (`DomainTypes.fs`, `DTOs.fs`), completely separated from `[<CLIMutable>]` EF entities (`Entities.fs`). |
| **Discriminated Unions (DUs)** | Domain states are modeled explicitly via `BookStatus`, `BookPricing`, `PaymentMethod`, `UserRole`, and `Result<'T, string>`. |
| **Exhaustive Pattern Matching** | Used across `LibraryRules.fs`, `DtoMapper`, controllers, and services to safely handle `Available` vs `Borrowed`, `Ok` vs `Error`, and `Some` vs `None`. |
| **Higher-Order & First-Class Functions** | Predicate-passing functions like `LibraryRules.filterBooks (predicate: Book -> bool) (books: Map<int, Book>)`, plus `List.map`, `List.filter`, and `List.collect`. |
| **Pipeline Operator (`\|>`)** | Chained transformations for filtering books, mapping DTOs, and searching log files cleanly. |
| **Immutable `Map` Collections** | Used `Map<int, Book>` for domain filtering and `Map<int, string>` for `O(log n)` book title resolution in borrowing history. |
| **Deterministic Resource Disposal (`use`)** | `use reader = new StreamReader(...)` guarantees automatic file handle disposal without memory leaks. |

<details>
<summary><b>🔍 Click to inspect Pure F# Domain & Rules Code Snippets</b></summary>

```fsharp
// Library.Shared/DomainTypes.fs — Explicit State Modeling with Discriminated Unions
type BookPricing =
    | Free
    | Paid of price: decimal

type BookStatus =
    | Available
    | Borrowed of customerName: string * customerPhone: string * borrowDate: DateTime * dueDate: DateTime

// Library.Shared/LibraryRules.fs — Pure Business Rule Preventing Double Borrowing
let borrowBook (customerName: string) (customerPhone: string) (allowedDays: int) (now: DateTime) (book: Book) =
    match book.Status with
    | Borrowed _ -> Error $"Book '{book.Title}' is already borrowed."
    | Available ->
        let dueDate = now.AddDays(float allowedDays)
        Ok ({ book with Status = Borrowed(customerName.Trim(), customerPhone.Trim(), now, dueDate) }, dueDate)
```

</details>

---

## 📁 Project Structure

```text
LibraryManagementSystem/
├── 📂 Library.Shared/                  # Pure Functional Domain Core
│   ├── 📄 DomainTypes.fs               # Immutable Records & Discriminated Unions
│   ├── 📄 LibraryRules.fs              # Pure borrowing, returning & Map filtering rules
│   └── 📄 DTOs.fs                      # Shared contracts & pure functional mappers
│
├── 📂 Library.Api/                     # ASP.NET Core REST API (.NET 10)
│   ├── 📂 Controllers/                 # UsersController, BooksController, BorrowingsController
│   ├── 📂 Services/                    # Business logic, RBAC checks & Stripe Checkout
│   ├── 📂 Repositories/                # EF Core repositories & Entity <-> Domain mappers
│   ├── 📂 Data/                        # Entities.fs & LibraryDbContext.fs
│   ├── 📂 FileHandling/                # IFileLogger.fs & thread-safe FileLogger.fs
│   ├── 📂 Logs/                        # Auto-generated timestamped session logs
│   └── 📄 Program.fs                   # DI registration, Swagger & DB seeding
│
└── 📂 Library.Desktop/                 # Windows Forms Desktop Client
    ├── 📄 LoginForm.fs                 # Role-based sign-in UI
    ├── 📄 MainForm.fs                  # Book catalog, search, borrow & return dashboard
    ├── 📄 LibraryApiClient.fs          # Typed HTTP client wrapper
    └── 📄 Program.fs.fs                # Desktop entry point
```

---

## 🚀 Getting Started

### 1. Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server / SQL Server LocalDB

### 2. Run the Backend API
```bash
dotnet run --project Library.Api
```
> [!TIP]
> The API runs on **`https://localhost:7288`** and **`http://localhost:5052`**, with interactive **Swagger UI** available at `/swagger`. On first launch, `EnsureCreated()` automatically builds `LibraryManagementDb` and seeds default accounts and sample books.

### 3. Run the Windows Forms Client
```bash
dotnet run --project Library.Desktop
```

### 4. Default Seeded Accounts

| Role | Email | Password | Access Level |
| :--- | :--- | :--- | :--- |
| 👑 **Admin** | `admin@library.com` | `admin123` | Full access (Add/Edit/Delete books, Borrow/Return, Manage history) |
| 💼 **Cashier** | `cashier@library.com` | `cashier123` | Search books, Borrow (`Free` / `Cash` / `Stripe`) & Return books |

---

## 🔌 API Reference

<details>
<summary><b>📡 Click to expand all REST API Endpoints</b></summary>

| Method | Endpoint | Role | Description |
| :--- | :--- | :---: | :--- |
| `POST` | `/api/users/login` | Public | Authenticate user and retrieve role session |
| `GET` | `/api/users` | Public | List all registered system users |
| `GET` | `/api/books?search=&genre=` | Public | Get all books or filter by title/author and genre |
| `GET` | `/api/books/{id}` | Public | Retrieve details for a specific book |
| `POST` | `/api/books` | **Admin** | Add a new book to the catalog |
| `PUT` | `/api/books/{id}` | **Admin** | Update book details or pricing |
| `DELETE` | `/api/books/{id}` | **Admin** | Remove an available book from the catalog |
| `GET` | `/api/borrowings` | Public | Retrieve complete borrowing history |
| `POST` | `/api/borrowings` | Public | Borrow a free or cash-paid book |
| `POST` | `/api/borrowings/stripe/checkout` | Public | Initialize a Stripe Checkout payment session |
| `POST` | `/api/borrowings/stripe/confirm` | Public | Verify Stripe session payment and confirm loan |
| `PUT` | `/api/borrowings/{bookId}/return` | Public | Return a borrowed book and mark it available |
| `PUT` | `/api/borrowings/{id}` | **Admin** | Update an existing borrowing record |
| `DELETE` | `/api/borrowings/{id}` | **Admin** | Delete a closed borrowing record |

</details>

---

<div align="center">

**Programming Languages 3 (PL-3) — Team Project**  
Built with ❤️ using **F#**, **.NET 10**, and **Windows Forms**

<!-- Animated Wave Footer -->
<img src="https://capsule-render.vercel.app/api?type=waving&color=0:0f172a,50:312e81,100:512bd4&height=120&section=footer" width="100%" />

</div>
