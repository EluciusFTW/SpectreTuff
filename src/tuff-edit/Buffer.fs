module TuffEdit.Buffer

open System

type Buffer = {
  Lines: string array
  Row: int
  Col: int
  /// The column vertical moves aim for, so moving through a short line doesn't lose it.
  Goal: int
  /// Line ending found when loading, written back on save.
  Newline: string
  /// Whether the text ends with a line ending; like vim, it doesn't show as an extra empty line.
  FinalNewline: bool
}

let empty = {
  Lines = [| "" |]
  Row = 0
  Col = 0
  Goal = 0
  Newline = "\n"
  FinalNewline = false
}

let ofText (text: string) =
  let newline =
    match text.Contains "\r\n" with
    | true -> "\r\n"
    | false -> "\n"

  let text = text.Replace("\r\n", "\n")
  let final = text.EndsWith '\n'

  let content =
    match final with
    | true -> text.Substring(0, text.Length - 1)
    | false -> text

  {
    empty with
        Lines = content.Split '\n'
        Newline = newline
        FinalNewline = final
  }

let toText buffer =
  let final =
    match buffer.FinalNewline with
    | true -> buffer.Newline
    | false -> ""

  String.Join(buffer.Newline, buffer.Lines) + final

let private line buffer =
  buffer.Lines[buffer.Row]

let private clamp lo hi =
  min hi >> max lo

/// Places the cursor, keeping it inside the text.
let moveTo row col buffer =
  let row = clamp 0 (buffer.Lines.Length - 1) row
  let col = clamp 0 buffer.Lines[row].Length col

  {
    buffer with
        Row = row
        Col = col
        Goal = col
  }

let moveVertically rows buffer =
  let row = clamp 0 (buffer.Lines.Length - 1) (buffer.Row + rows)

  {
    buffer with
        Row = row
        Col = min buffer.Goal buffer.Lines[row].Length
  }

/// Left/right wrap over line ends, like in most editors.
let moveHorizontally cols buffer =
  match buffer.Col + cols with
  | col when col < 0 && buffer.Row > 0 -> moveTo (buffer.Row - 1) Int32.MaxValue buffer
  | col when col > (line buffer).Length && buffer.Row < buffer.Lines.Length - 1 -> moveTo (buffer.Row + 1) 0 buffer
  | col -> moveTo buffer.Row col buffer

/// Moves within the line only, as normal mode does.
let moveInLine cols buffer =
  moveTo buffer.Row (buffer.Col + cols) buffer

/// In normal mode the cursor sits on a character, never past the end of the line.
let onCharacter buffer = {
  buffer with
      Col = max 0 (min buffer.Col ((line buffer).Length - 1))
}

let home buffer =
  // First press goes to the indentation, the next one to column 0.
  let indent = (line buffer).Length - (line buffer).TrimStart().Length

  match buffer.Col = indent with
  | true -> moveTo buffer.Row 0 buffer
  | false -> moveTo buffer.Row indent buffer

let lineEnd buffer =
  moveTo buffer.Row Int32.MaxValue buffer

let private setLine text buffer = {
  buffer with
      Lines = Array.updateAt buffer.Row text buffer.Lines
}

let insert text buffer =
  buffer
  |> setLine ((line buffer).Insert(buffer.Col, text))
  |> moveTo buffer.Row (buffer.Col + text.Length)

/// Splits the line at the cursor; the new line keeps the indentation of the old one.
let newline buffer =
  let current = line buffer
  let before, after = current.Substring(0, buffer.Col), current.Substring buffer.Col
  let indent = before.Substring(0, before.Length - before.TrimStart().Length)

  {
    buffer with
        Lines =
          buffer.Lines
          |> Array.updateAt buffer.Row before
          |> Array.insertAt (buffer.Row + 1) (indent + after)
  }
  |> moveTo (buffer.Row + 1) indent.Length

let private joinWithNext buffer = {
  buffer with
      Lines =
        buffer.Lines
        |> Array.updateAt buffer.Row (buffer.Lines[buffer.Row] + buffer.Lines[buffer.Row + 1])
        |> Array.removeAt (buffer.Row + 1)
}

let backspace buffer =
  match buffer.Row, buffer.Col with
  | 0, 0 -> buffer
  | row, 0 ->
    let col = buffer.Lines[row - 1].Length
    buffer |> moveTo (row - 1) col |> joinWithNext |> moveTo (row - 1) col
  | row, col -> buffer |> setLine ((line buffer).Remove(col - 1, 1)) |> moveTo row (col - 1)

let delete buffer =
  match buffer.Col = (line buffer).Length with
  | true when buffer.Row = buffer.Lines.Length - 1 -> buffer
  | true -> joinWithNext buffer
  | false -> buffer |> setLine ((line buffer).Remove(buffer.Col, 1))
