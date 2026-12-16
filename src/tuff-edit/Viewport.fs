module TuffEdit.Viewport

open System
open TuffEdit.Buffer

let treeWidth = 30

let gutterWidth = _.Lines.Length >> string >> String.length >> (+) 1

let scrollTo cursor size offset =
  match size <= 0 with
  | true -> offset
  | false -> max (cursor - size + 1) (min cursor offset)

/// The rows of text shown: all but the panel's border and the status line.
let editorHeight () =
  Console.WindowHeight - 3

let editorSize showTree buffer =
  let tree =
    match showTree with
    | true -> treeWidth
    | false -> 0

  Console.WindowWidth - tree - 2 - gutterWidth buffer, editorHeight ()
