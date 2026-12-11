namespace Library.Desktop

open System
open System.Windows.Forms

module Program =
    [<STAThread>]
    [<EntryPoint>]
    let main _ =
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(false)
        Application.SetHighDpiMode(HighDpiMode.SystemAware) |> ignore

        let mutable keepRunning = true
        while keepRunning do
            use loginForm = new LoginForm()
            if loginForm.ShowDialog() = DialogResult.OK then
                match loginForm.AuthenticatedUser with
                | Some user ->
                    use mainForm = new MainForm(user)
                    Application.Run(mainForm)
                    keepRunning <- mainForm.IsLoggingOut
                | None ->
                    keepRunning <- false
            else
                keepRunning <- false
        0