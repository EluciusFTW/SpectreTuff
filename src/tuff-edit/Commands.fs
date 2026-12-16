/// The `:` commands. `all` is the only place that defines them: running them and the keys popup both use it.
module TuffEdit.Commands

open Elmish
open SpectreTuff.Elmish
open TuffEdit.Model

let private saveThen cmd model =
  match save model with
  | Ok model -> model, cmd
  | Error e -> model |> error e, Cmd.none

let private toggleTree model =
  let show = not model.ShowTree

  let focus =
    match show with
    | true -> Tree
    | false -> Editor

  scrolled {
    model with
        ShowTree = show
        Focus = focus
  }

let private quit model =
  match model.Dirty with
  | true -> model |> error "E37: No write since last change (add ! to override)", Cmd.none
  | false -> model, TuiCmd.exit

type Command = {
  Names: string list
  Description: string
  Run: Model -> Model * Cmd<Msg>
}

let all = [
  {
    Names = [ "w" ]
    Description = "write"
    Run = saveThen Cmd.none
  }
  {
    Names = [ "q" ]
    Description = "quit"
    Run = quit
  }
  {
    Names = [ "q!" ]
    Description = "discard and quit"
    Run = fun model -> model, TuiCmd.exit
  }
  {
    Names = [ "wq"; "x" ]
    Description = "write and quit"
    Run = saveThen TuiCmd.exit
  }
  {
    Names = [ "tree" ]
    Description = "show / hide tree"
    Run = fun model -> toggleTree model, Cmd.none
  }
]

let execute (command: string) model =
  let name = command.Trim()

  match name, all |> List.tryFind (_.Names >> List.contains name) with
  | "", _ -> model, Cmd.none
  | _, Some command -> command.Run model
  | _, None -> model |> error (sprintf "E492: Not an editor command: %s" name), Cmd.none
