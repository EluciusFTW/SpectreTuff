/// The side panel: the directory tree with the selected entry.
module internal TuffEdit.Views.TreeView

open System
open System.IO
open Spectre.Tui
open SpectreTuff
open TuffEdit
open TuffEdit.FileTree
open TuffEdit.Model
open Theme

let private marker tree entry =
  match entry.IsDir, tree.Expanded.Contains entry.Path with
  | true, true -> "▾ "
  | true, false -> "▸ "
  | false, _ -> "  "

let private lines tree focused width height = [
  // Scrolls just enough to keep the selection in view.
  let top = max 0 (tree.Selected - height + 1)

  for index, (depth, entry) in FileTree.visible tree |> List.indexed |> List.skip top |> List.truncate height do
    let label = (String(' ', depth * 2) + marker tree entry + entry.Name).PadRight(width).Substring(0, width)

    let style =
      match index = tree.Selected, focused with
      | true, true -> selectedStyle
      | true, false -> selectedBlurStyle
      | false, _ when entry.IsDir -> dirStyle
      | false, _ -> plain

    Text.line [ Text.styledSpan style label ]
]

let widget model = {
  new IWidget with
    member _.Render ctx =
      let focused = model.Focus = Tree

      lines model.Tree focused (max 0 (ctx.Viewport.Width - 2)) (ctx.Viewport.Height - 2)
      |> Panel.boxed (Path.GetFileName model.Tree.Root) focused
      |> ctx.Render
}
