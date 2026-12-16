module TuffEdit.Views.AppView

open Spectre.Tui
open SpectreTuff.Layout
open TuffEdit.Model
open TuffEdit.Viewport

let private mainLayout showTree =
  layout "main"
  |> splitHorizontally [|
    layout "body"
    |> splitVertically [|
      layout "tree" |> withFixedSize (Some treeWidth) |> setVisibility showTree
      layout "editor"
    |]
    layout "status" |> withFixedSize (Some 1)
  |]

let private widget model = {
  new IWidget with
    member _.Render ctx =
      let port = getPort ctx.Viewport (mainLayout model.ShowTree)

      match model.ShowTree with
      | true -> ctx.Render(TreeView.widget model, port "tree")
      | false -> ()

      ctx.Render(EditorView.widget model, port "editor")
      ctx.Render(StatusLine.widget model, port "status")

      match model.Mode with
      | Help -> ctx.Render(KeysPopup.widget model)
      | Normal
      | Insert
      | Command _ -> ()
}

let view model _ =
  widget model
