namespace Library.Desktop

open System
open System.Diagnostics
open System.Drawing
open System.Windows.Forms
open Library.Shared

type MainForm(currentUser: LoginResponseDto) as this =
    inherit Form()

    let isAdmin = currentUser.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
    let api = LibraryApiClient("https://localhost:7288/", currentUser.Role)

    let mutable isLoggingOut = false
    let mutable allFetchedBooks : BookDto list = []
    let mutable selectedBook : BookDto option = None
    let mutable allFetchedHistory : BorrowingDto list = []
    let mutable selectedHistory : BorrowingDto option = None
    let mutable pendingStripeSessionId : string option = None
    let mutable isUpdatingDropdowns = false

    // Palette
    let bgMain = Color.FromArgb(248, 250, 252)
    let bgCard = Color.White
    let primaryColor = Color.FromArgb(37, 99, 235)
    let stripePurple = Color.FromArgb(99, 91, 255)
    let greenBadge = Color.FromArgb(22, 163, 74)
    let amberBadge = Color.FromArgb(217, 119, 6)
    let redBadge = Color.FromArgb(220, 38, 38)
    let textDark = Color.FromArgb(15, 23, 42)
    let textMuted = Color.FromArgb(100, 116, 139)

    // Header
    let pnlHeader = new Panel(Dock = DockStyle.Top, Height = 68, BackColor = bgCard, Padding = Padding(20, 10, 20, 10))
    let lblTitle = new Label(Text = "Library Cashier & Desk System", Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(20, 9))
    let lblSubTitle = new Label(Text = "Desk operations, Cash & Stripe checkout, and full history", Font = new Font("Segoe UI", 9f), ForeColor = textMuted, AutoSize = true, Location = Point(22, 37))

    let lblUserBadge = new Label(
        Text = $"{currentUser.Name} [{currentUser.Role}]",
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        ForeColor = Color.White,
        BackColor = (if isAdmin then stripePurple else greenBadge),
        AutoSize = true,
        Padding = Padding(10, 6, 10, 6),
        Location = Point(820, 18)
    )
    let btnRefresh = new Button(Text = "Refresh", Size = Size(90, 34), Location = Point(1045, 16), BackColor = Color.FromArgb(241, 245, 249), ForeColor = textDark, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold))
    let btnLogout = new Button(Text = "Logout", Size = Size(90, 34), Location = Point(1145, 16), BackColor = Color.FromArgb(254, 226, 226), ForeColor = redBadge, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold))

    // Tabs
    let tabMain = new TabControl(Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10f))
    let tabCatalog = new TabPage(Text = "  Books & Lending Desk  ", BackColor = bgMain)
    let tabHistory = new TabPage(Text = "  Borrowing History & Reports  ", BackColor = bgMain)

    // ================= TAB 1: CATALOG & DESK =================
    let pnlToolbar = new Panel(Dock = DockStyle.Top, Height = 58, BackColor = bgMain, Padding = Padding(16, 10, 16, 10))
    let txtSearch = new TextBox(PlaceholderText = "Search book title or author...", Font = new Font("Segoe UI", 10f), Size = Size(240, 30), Location = Point(16, 14))
    let cmbGenre = new ComboBox(DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10f), Size = Size(160, 30), Location = Point(266, 14))
    let cmbStatusFilter = new ComboBox(DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10f), Size = Size(145, 30), Location = Point(436, 14))
    let btnSearch = new Button(Text = "Search", Size = Size(80, 30), Location = Point(591, 13), BackColor = primaryColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold))
    let btnClear = new Button(Text = "Reset", Size = Size(70, 30), Location = Point(678, 13), BackColor = Color.White, ForeColor = textDark, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f))

    let lblTotalBadge = new Label(Text = "Total: 0", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = textDark, BackColor = Color.FromArgb(226, 232, 240), AutoSize = true, Padding = Padding(8, 5, 8, 5), Location = Point(768, 15))
    let lblAvailBadge = new Label(Text = "Available: 0", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.White, BackColor = greenBadge, AutoSize = true, Padding = Padding(8, 5, 8, 5), Location = Point(842, 15))
    let lblBorrowedBadge = new Label(Text = "Borrowed: 0", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.White, BackColor = amberBadge, AutoSize = true, Padding = Padding(8, 5, 8, 5), Location = Point(936, 15))

    let pnlCatalogBody = new Panel(Dock = DockStyle.Fill, BackColor = bgMain, Padding = Padding(16, 4, 16, 16))
    let pnlSide = new Panel(Dock = DockStyle.Right, Width = 350, BackColor = bgCard, AutoScroll = true, Padding = Padding(14))
    let pnlGridContainer = new Panel(Dock = DockStyle.Fill, BackColor = bgCard, Padding = Padding(1))

    let dgvBooks = new DataGridView(
        Dock = DockStyle.Fill,
        BackgroundColor = bgCard,
        BorderStyle = BorderStyle.None,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        EnableHeadersVisualStyles = false,
        Font = new Font("Segoe UI", 9.5f)
    )

    // Side Panel - Section 1: Selected Book Info
    let lblSideHeader = new Label(Text = "Selected Book Info", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(14, 10))
    let lblDetailTitle = new Label(Text = "Select a book from the catalog", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = primaryColor, Size = Size(305, 34), Location = Point(14, 34))
    let lblDetailMeta = new Label(Text = "Author: —  |  Genre: —", Font = new Font("Segoe UI", 8.5f), ForeColor = textMuted, Size = Size(305, 20), Location = Point(14, 68))
    let lblDetailPrice = new Label(Text = "Rental Price: —", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(14, 90))
    let lblDetailStatus = new Label(Text = "Status: —", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(14, 112))
    let lblDetailCurrent = new Label(Text = "Borrower: —", Font = new Font("Segoe UI", 8.5f), ForeColor = textMuted, Size = Size(305, 34), Location = Point(14, 134))

    // Side Panel - Section 2: Cashier Checkout Box
    let pnlCheckout = new Panel(Location = Point(12, 172), Size = Size(310, 255), BackColor = Color.FromArgb(241, 245, 249))
    let lblCheckoutHeader = new Label(Text = "Cashier: Lend Selected Book", Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(10, 8))
    let txtCustName = new TextBox(PlaceholderText = "Customer Full Name *", Font = new Font("Segoe UI", 9.5f), Size = Size(288, 26), Location = Point(10, 34))
    let txtCustPhone = new TextBox(PlaceholderText = "Customer Phone Number *", Font = new Font("Segoe UI", 9.5f), Size = Size(288, 26), Location = Point(10, 66))
    let lblDays = new Label(Text = "Allowed Days:", Font = new Font("Segoe UI", 9f), ForeColor = textDark, AutoSize = true, Location = Point(10, 101))
    let nudDays = new NumericUpDown(Minimum = 1M, Maximum = 90M, Value = 7M, Font = new Font("Segoe UI", 9.5f), Size = Size(65, 26), Location = Point(98, 98))
    let lblDuePreview = new Label(Text = "Due: —", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = primaryColor, AutoSize = true, Location = Point(172, 102))
    let lblPayMethod = new Label(Text = "Payment:", Font = new Font("Segoe UI", 9f), ForeColor = textDark, AutoSize = true, Location = Point(10, 134))
    let cmbPayMethod = new ComboBox(DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f), Size = Size(216, 26), Location = Point(82, 130))

    let btnLend = new Button(Text = "Confirm & Lend Book", Size = Size(288, 34), Location = Point(10, 166), BackColor = greenBadge, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Enabled = false)
    let btnVerifyStripe = new Button(Text = "Verify & Complete Stripe Payment", Size = Size(288, 34), Location = Point(10, 206), BackColor = stripePurple, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Visible = false)
    let btnReturn = new Button(Text = "Return Currently Borrowed Book", Size = Size(288, 34), Location = Point(10, 206), BackColor = amberBadge, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Enabled = false)

    let lblFeedback = new Label(Text = "", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = primaryColor, Size = Size(310, 34), Location = Point(14, 432))

    // Side Panel - Section 3: Admin Manage Books (Add / Edit / Delete)
    let pnlAdminBook = new Panel(Location = Point(12, 470), Size = Size(310, 245), BackColor = Color.FromArgb(238, 242, 255), BorderStyle = BorderStyle.FixedSingle, Visible = isAdmin)
    let lblAdminBookHeader = new Label(Text = "Admin: Add / Edit / Delete Book", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = stripePurple, AutoSize = true, Location = Point(10, 8))
    let txtBookTitle = new TextBox(PlaceholderText = "Book Title *", Font = new Font("Segoe UI", 9f), Size = Size(288, 25), Location = Point(10, 32))
    let txtBookAuthor = new TextBox(PlaceholderText = "Author Name *", Font = new Font("Segoe UI", 9f), Size = Size(288, 25), Location = Point(10, 62))
    let txtBookGenre = new TextBox(PlaceholderText = "Genre (e.g. Programming)", Font = new Font("Segoe UI", 9f), Size = Size(288, 25), Location = Point(10, 92))
    let chkIsFree = new CheckBox(Text = "Free", Checked = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = greenBadge, AutoSize = true, Location = Point(12, 124))
    let lblBookPrice = new Label(Text = "Price (EGP):", Font = new Font("Segoe UI", 9f), ForeColor = textDark, AutoSize = true, Location = Point(85, 126))
    let nudBookPrice = new NumericUpDown(Minimum = 0M, Maximum = 10000M, DecimalPlaces = 2, Increment = 5M, Value = 50M, Font = new Font("Segoe UI", 9f), Size = Size(125, 25), Location = Point(170, 122), Enabled = false)

    let btnUpdateBook = new Button(Text = "Save Edit", Size = Size(140, 32), Location = Point(10, 156), BackColor = primaryColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Enabled = false)
    let btnDeleteBook = new Button(Text = "Delete Book", Size = Size(140, 32), Location = Point(158, 156), BackColor = redBadge, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Enabled = false)
    let btnAddBook = new Button(Text = "+ Add as New Book", Size = Size(288, 32), Location = Point(10, 196), BackColor = greenBadge, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold))

    // ================= TAB 2: BORROWING HISTORY =================
    let pnlHistoryToolbar = new Panel(Dock = DockStyle.Top, Height = 58, BackColor = bgMain, Padding = Padding(16, 10, 16, 10))
    let txtHistorySearch = new TextBox(PlaceholderText = "Filter by customer name, phone, or book...", Font = new Font("Segoe UI", 10f), Size = Size(250, 30), Location = Point(16, 14))
    let cmbHistoryStatus = new ComboBox(DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10f), Size = Size(140, 30), Location = Point(276, 14))
    let btnReturnFromHistory = new Button(Text = "Mark Returned", Size = Size(135, 31), Location = Point(426, 13), BackColor = amberBadge, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Enabled = false)
    let btnEditHistory = new Button(Text = "Edit Record", Size = Size(115, 31), Location = Point(570, 13), BackColor = primaryColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Visible = isAdmin, Enabled = false)
    let btnDeleteHistory = new Button(Text = "Delete Record", Size = Size(125, 31), Location = Point(693, 13), BackColor = redBadge, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Visible = isAdmin, Enabled = false)
    let lblHistoryStats = new Label(Text = "Active: 0 | Overdue: 0 | Returned: 0", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(835, 19))

    let pnlHistoryBody = new Panel(Dock = DockStyle.Fill, BackColor = bgMain, Padding = Padding(16, 4, 16, 16))
    let dgvHistory = new DataGridView(
        Dock = DockStyle.Fill,
        BackgroundColor = bgCard,
        BorderStyle = BorderStyle.None,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        EnableHeadersVisualStyles = false,
        Font = new Font("Segoe UI", 9.5f)
    )

    let styleGrid (dgv: DataGridView) =
        dgv.ColumnHeadersDefaultCellStyle.BackColor <- Color.FromArgb(241, 245, 249)
        dgv.ColumnHeadersDefaultCellStyle.ForeColor <- textDark
        dgv.ColumnHeadersDefaultCellStyle.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
        dgv.ColumnHeadersHeight <- 38
        dgv.RowTemplate.Height <- 34
        dgv.DefaultCellStyle.SelectionBackColor <- Color.FromArgb(219, 234, 254)
        dgv.DefaultCellStyle.SelectionForeColor <- textDark
        dgv.GridColor <- Color.FromArgb(226, 232, 240)

    let updateDuePreview () =
        let due = DateTime.Now.AddDays(float nudDays.Value)
        let dueText = due.ToString("yyyy-MM-dd")
        lblDuePreview.Text <- $"Due: {dueText}"

    do
        this.Text <- $"Library Management System - {currentUser.Role} Desk"
        this.Size <- Size(1280, 800)
        this.MinimumSize <- Size(1120, 700)
        this.StartPosition <- FormStartPosition.CenterScreen
        this.BackColor <- bgMain

        btnRefresh.FlatAppearance.BorderSize <- 0
        btnLogout.FlatAppearance.BorderSize <- 0
        btnSearch.FlatAppearance.BorderSize <- 0
        btnLend.FlatAppearance.BorderSize <- 0
        btnVerifyStripe.FlatAppearance.BorderSize <- 0
        btnReturn.FlatAppearance.BorderSize <- 0
        btnUpdateBook.FlatAppearance.BorderSize <- 0
        btnDeleteBook.FlatAppearance.BorderSize <- 0
        btnAddBook.FlatAppearance.BorderSize <- 0
        btnReturnFromHistory.FlatAppearance.BorderSize <- 0
        btnEditHistory.FlatAppearance.BorderSize <- 0
        btnDeleteHistory.FlatAppearance.BorderSize <- 0

        cmbGenre.Items.Add("All Genres") |> ignore
        cmbGenre.SelectedIndex <- 0

        cmbStatusFilter.Items.AddRange([| "All Statuses" :> obj; "Available" :> obj; "Borrowed" :> obj |])
        cmbStatusFilter.SelectedIndex <- 0

        cmbHistoryStatus.Items.AddRange([| "All Records" :> obj; "Active" :> obj; "Overdue" :> obj; "Returned" :> obj |])
        cmbHistoryStatus.SelectedIndex <- 0

        styleGrid dgvBooks
        styleGrid dgvHistory
        updateDuePreview ()

        pnlHeader.Controls.AddRange([| lblTitle :> Control; lblSubTitle :> Control; lblUserBadge :> Control; btnRefresh :> Control; btnLogout :> Control |])

        pnlToolbar.Controls.AddRange([|
            txtSearch :> Control; cmbGenre :> Control; cmbStatusFilter :> Control
            btnSearch :> Control; btnClear :> Control
            lblTotalBadge :> Control; lblAvailBadge :> Control; lblBorrowedBadge :> Control
        |])

        pnlCheckout.Controls.AddRange([|
            lblCheckoutHeader :> Control; txtCustName :> Control; txtCustPhone :> Control
            lblDays :> Control; nudDays :> Control; lblDuePreview :> Control
            lblPayMethod :> Control; cmbPayMethod :> Control
            btnLend :> Control; btnVerifyStripe :> Control; btnReturn :> Control
        |])

        pnlAdminBook.Controls.AddRange([|
            lblAdminBookHeader :> Control; txtBookTitle :> Control; txtBookAuthor :> Control
            txtBookGenre :> Control; chkIsFree :> Control; lblBookPrice :> Control
            nudBookPrice :> Control; btnUpdateBook :> Control; btnDeleteBook :> Control; btnAddBook :> Control
        |])

        pnlSide.Controls.AddRange([|
            lblSideHeader :> Control; lblDetailTitle :> Control; lblDetailMeta :> Control
            lblDetailPrice :> Control; lblDetailStatus :> Control; lblDetailCurrent :> Control
            pnlCheckout :> Control; lblFeedback :> Control; pnlAdminBook :> Control
        |])

        pnlGridContainer.Controls.Add(dgvBooks)
        let spacer = new Panel(Dock = DockStyle.Right, Width = 14, BackColor = bgMain)
        pnlCatalogBody.Controls.AddRange([| pnlGridContainer :> Control; spacer :> Control; pnlSide :> Control |])
        tabCatalog.Controls.AddRange([| pnlCatalogBody :> Control; pnlToolbar :> Control |])

        pnlHistoryToolbar.Controls.AddRange([|
            txtHistorySearch :> Control; cmbHistoryStatus :> Control
            btnReturnFromHistory :> Control; btnEditHistory :> Control; btnDeleteHistory :> Control; lblHistoryStats :> Control
        |])
        pnlHistoryBody.Controls.Add(dgvHistory)
        tabHistory.Controls.AddRange([| pnlHistoryBody :> Control; pnlHistoryToolbar :> Control |])

        tabMain.TabPages.Add(tabCatalog)
        tabMain.TabPages.Add(tabHistory)
        this.Controls.AddRange([| tabMain :> Control; pnlHeader :> Control |])

        // Events
        this.Load.Add(fun _ ->
            this.LoadBooksAsync() |> ignore
            this.LoadHistoryAsync() |> ignore
        )
        btnRefresh.Click.Add(fun _ ->
            this.LoadBooksAsync() |> ignore
            this.LoadHistoryAsync() |> ignore
        )
        btnLogout.Click.Add(fun _ ->
            isLoggingOut <- true
            this.Close()
        )
        nudDays.ValueChanged.Add(fun _ -> updateDuePreview ())
        chkIsFree.CheckedChanged.Add(fun _ ->
            nudBookPrice.Enabled <- not chkIsFree.Checked
            chkIsFree.ForeColor <- if chkIsFree.Checked then greenBadge else textMuted
        )
        cmbPayMethod.SelectedIndexChanged.Add(fun _ -> this.UpdateLendButtonAppearance())
        btnSearch.Click.Add(fun _ -> this.LoadBooksAsync() |> ignore)
        btnClear.Click.Add(fun _ ->
            txtSearch.Text <- ""
            isUpdatingDropdowns <- true
            if cmbGenre.Items.Count > 0 then cmbGenre.SelectedIndex <- 0
            if cmbStatusFilter.Items.Count > 0 then cmbStatusFilter.SelectedIndex <- 0
            isUpdatingDropdowns <- false
            this.LoadBooksAsync() |> ignore
        )
        cmbGenre.SelectedIndexChanged.Add(fun _ -> if not isUpdatingDropdowns then this.LoadBooksAsync() |> ignore)
        cmbStatusFilter.SelectedIndexChanged.Add(fun _ -> if not isUpdatingDropdowns then this.ApplyCatalogFiltersAndBind())
        txtSearch.KeyDown.Add(fun e ->
            if e.KeyCode = Keys.Enter then
                e.SuppressKeyPress <- true
                this.LoadBooksAsync() |> ignore
        )
        dgvBooks.SelectionChanged.Add(fun _ -> this.OnBookRowSelected())
        dgvBooks.CellFormatting.Add(fun e -> this.OnBookCellFormatting(e))
        btnLend.Click.Add(fun _ -> this.ProcessLendAsync() |> ignore)
        btnVerifyStripe.Click.Add(fun _ -> this.ConfirmStripeAsync() |> ignore)
        btnReturn.Click.Add(fun _ -> this.ReturnSelectedBookAsync() |> ignore)

        btnAddBook.Click.Add(fun _ -> this.CreateBookAsync() |> ignore)
        btnUpdateBook.Click.Add(fun _ -> this.UpdateSelectedBookAsync() |> ignore)
        btnDeleteBook.Click.Add(fun _ -> this.DeleteSelectedBookAsync() |> ignore)

        txtHistorySearch.TextChanged.Add(fun _ -> this.ApplyHistoryFilterAndBind())
        cmbHistoryStatus.SelectedIndexChanged.Add(fun _ -> this.ApplyHistoryFilterAndBind())
        dgvHistory.SelectionChanged.Add(fun _ -> this.OnHistoryRowSelected())
        dgvHistory.CellFormatting.Add(fun e -> this.OnHistoryCellFormatting(e))
        btnReturnFromHistory.Click.Add(fun _ -> this.ReturnFromHistoryAsync() |> ignore)
        btnEditHistory.Click.Add(fun _ -> this.EditHistoryDialogAsync() |> ignore)
        btnDeleteHistory.Click.Add(fun _ -> this.DeleteHistoryAsync() |> ignore)

    member _.IsLoggingOut = isLoggingOut

    member private this.UpdateLendButtonAppearance() =
        if cmbPayMethod.SelectedItem <> null then
            let choice = cmbPayMethod.SelectedItem.ToString()
            if choice.StartsWith("Visa") then
                btnLend.Text <- "Open Stripe Payment Link"
                btnLend.BackColor <- stripePurple
            else
                btnLend.Text <- "Confirm & Lend Book"
                btnLend.BackColor <- greenBadge

    member private this.UpdateStats(books: BookDto list) =
        let total = books.Length
        let available = books |> List.filter (fun b -> b.Status = "Available") |> List.length
        let borrowed = books |> List.filter (fun b -> b.Status = "Borrowed") |> List.length
        lblTotalBadge.Text <- $"Total: {total}"
        lblAvailBadge.Text <- $"Available: {available}"
        lblBorrowedBadge.Text <- $"Borrowed: {borrowed}"

    member private this.UpdateGenresDropdown(books: BookDto list) =
        let currentSelection = if cmbGenre.SelectedItem <> null then cmbGenre.SelectedItem.ToString() else "All Genres"
        if currentSelection = "All Genres" then
            isUpdatingDropdowns <- true
            let distinctGenres =
                books
                |> List.map (fun b -> b.Genre)
                |> List.filter (fun g -> not (String.IsNullOrWhiteSpace(g)))
                |> List.distinct
                |> List.sort
            cmbGenre.Items.Clear()
            cmbGenre.Items.Add("All Genres") |> ignore
            for g in distinctGenres do
                cmbGenre.Items.Add(g) |> ignore
            cmbGenre.SelectedIndex <- 0
            isUpdatingDropdowns <- false

    member private this.ApplyCatalogFiltersAndBind() =
        let statusChoice = if cmbStatusFilter.SelectedItem <> null then cmbStatusFilter.SelectedItem.ToString() else "All Statuses"
        let filtered =
            match statusChoice with
            | "Available" -> allFetchedBooks |> List.filter (fun b -> b.Status = "Available")
            | "Borrowed" -> allFetchedBooks |> List.filter (fun b -> b.Status = "Borrowed")
            | _ -> allFetchedBooks

        dgvBooks.DataSource <- null
        dgvBooks.DataSource <- ResizeArray<BookDto>(filtered)
        if dgvBooks.Columns.Contains("Id") then dgvBooks.Columns.["Id"].FillWeight <- 28f
        if dgvBooks.Columns.Contains("IsFree") then dgvBooks.Columns.["IsFree"].Visible <- false
        if dgvBooks.Columns.Contains("PriceValue") then dgvBooks.Columns.["PriceValue"].Visible <- false
        if filtered.IsEmpty then this.UpdateSidePanel(None)

    member private this.UpdateSidePanel(bookOpt: BookDto option) =
        selectedBook <- bookOpt
        pendingStripeSessionId <- None
        btnVerifyStripe.Visible <- false
        btnReturn.Visible <- true

        match bookOpt with
        | None ->
            lblDetailTitle.Text <- "Select a book from the catalog"
            lblDetailMeta.Text <- "Author: —  |  Genre: —"
            lblDetailPrice.Text <- "Rental Price: —"
            lblDetailPrice.ForeColor <- textDark
            lblDetailStatus.Text <- "Status: —"
            lblDetailStatus.ForeColor <- textDark
            lblDetailCurrent.Text <- "Borrower: —"
            cmbPayMethod.Items.Clear()
            btnLend.Enabled <- false
            btnReturn.Enabled <- false
            btnUpdateBook.Enabled <- false
            btnDeleteBook.Enabled <- false
        | Some b ->
            lblDetailTitle.Text <- $"#{b.Id} - {b.Title}"
            lblDetailMeta.Text <- $"Author: {b.Author}  |  Genre: {b.Genre}"
            lblDetailPrice.Text <- $"Rental Price: {b.Price}"
            lblDetailPrice.ForeColor <- if b.IsFree then greenBadge else primaryColor
            lblDetailStatus.Text <- $"Status: {b.Status}"
            lblDetailStatus.ForeColor <- if b.Status = "Available" then greenBadge else amberBadge

            // Pre-fill Admin Edit inputs with selected book
            txtBookTitle.Text <- b.Title
            txtBookAuthor.Text <- b.Author
            txtBookGenre.Text <- b.Genre
            chkIsFree.Checked <- b.IsFree
            nudBookPrice.Value <- if b.PriceValue > 0M then b.PriceValue else 50M
            btnUpdateBook.Enabled <- isAdmin
            btnDeleteBook.Enabled <- isAdmin

            if b.Status = "Available" then
                lblDetailCurrent.Text <- "Available on shelf"
                cmbPayMethod.Items.Clear()
                if b.IsFree then
                    cmbPayMethod.Items.Add("Free (0.00 EGP)") |> ignore
                else
                    cmbPayMethod.Items.Add($"Cash ({b.Price})") |> ignore
                    cmbPayMethod.Items.Add($"Visa / Stripe ({b.Price})") |> ignore
                cmbPayMethod.SelectedIndex <- 0
                this.UpdateLendButtonAppearance()
                btnLend.Enabled <- true
                btnReturn.Enabled <- false
            else
                lblDetailCurrent.Text <- $"With: {b.Borrower} ({b.BorrowerPhone})\nDue Date: {b.DueDate}"
                cmbPayMethod.Items.Clear()
                btnLend.Enabled <- false
                btnReturn.Enabled <- true

    member private this.OnBookRowSelected() =
        if dgvBooks.SelectedRows.Count > 0 then
            match dgvBooks.SelectedRows.[0].DataBoundItem with
            | :? BookDto as book -> this.UpdateSidePanel(Some book)
            | _ -> this.UpdateSidePanel(None)
        else
            this.UpdateSidePanel(None)

    member private this.OnBookCellFormatting(e: DataGridViewCellFormattingEventArgs) =
        if e.RowIndex >= 0 && e.Value <> null then
            let colName = dgvBooks.Columns.[e.ColumnIndex].Name
            let s = e.Value.ToString()
            if colName = "Status" then
                e.CellStyle.ForeColor <- if s = "Available" then greenBadge else amberBadge
                e.CellStyle.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
            elif colName = "Price" then
                e.CellStyle.ForeColor <- if s = "Free" then greenBadge else primaryColor
                e.CellStyle.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)

    member private this.LoadBooksAsync() =
        task {
            let searchOpt = if String.IsNullOrWhiteSpace(txtSearch.Text) then None else Some txtSearch.Text
            let genreOpt = if cmbGenre.SelectedItem <> null then Some (cmbGenre.SelectedItem.ToString()) else None
            let! res = api.GetBooksAsync(searchOpt, genreOpt)
            match res with
            | Ok (books: BookDto list) ->
                allFetchedBooks <- books
                this.UpdateStats(books)
                this.UpdateGenresDropdown(books)
                this.ApplyCatalogFiltersAndBind()
            | Error err ->
                lblFeedback.ForeColor <- Color.Crimson
                lblFeedback.Text <- err
        }

    member private this.ProcessLendAsync() =
        task {
            match selectedBook with
            | None -> ()
            | Some book ->
                if String.IsNullOrWhiteSpace(txtCustName.Text) || String.IsNullOrWhiteSpace(txtCustPhone.Text) then
                    lblFeedback.ForeColor <- Color.Crimson
                    lblFeedback.Text <- "Enter customer name and phone number."
                else
                    let choice = if cmbPayMethod.SelectedItem <> null then cmbPayMethod.SelectedItem.ToString() else "Free"
                    let days = int nudDays.Value
                    btnLend.Enabled <- false

                    if choice.StartsWith("Visa") then
                        let dto : CreateStripeCheckoutDto = {
                            BookId = book.Id
                            CustomerName = txtCustName.Text.Trim()
                            CustomerPhone = txtCustPhone.Text.Trim()
                            AllowedDays = days
                        }
                        let! res = api.CreateStripeCheckoutAsync(dto)
                        btnLend.Enabled <- true
                        match res with
                        | Ok (checkout: StripeCheckoutResponseDto) ->
                            pendingStripeSessionId <- Some checkout.SessionId
                            btnReturn.Visible <- false
                            btnVerifyStripe.Visible <- true
                            lblFeedback.ForeColor <- stripePurple
                            lblFeedback.Text <- "Browser opened. Complete payment then click Verify."
                            Process.Start(ProcessStartInfo(checkout.CheckoutUrl, UseShellExecute = true)) |> ignore
                        | Error err ->
                            lblFeedback.ForeColor <- Color.Crimson
                            lblFeedback.Text <- err
                    else
                        let methodStr = if book.IsFree then "Free" else "Cash"
                        let dto : BorrowBookDto = {
                            BookId = book.Id
                            CustomerName = txtCustName.Text.Trim()
                            CustomerPhone = txtCustPhone.Text.Trim()
                            AllowedDays = days
                            PaymentMethod = methodStr
                        }
                        let! res = api.BorrowBookAsync(dto)
                        match res with
                        | Ok _ ->
                            txtCustName.Text <- ""
                            txtCustPhone.Text <- ""
                            lblFeedback.ForeColor <- greenBadge
                            lblFeedback.Text <- $"Lent '{book.Title}' ({methodStr})."
                            do! this.LoadBooksAsync()
                            do! this.LoadHistoryAsync()
                        | Error err ->
                            lblFeedback.ForeColor <- Color.Crimson
                            lblFeedback.Text <- err
                            btnLend.Enabled <- true
        }

    member private this.ConfirmStripeAsync() =
        task {
            match selectedBook, pendingStripeSessionId with
            | Some book, Some sessionId ->
                btnVerifyStripe.Enabled <- false
                let dto : ConfirmStripeBorrowDto = {
                    SessionId = sessionId
                    BookId = book.Id
                    CustomerName = txtCustName.Text.Trim()
                    CustomerPhone = txtCustPhone.Text.Trim()
                    AllowedDays = int nudDays.Value
                }
                let! res = api.ConfirmStripeBorrowAsync(dto)
                btnVerifyStripe.Enabled <- true
                match res with
                | Ok _ ->
                    pendingStripeSessionId <- None
                    btnVerifyStripe.Visible <- false
                    btnReturn.Visible <- true
                    txtCustName.Text <- ""
                    txtCustPhone.Text <- ""
                    lblFeedback.ForeColor <- greenBadge
                    lblFeedback.Text <- $"Stripe payment verified! Lent '{book.Title}'."
                    do! this.LoadBooksAsync()
                    do! this.LoadHistoryAsync()
                | Error err ->
                    lblFeedback.ForeColor <- Color.Crimson
                    lblFeedback.Text <- err
            | _ -> ()
        }

    member private this.ReturnSelectedBookAsync() =
        task {
            match selectedBook with
            | Some book ->
                btnReturn.Enabled <- false
                let! res = api.ReturnBookAsync(book.Id)
                match res with
                | Ok _ ->
                    lblFeedback.ForeColor <- greenBadge
                    lblFeedback.Text <- $"Returned '{book.Title}' to shelf."
                    do! this.LoadBooksAsync()
                    do! this.LoadHistoryAsync()
                | Error err ->
                    lblFeedback.ForeColor <- Color.Crimson
                    lblFeedback.Text <- err
                    btnReturn.Enabled <- true
            | None -> ()
        }

    member private this.CreateBookAsync() =
        task {
            if String.IsNullOrWhiteSpace(txtBookTitle.Text) || String.IsNullOrWhiteSpace(txtBookAuthor.Text) then
                lblFeedback.ForeColor <- Color.Crimson
                lblFeedback.Text <- "Book title and author are required."
            elif not chkIsFree.Checked && nudBookPrice.Value <= 0M then
                lblFeedback.ForeColor <- Color.Crimson
                lblFeedback.Text <- "Price must be greater than 0."
            else
                btnAddBook.Enabled <- false
                let dto : CreateBookDto = {
                    Title = txtBookTitle.Text.Trim()
                    Author = txtBookAuthor.Text.Trim()
                    Genre = if String.IsNullOrWhiteSpace(txtBookGenre.Text) then "General" else txtBookGenre.Text.Trim()
                    IsFree = chkIsFree.Checked
                    Price = if chkIsFree.Checked then 0M else nudBookPrice.Value
                }
                let! res = api.CreateBookAsync(dto)
                btnAddBook.Enabled <- true
                match res with
                | Ok (created: BookDto) ->
                    lblFeedback.ForeColor <- greenBadge
                    lblFeedback.Text <- $"Added new book '{created.Title}'."
                    do! this.LoadBooksAsync()
                | Error err ->
                    lblFeedback.ForeColor <- Color.Crimson
                    lblFeedback.Text <- err
        }

    member private this.UpdateSelectedBookAsync() =
        task {
            match selectedBook with
            | None -> ()
            | Some book ->
                if String.IsNullOrWhiteSpace(txtBookTitle.Text) || String.IsNullOrWhiteSpace(txtBookAuthor.Text) then
                    lblFeedback.ForeColor <- Color.Crimson
                    lblFeedback.Text <- "Book title and author are required."
                elif not chkIsFree.Checked && nudBookPrice.Value <= 0M then
                    lblFeedback.ForeColor <- Color.Crimson
                    lblFeedback.Text <- "Price must be greater than 0."
                else
                    btnUpdateBook.Enabled <- false
                    let dto : UpdateBookDto = {
                        Title = txtBookTitle.Text.Trim()
                        Author = txtBookAuthor.Text.Trim()
                        Genre = if String.IsNullOrWhiteSpace(txtBookGenre.Text) then "General" else txtBookGenre.Text.Trim()
                        IsFree = chkIsFree.Checked
                        Price = if chkIsFree.Checked then 0M else nudBookPrice.Value
                    }
                    let! res = api.UpdateBookAsync(book.Id, dto)
                    btnUpdateBook.Enabled <- true
                    match res with
                    | Ok (updated: BookDto) ->
                        lblFeedback.ForeColor <- primaryColor
                        lblFeedback.Text <- $"Updated book #{updated.Id} '{updated.Title}'."
                        do! this.LoadBooksAsync()
                        do! this.LoadHistoryAsync()
                    | Error err ->
                        lblFeedback.ForeColor <- Color.Crimson
                        lblFeedback.Text <- err
        }

    member private this.DeleteSelectedBookAsync() =
        task {
            match selectedBook with
            | None -> ()
            | Some book ->
                let confirm = MessageBox.Show($"Are you sure you want to permanently delete '{book.Title}'?", "Confirm Delete Book", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                if confirm = DialogResult.Yes then
                    btnDeleteBook.Enabled <- false
                    let! res = api.DeleteBookAsync(book.Id)
                    match res with
                    | Ok () ->
                        lblFeedback.ForeColor <- redBadge
                        lblFeedback.Text <- $"Deleted book '{book.Title}'."
                        do! this.LoadBooksAsync()
                        do! this.LoadHistoryAsync()
                    | Error err ->
                        btnDeleteBook.Enabled <- true
                        lblFeedback.ForeColor <- Color.Crimson
                        lblFeedback.Text <- err
        }

    // ================= HISTORY LOGIC =================
    member private this.LoadHistoryAsync() =
        task {
            let! res = api.GetAllBorrowingsAsync()
            match res with
            | Ok (list: BorrowingDto list) ->
                allFetchedHistory <- list
                let active = list |> List.filter (fun x -> x.Status = "Active") |> List.length
                let overdue = list |> List.filter (fun x -> x.Status = "Overdue") |> List.length
                let returned = list |> List.filter (fun x -> x.Status = "Returned") |> List.length
                lblHistoryStats.Text <- $"Active: {active}  |  Overdue: {overdue}  |  Returned: {returned}"
                this.ApplyHistoryFilterAndBind()
            | Error err ->
                lblFeedback.ForeColor <- Color.Crimson
                lblFeedback.Text <- err
        }

    member private this.ApplyHistoryFilterAndBind() =
        let statusChoice = if cmbHistoryStatus.SelectedItem <> null then cmbHistoryStatus.SelectedItem.ToString() else "All Records"
        let q = txtHistorySearch.Text.Trim()

        let filtered =
            allFetchedHistory
            |> List.filter (fun x ->
                let matchStatus =
                    match statusChoice with
                    | "Active" -> x.Status = "Active"
                    | "Overdue" -> x.Status = "Overdue"
                    | "Returned" -> x.Status = "Returned"
                    | _ -> true
                let matchText =
                    if String.IsNullOrWhiteSpace(q) then true
                    else
                        x.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        x.CustomerPhone.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        x.BookTitle.Contains(q, StringComparison.OrdinalIgnoreCase)
                matchStatus && matchText
            )

        dgvHistory.DataSource <- null
        dgvHistory.DataSource <- ResizeArray<BorrowingDto>(filtered)
        if dgvHistory.Columns.Contains("Id") then dgvHistory.Columns.["Id"].FillWeight <- 28f
        if dgvHistory.Columns.Contains("BookId") then dgvHistory.Columns.["BookId"].Visible <- false
        btnReturnFromHistory.Enabled <- false
        btnEditHistory.Enabled <- false
        btnDeleteHistory.Enabled <- false
        selectedHistory <- None

    member private this.OnHistoryRowSelected() =
        if dgvHistory.SelectedRows.Count > 0 then
            match dgvHistory.SelectedRows.[0].DataBoundItem with
            | :? BorrowingDto as br ->
                selectedHistory <- Some br
                btnReturnFromHistory.Enabled <- (br.Status = "Active" || br.Status = "Overdue")
                btnEditHistory.Enabled <- isAdmin
                btnDeleteHistory.Enabled <- isAdmin
            | _ ->
                selectedHistory <- None
                btnReturnFromHistory.Enabled <- false
                btnEditHistory.Enabled <- false
                btnDeleteHistory.Enabled <- false
        else
            selectedHistory <- None
            btnReturnFromHistory.Enabled <- false
            btnEditHistory.Enabled <- false
            btnDeleteHistory.Enabled <- false

    member private this.OnHistoryCellFormatting(e: DataGridViewCellFormattingEventArgs) =
        if e.RowIndex >= 0 && e.Value <> null then
            let colName = dgvHistory.Columns.[e.ColumnIndex].Name
            let s = e.Value.ToString()
            if colName = "Status" then
                e.CellStyle.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
                if s = "Active" then e.CellStyle.ForeColor <- amberBadge
                elif s = "Overdue" then e.CellStyle.ForeColor <- redBadge
                elif s = "Returned" then e.CellStyle.ForeColor <- greenBadge
            elif colName = "PaymentMethod" then
                e.CellStyle.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
                if s = "Stripe" then e.CellStyle.ForeColor <- stripePurple
                elif s = "Cash" then e.CellStyle.ForeColor <- primaryColor
                else e.CellStyle.ForeColor <- greenBadge

    member private this.ReturnFromHistoryAsync() =
        task {
            match selectedHistory with
            | Some br when br.Status = "Active" || br.Status = "Overdue" ->
                btnReturnFromHistory.Enabled <- false
                let! res = api.ReturnBookAsync(br.BookId)
                match res with
                | Ok _ ->
                    do! this.LoadBooksAsync()
                    do! this.LoadHistoryAsync()
                | Error err ->
                    MessageBox.Show(err, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error) |> ignore
                    btnReturnFromHistory.Enabled <- true
            | _ -> ()
        }

    member private this.EditHistoryDialogAsync() =
        task {
            match selectedHistory with
            | None -> ()
            | Some br ->
                use dlg = new Form(Text = $"Edit Borrowing Record #{br.Id}", Size = Size(380, 270), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false)
                let lbl1 = new Label(Text = "Customer Name:", Location = Point(20, 20), AutoSize = true)
                let txtName = new TextBox(Text = br.CustomerName, Location = Point(20, 42), Size = Size(320, 26))
                let lbl2 = new Label(Text = "Customer Phone:", Location = Point(20, 78), AutoSize = true)
                let txtPhone = new TextBox(Text = br.CustomerPhone, Location = Point(20, 100), Size = Size(320, 26))
                let lbl3 = new Label(Text = "Allowed Days:", Location = Point(20, 136), AutoSize = true)
                let nudEditDays = new NumericUpDown(Minimum = 1M, Maximum = 90M, Value = decimal br.AllowedDays, Location = Point(120, 134), Size = Size(80, 26))
                let btnSave = new Button(Text = "Save Changes", DialogResult = DialogResult.OK, Location = Point(130, 180), Size = Size(100, 32), BackColor = primaryColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat)
                let btnCancel = new Button(Text = "Cancel", DialogResult = DialogResult.Cancel, Location = Point(240, 180), Size = Size(100, 32))
                dlg.Controls.AddRange([| lbl1 :> Control; txtName :> Control; lbl2 :> Control; txtPhone :> Control; lbl3 :> Control; nudEditDays :> Control; btnSave :> Control; btnCancel :> Control |])
                dlg.AcceptButton <- btnSave
                dlg.CancelButton <- btnCancel

                if dlg.ShowDialog(this) = DialogResult.OK then
                    let dto : UpdateBorrowingDto = {
                        CustomerName = txtName.Text.Trim()
                        CustomerPhone = txtPhone.Text.Trim()
                        AllowedDays = int nudEditDays.Value
                    }
                    let! res = api.UpdateBorrowingAsync(br.Id, dto)
                    match res with
                    | Ok _ ->
                        do! this.LoadBooksAsync()
                        do! this.LoadHistoryAsync()
                    | Error err ->
                        MessageBox.Show(err, "Update Failed", MessageBoxButtons.OK, MessageBoxIcon.Error) |> ignore
        }

    member private this.DeleteHistoryAsync() =
        task {
            match selectedHistory with
            | None -> ()
            | Some br ->
                let confirm = MessageBox.Show($"Delete history record #{br.Id} for '{br.CustomerName}'?\n(If active, the book will be marked Available again.)", "Confirm Delete Record", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                if confirm = DialogResult.Yes then
                    let! res = api.DeleteBorrowingAsync(br.Id)
                    match res with
                    | Ok () ->
                        do! this.LoadBooksAsync()
                        do! this.LoadHistoryAsync()
                    | Error err ->
                        MessageBox.Show(err, "Delete Failed", MessageBoxButtons.OK, MessageBoxIcon.Error) |> ignore
        }