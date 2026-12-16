module TuffEdit.Update

open System.IO
open Elmish
open TuffEdit.Buffer
open TuffEdit.Model

let init path () =
  let full = Path.GetFullPath path

  let root =
    match File.Exists full with
    | true -> Path.GetDirectoryName full
    | false -> full

  let model = {
    Tree = FileTree.create root
    ShowTree = true
    Focus = Tree
    Mode = Normal
    File = None
    Buffer = Buffer.empty
    Dirty = false
    Top = 0
    Left = 0
    Status = ":tree toggles the file tree, :q quits"
    IsError = false
    Armed = None
  }

  match File.Exists full with
  | true -> openFile full model, Cmd.none
  | false -> model, Cmd.none

/// Runs `msg` right away when nothing would be lost, otherwise only when sent twice in a row.
let private confirmDiscard msg model run =
  match model.Dirty, model.Armed with
  | true, Some armed when armed = msg -> run model
  | true, _ ->
    { model with Armed = Some msg }
    |> error "E37: No write since last change (repeat to discard)",
    Cmd.none
  | false, _ -> run model

let private disarm msg model =
  match msg, model.Armed with
  // Browsing the tree may be what repeats the armed message.
  | KeyPressed _, _
  | Browse _, _ -> model
  | _, Some armed when armed <> msg -> { model with Armed = None }
  | _ -> model

let private page () =
  Viewport.editorHeight () - 1

let private moveInsert movement =
  match movement with
  | Left -> moveHorizontally -1
  | Right -> moveHorizontally 1
  | Up -> moveVertically -1
  | Down -> moveVertically 1
  | LineStart -> home
  | LineEnd -> lineEnd
  | PageUp -> moveVertically -(page ())
  | PageDown -> moveVertically (page ())

/// Normal mode stays within the line and on a character.
let private moveNormal movement buffer =
  match movement with
  | Left -> moveInLine -1 buffer
  | Right -> moveInLine 1 buffer
  | LineStart -> moveTo buffer.Row 0 buffer
  | Up
  | Down
  | LineEnd
  | PageUp
  | PageDown -> moveInsert movement buffer
  |> onCharacter

let private edit =
  function
  | Type c -> insert (string c)
  | NewLine -> newline
  | Backspace -> backspace
  | Delete -> delete
  | Indent -> insert "  "

let private browse action model =
  let browsed tree =
    { model with Tree = tree }, Cmd.none

  match action, FileTree.selected model.Tree with
  | Previous, _ -> model.Tree |> FileTree.move -1 |> browsed
  | Next, _ -> model.Tree |> FileTree.move 1 |> browsed
  | Collapse, _ -> model.Tree |> FileTree.collapse |> browsed
  | OpenSelected, Some entry when entry.IsDir -> model.Tree |> FileTree.toggle entry.Path |> browsed
  | OpenSelected, Some entry -> model, Cmd.ofMsg (Open entry.Path)
  | OpenSelected, None -> model, Cmd.none

let update msg model =
  let model = disarm msg model

  match msg with
  | KeyPressed key -> model, Keys.handle key model |> Option.map Cmd.ofMsg |> Option.defaultValue Cmd.none

  | Move movement ->
    let move =
      match model.Mode with
      | Insert -> moveInsert movement
      | Normal
      | Command _
      | Help -> moveNormal movement

    scrolled {
      model with
          Buffer = move model.Buffer
    },
    Cmd.none

  | BeginInsert -> { model with Mode = Insert } |> info "", Cmd.none
  | Edit action ->
    scrolled {
      model with
          Buffer = edit action model.Buffer
          Dirty = true
    },
    Cmd.none
  | LeaveInsert ->
    // Like vim, leaving insert mode steps back onto the last typed character.
    {
      model with
          Mode = Normal
          Buffer = model.Buffer |> moveInLine -1 |> onCharacter
    },
    Cmd.none

  | BeginCommand -> { model with Mode = Command "" } |> info "", Cmd.none
  | EditCommand action ->
    match model.Mode, action with
    | Command text, Append c ->
      {
        model with
            Mode = Command(text + string c)
      },
      Cmd.none
    | Command "", RemoveLast -> { model with Mode = Normal }, Cmd.none
    | Command text, RemoveLast ->
      {
        model with
            Mode = Command(text.Substring(0, text.Length - 1))
      },
      Cmd.none
    | _ -> model, Cmd.none
  | RunCommand ->
    match model.Mode with
    | Command text -> { model with Mode = Normal }, Cmd.ofMsg (Execute text)
    | _ -> model, Cmd.none
  | CancelCommand -> { model with Mode = Normal }, Cmd.none
  | Execute command -> Commands.execute command model

  | ShowKeys -> { model with Mode = Help }, Cmd.none
  | CloseKeys -> { model with Mode = Normal }, Cmd.none

  | Browse action -> browse action model
  | SwitchWindow ->
    match model.Focus with
    | Editor when model.ShowTree -> { model with Focus = Tree }, Cmd.none
    | Editor
    | Tree -> { model with Focus = Editor }, Cmd.none

  | Open path when model.File = Some path -> { model with Focus = Editor }, Cmd.none
  | Open path -> confirmDiscard msg model (fun model -> scrolled (openFile path model), Cmd.none)
