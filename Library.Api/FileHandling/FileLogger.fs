namespace Library.Api.FileHandling

open System
open System.IO
open System.Text

type FileLogger() =

    let logDirectory =
        Path.Combine(Directory.GetCurrentDirectory(), "Logs")

    let runFileName =
        let now = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")
        $"log_{now}.txt"

    let logFile =
        Path.Combine(logDirectory, runFileName)

    let lockObject = obj()

    let writeLine (text: string) =
        lock lockObject (fun () ->
            try
                File.AppendAllText(logFile, text + Environment.NewLine, Encoding.UTF8)
            with ex ->
                Console.Error.WriteLine($"Logging failed: {ex.Message}")
        )

    do
        Directory.CreateDirectory(logDirectory) |> ignore
        let startHeader = DateTime.Now.ToString("dddd, yyyy-MM-dd HH:mm:ss")
        writeLine $"=== Session Started: {startHeader} ==="

    interface IFileLogger with
        member _.Log(level, action, details) =
            let timestamp = DateTime.Now.ToString("dddd, yyyy-MM-dd HH:mm:ss")
            writeLine $"[{timestamp}] {level} | {action} | {details}"

        member _.GetLogFiles() =
            if Directory.Exists(logDirectory) then
                Directory.GetFiles(logDirectory, "*.txt")
                |> Array.map Path.GetFileName
                |> Array.toList
            else
                []

        member _.SearchLogs(searchTerm: string) =
            if not (Directory.Exists(logDirectory)) then
                []
            else
                Directory.GetFiles(logDirectory, "*.txt")
                |> Array.toList
                |> List.collect (fun filePath ->
                    try
                        use reader = new StreamReader(filePath, Encoding.UTF8)
                        let results = ResizeArray<string>()
                        while not reader.EndOfStream do
                            let line = reader.ReadLine()
                            if not (isNull line) && line.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) then
                                results.Add($"{Path.GetFileName(filePath)}: {line}")
                        Seq.toList results
                    with ex ->
                        [ $"Error reading {Path.GetFileName(filePath)}: {ex.Message}" ]
                )