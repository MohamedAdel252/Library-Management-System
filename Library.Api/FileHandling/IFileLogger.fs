
namespace Library.Api.FileHandling

type IFileLogger =
    abstract member Log: level: string * action: string * details: string -> unit
    abstract member GetLogFiles: unit -> string list
    abstract member SearchLogs: searchTerm: string -> string list
