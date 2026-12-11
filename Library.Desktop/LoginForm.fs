namespace Library.Desktop

open System
open System.Drawing
open System.Windows.Forms
open Library.Shared

type LoginForm() as this =
    inherit Form()

    let api = LibraryApiClient("https://localhost:7288/")
    let mutable authUser : LoginResponseDto option = None

    let bgMain = Color.FromArgb(241, 245, 249)
    let primaryColor = Color.FromArgb(37, 99, 235)
    let textDark = Color.FromArgb(15, 23, 42)
    let textMuted = Color.FromArgb(100, 116, 139)

    let pnlCard = new Panel(Size = Size(520, 480), BackColor = Color.White)
    let lblTitle = new Label(Text = "Library Desk Sign In", Font = new Font("Segoe UI", 20f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(42, 34))
    let lblSub = new Label(Text = "Sign in with your Admin or Cashier credentials", Font = new Font("Segoe UI", 11f), ForeColor = textMuted, AutoSize = true, Location = Point(44, 76))

    let lblEmail = new Label(Text = "Email Address", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(44, 128))
    let txtEmail = new TextBox(Text = "admin@library.com", Font = new Font("Segoe UI", 12f), Size = Size(432, 34), Location = Point(44, 156))

    let lblPass = new Label(Text = "Password", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = textDark, AutoSize = true, Location = Point(44, 210))
    let txtPass = new TextBox(Text = "admin123", UseSystemPasswordChar = true, Font = new Font("Segoe UI", 12f), Size = Size(432, 34), Location = Point(44, 238))

    let btnLogin = new Button(Text = "Sign In to Desk", Size = Size(432, 46), Location = Point(44, 298), BackColor = primaryColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold))
    let lblError = new Label(Text = "", Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Color.Crimson, Size = Size(432, 28), Location = Point(44, 354))

    let btnFillAdmin = new Button(Text = "Quick Fill: Admin", Size = Size(208, 38), Location = Point(44, 396), BackColor = Color.FromArgb(238, 242, 255), ForeColor = primaryColor, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10f, FontStyle.Bold))
    let btnFillCashier = new Button(Text = "Quick Fill: Cashier", Size = Size(208, 38), Location = Point(268, 396), BackColor = Color.FromArgb(241, 245, 249), ForeColor = textDark, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10f, FontStyle.Bold))

    let centerCard () =
        pnlCard.Location <- Point(
            max 20 ((this.ClientSize.Width - pnlCard.Width) / 2),
            max 20 ((this.ClientSize.Height - pnlCard.Height) / 2)
        )

    do
        this.Text <- "Library Management System - Login"
        this.Size <- Size(760, 640)
        this.MinimumSize <- Size(600, 560)
        this.FormBorderStyle <- FormBorderStyle.Sizable
        this.MaximizeBox <- true
        this.StartPosition <- FormStartPosition.CenterScreen
        this.BackColor <- bgMain

        btnLogin.FlatAppearance.BorderSize <- 0
        btnFillAdmin.FlatAppearance.BorderSize <- 0
        btnFillCashier.FlatAppearance.BorderSize <- 0

        pnlCard.Controls.AddRange([|
            lblTitle :> Control; lblSub :> Control
            lblEmail :> Control; txtEmail :> Control
            lblPass :> Control; txtPass :> Control
            btnLogin :> Control; lblError :> Control
            btnFillAdmin :> Control; btnFillCashier :> Control
        |])
        this.Controls.Add(pnlCard)
        centerCard ()

        this.Resize.Add(fun _ -> centerCard ())

        btnFillAdmin.Click.Add(fun _ ->
            txtEmail.Text <- "admin@library.com"
            txtPass.Text <- "admin123"
            lblError.Text <- ""
        )
        btnFillCashier.Click.Add(fun _ ->
            txtEmail.Text <- "cashier@library.com"
            txtPass.Text <- "cashier123"
            lblError.Text <- ""
        )
        btnLogin.Click.Add(fun _ -> this.DoLoginAsync() |> ignore)
        txtPass.KeyDown.Add(fun e ->
            if e.KeyCode = Keys.Enter then
                e.SuppressKeyPress <- true
                this.DoLoginAsync() |> ignore
        )

    member _.AuthenticatedUser = authUser

    member private this.DoLoginAsync() =
        task {
            btnLogin.Enabled <- false
            lblError.ForeColor <- textMuted
            lblError.Text <- "Signing in..."
            let dto : LoginRequestDto = {
                Email = txtEmail.Text.Trim()
                Password = txtPass.Text
            }
            let! res = api.LoginAsync(dto)
            btnLogin.Enabled <- true
            match res with
            | Ok (user: LoginResponseDto) ->
                authUser <- Some user
                this.DialogResult <- DialogResult.OK
                this.Close()
            | Error err ->
                lblError.ForeColor <- Color.Crimson
                lblError.Text <- err
        }