/// The popup listing all keys and commands, shown on top of everything else.
module internal TuffEdit.Views.KeysPopup

open Spectre.Tui
open SpectreTuff
open SpectreTuff.Keymap
open SpectreTuff.Layout
open SpectreTuff.Widgets
open TuffEdit
open Theme

let private commands =
  Commands.all
  |> List.map (fun command -> command.Names |> List.map ((+) ":") |> String.concat "/", command.Description)

let private lines sections = [
  for title, entries in sections do
    Text.line [ Text.styledSpan modeStyle (" " + title) ]

    for keys: string, description in entries do
      Text.line [ Text.styledSpan dirStyle ("   " + keys.PadRight 14); Text.span description ]
]

let private columns = layout "columns" |> splitVertically [| layout "left"; layout "right" |]

let private width = 72

let widget model = {
  new IWidget with
    member _.Render ctx =
      let sections =
        Keys.sections
        |> List.map (fun (title, bindings) -> title, KeyBinding.helpEntries bindings model)

      // The editor's keys fill the left column, everything else goes to the right.
      let left = sections |> List.truncate 1 |> lines
      let right = List.skip 1 sections @ [ "Commands", commands ] |> lines
      let height = max left.Length right.Length + 2

      let content = {
        new IWidget with
          member _.Render inner =
            let port = getPort inner.Viewport columns
            inner.Render(paragraph left, port "left")
            inner.Render(paragraph right, port "right")
      }

      popup (min width ctx.Viewport.Width) (min height ctx.Viewport.Height)
      |> Popup.withContent (Panel.framed "Keys" true content)
      |> ctx.Render
}
