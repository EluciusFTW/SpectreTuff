module TuffEdit.Model

open System
open System.IO
open TuffEdit.Buffer

type Focus =
  | Editor
  | Tree

type Mode =
  | Normal
  | Insert
  /// Typing a `:` command; holds the text after the colon.
  | Command of string
  /// Showing the popup with all keys.
  | Help

type Movement =
  | Left
  | Right
  | Up
  | Down
  | LineStart
  | LineEnd
  | PageUp
  | PageDown

type Edit =
  | Type of char
  | NewLine
  | Backspace
  | Delete
  | Indent

type CommandEdit =
  | Append of char
  | RemoveLast

type TreeAction =
  | Previous
  | Next
  | OpenSelected
  | Collapse

type Msg =
  | KeyPressed of ConsoleKeyInfo
  | Move of Movement
  | BeginInsert
  | Edit of Edit
  | LeaveInsert
  | BeginCommand
  | EditCommand of CommandEdit
  | RunCommand
  | CancelCommand
  | Execute of command: string
  | Browse of TreeAction
  | ShowKeys
  | CloseKeys
  | SwitchWindow
  | Open of path: string

type Model = {
  Tree: FileTree.Tree
  ShowTree: bool
  Focus: Focus
  Mode: Mode
  File: string option
  Buffer: Buffer
  Dirty: bool
  /// First visible row and column of the editor.
  Top: int
  Left: int
  Status: string
  IsError: bool
  /// A message that would discard unsaved changes, sent once and waiting to be sent again.
  Armed: Msg option
}

let info text model = {
  model with
      Status = text
      IsError = false
}

let error text model = {
  model with
      Status = text
      IsError = true
}

/// Scrolls the editor so the cursor stays visible.
let scrolled model =
  let width, height = Viewport.editorSize model.ShowTree model.Buffer

  {
    model with
        Top = Viewport.scrollTo model.Buffer.Row height model.Top
        Left = Viewport.scrollTo model.Buffer.Col width model.Left
  }

let openFile path model =
  try
    let buffer = Buffer.ofText (File.ReadAllText path)

    {
      model with
          File = Some path
          Buffer = buffer
          Dirty = false
          Top = 0
          Left = 0
          Focus = Editor
          Mode = Normal
    }
    |> info (sprintf "\"%s\" %d lines" (Path.GetFileName path) buffer.Lines.Length)
  with
  | :? IOException
  | :? UnauthorizedAccessException as e -> model |> error e.Message

let save model =
  match model.File with
  | None -> Error "E32: No file name"
  | Some path ->
    try
      File.WriteAllText(path, Buffer.toText model.Buffer)

      { model with Dirty = false }
      |> info (sprintf "\"%s\" %dL written" (Path.GetFileName path) model.Buffer.Lines.Length)
      |> Ok
    with
    | :? IOException
    | :? UnauthorizedAccessException as e -> Error e.Message
