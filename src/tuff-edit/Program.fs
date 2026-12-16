module TuffEdit.Program

open Elmish
open SpectreTuff.Elmish
open TuffEdit.Model

[<EntryPoint>]
let main args =
  let path =
    match args with
    | [| path |] -> path
    | _ -> "."

  Program.mkProgram (Update.init path) Update.update Views.AppView.view
  |> Program.withSubscription (fun _ -> Subscriptions.keys KeyPressed)
  |> Tui.run

  0
