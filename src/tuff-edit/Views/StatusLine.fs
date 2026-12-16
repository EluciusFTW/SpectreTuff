module internal TuffEdit.Views.StatusLine

open System
open Spectre.Tui
open SpectreTuff
open SpectreTuff.Widgets
open TuffEdit
open TuffEdit.Model
open Theme

let private message model =
  match model.Mode, model.IsError with
  | Command text, _ -> [ ":" + text, plain; " ", cursorStyle ]
  | Insert, _ -> [ "-- INSERT --", modeStyle ]
  | (Normal | Help), true -> [ model.Status, errorStyle ]
  | (Normal | Help), false -> [ model.Status, plain ]

let widget model = {
  new IWidget with
    member _.Render ctx =
      let position = sprintf "%d,%d  " (model.Buffer.Row + 1) (model.Buffer.Col + 1)
      let hint = Keys.hint model + "  "
      let message = message model
      let used = message |> List.sumBy (fst >> String.length)
      let padding = max 1 (ctx.Viewport.Width - used - hint.Length - position.Length)
      let spans = message @ [ String(' ', padding), plain; hint + position, gutterStyle ]

      ctx.Render(paragraph [ Text.line [ for text, style in spans -> Text.styledSpan style text ] ])
}
