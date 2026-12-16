/// The keys of each mode, as vim would have it. The binding lists are the only place that defines them:
/// handling keys, the hint in the status line and the keys popup all use these lists.
module TuffEdit.Keys

open System
open SpectreTuff.Keymap
open TuffEdit.Model

let private movement: KeyBinding<Model, Msg> list = [
  KeyBinding.createSpecial ConsoleKey.LeftArrow "left" (Move Left)
  |> KeyBinding.orKey (CharKey 'h')
  KeyBinding.createSpecial ConsoleKey.DownArrow "down" (Move Down)
  |> KeyBinding.orKey (CharKey 'j')
  KeyBinding.createSpecial ConsoleKey.UpArrow "up" (Move Up)
  |> KeyBinding.orKey (CharKey 'k')
  KeyBinding.createSpecial ConsoleKey.RightArrow "right" (Move Right)
  |> KeyBinding.orKey (CharKey 'l')
  KeyBinding.createSpecial ConsoleKey.Home "start of line" (Move LineStart)
  |> KeyBinding.orKey (CharKey '0')
  KeyBinding.createSpecial ConsoleKey.End "end of line" (Move LineEnd)
  |> KeyBinding.orKey (CharKey '$')
  KeyBinding.createSpecial ConsoleKey.PageUp "page up" (Move PageUp)
  KeyBinding.createSpecial ConsoleKey.PageDown "page down" (Move PageDown)
]

let private editor: KeyBinding<Model, Msg> list = [ KeyBinding.create 'i' "insert" BeginInsert ]

let private treeMovement: KeyBinding<Model, Msg> list = [
  KeyBinding.createSpecial ConsoleKey.DownArrow "down" (Browse Next)
  |> KeyBinding.orKey (CharKey 'j')
  KeyBinding.createSpecial ConsoleKey.UpArrow "up" (Browse Previous)
  |> KeyBinding.orKey (CharKey 'k')
  KeyBinding.createSpecial ConsoleKey.LeftArrow "collapse / parent" (Browse Collapse)
  |> KeyBinding.orKey (CharKey 'h')
  KeyBinding.createSpecial ConsoleKey.Escape "to editor" SwitchWindow
]

let private tree: KeyBinding<Model, Msg> list = [
  KeyBinding.createSpecial ConsoleKey.Enter "open" (Browse OpenSelected)
  |> KeyBinding.orKey (SpecialKey ConsoleKey.RightArrow)
  |> KeyBinding.orKey (CharKey 'l')
]

let private showKeys: KeyBinding<Model, Msg> = KeyBinding.create '?' "keys" ShowKeys

let private anywhere: KeyBinding<Model, Msg> list = [
  KeyBinding.dynamic (CtrlKey ConsoleKey.W) (fun model ->
    match model.Focus with
    | Tree -> {
        Description = "to editor"
        Message = Some SwitchWindow
      }
    | Editor -> {
        Description = "to tree"
        Message =
          match model.ShowTree with
          | true -> Some SwitchWindow
          | false -> None
      })
  KeyBinding.create ':' "command" BeginCommand
  showKeys
]

let private insert: KeyBinding<Model, Msg> list = [
  KeyBinding.createSpecial ConsoleKey.Escape "normal mode" LeaveInsert
]

let private commandLine: KeyBinding<Model, Msg> list = [
  KeyBinding.createSpecial ConsoleKey.Enter "run" RunCommand
  KeyBinding.createSpecial ConsoleKey.Escape "cancel" CancelCommand
]

let private popup: KeyBinding<Model, Msg> list = [
  KeyBinding.createSpecial ConsoleKey.Escape "close" CloseKeys
  |> KeyBinding.orKey (CharKey '?')
  |> KeyBinding.orKey (CharKey 'q')
]

let private isTyped (key: ConsoleKeyInfo) =
  not (
    key.Modifiers.HasFlag ConsoleModifiers.Control
    || key.Modifiers.HasFlag ConsoleModifiers.Alt
    || Char.IsControl key.KeyChar
  )

/// Keys that edit text do what one expects of them, so they are not listed as bindings.
let private editText (key: ConsoleKeyInfo) =
  match key.Key with
  | ConsoleKey.LeftArrow -> Some(Move Left)
  | ConsoleKey.RightArrow -> Some(Move Right)
  | ConsoleKey.UpArrow -> Some(Move Up)
  | ConsoleKey.DownArrow -> Some(Move Down)
  | ConsoleKey.Home -> Some(Move LineStart)
  | ConsoleKey.End -> Some(Move LineEnd)
  | ConsoleKey.PageUp -> Some(Move PageUp)
  | ConsoleKey.PageDown -> Some(Move PageDown)
  | ConsoleKey.Enter -> Some(Edit NewLine)
  | ConsoleKey.Backspace -> Some(Edit Backspace)
  | ConsoleKey.Delete -> Some(Edit Delete)
  | ConsoleKey.Tab -> Some(Edit Indent)
  | _ when isTyped key -> Some(Edit(Type key.KeyChar))
  | _ -> None

let private editCommand (key: ConsoleKeyInfo) =
  match key.Key with
  | ConsoleKey.Backspace -> Some(EditCommand RemoveLast)
  | _ when isTyped key -> Some(EditCommand(Append key.KeyChar))
  | _ -> None

let handle key model =
  let pressed bindings =
    KeyBinding.handleKey bindings key model

  match model.Mode, model.Focus with
  | Command _, _ -> pressed commandLine |> Option.orElseWith (fun () -> editCommand key)
  | Insert, _ -> pressed insert |> Option.orElseWith (fun () -> editText key)
  | Help, _ -> pressed popup
  | Normal, Editor -> pressed (anywhere @ editor @ movement)
  | Normal, Tree -> pressed (anywhere @ tree @ treeMovement)

/// How to open the popup, where that key works.
let hint model =
  match model.Mode with
  | Normal
  | Help -> KeyBinding.helpEntries [ showKeys ] model
  | Insert
  | Command _ -> []
  |> List.map (fun (key, description) -> sprintf "[%s]: %s" key description)
  |> String.concat ""

/// All bindings of normal and insert mode, by title.
let sections = [
  "Editor", movement @ editor
  "File tree", treeMovement @ tree
  "Anywhere", anywhere
  "Insert mode", insert
]
