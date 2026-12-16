/// The main panel: the buffer with line numbers and the cursor.
module internal TuffEdit.Views.EditorView

open System
open System.IO
open Spectre.Tui
open SpectreTuff
open TuffEdit.Buffer
open TuffEdit.Model
open TuffEdit.Viewport
open Theme

// One character per cell: tabs and other control characters would break the column math.
let private printable =
  String.map (fun c ->
    match Char.IsControl c with
    | true -> ' '
    | false -> c)

let private slice (text: string) start length =
  match start >= text.Length with
  | true -> ""
  | false -> text.Substring(start, min length (text.Length - start))

/// The visible part of the buffer, `width` x `height` cells, scrolled to `top`/`left`.
/// The cursor is drawn in `cursor`'s style, if any.
let private lines buffer cursor top left width height = [
  let gutter = gutterWidth buffer
  let textWidth = max 0 (width - gutter)

  for row in top .. min (buffer.Lines.Length - 1) (top + height - 1) do
    let number = Text.styledSpan gutterStyle ((string (row + 1)).PadLeft(gutter - 1) + " ")
    let text = printable buffer.Lines[row]

    match cursor with
    | Some style when row = buffer.Row ->
      let col = buffer.Col - left

      let atCursor =
        match slice text buffer.Col 1 with
        | "" -> " "
        | c -> c

      Text.line [
        number
        Text.span (slice text left col)
        Text.styledSpan style atCursor
        Text.span (slice text (buffer.Col + 1) (textWidth - col - 1))
      ]
    | _ -> Text.line [ number; Text.span (slice text left textWidth) ]
]

let private title model =
  match model.File, model.Dirty with
  | None, _ -> "[No Name]"
  | Some path, false -> Path.GetFileName path
  | Some path, true -> Path.GetFileName path + " [+]"

let private cursor model =
  match model.Focus, model.Mode with
  | Tree, _ -> None
  | Editor, Insert -> Some insertCursorStyle
  | Editor, (Normal | Command _ | Help) -> Some cursorStyle

let widget model = {
  new IWidget with
    member _.Render ctx =
      let width, height = ctx.Viewport.Width - 2, ctx.Viewport.Height - 2
      // Re-checked against the real area, in case the terminal was resized since the last key.
      let top = scrollTo model.Buffer.Row height model.Top
      let left = scrollTo model.Buffer.Col (width - gutterWidth model.Buffer) model.Left

      lines model.Buffer (cursor model) top left width height
      |> Panel.boxed (title model) (model.Focus = Editor)
      |> ctx.Render
}
