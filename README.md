# SpectreTuff
_Spectre Tui for F#_ - A thin, opinionated wrapper around [Spectre.Tui](https://github.com/spectreconsole/spectre.tui)

> [!WARNING]
> This library, as well as Spectre.Tui is currently under construction and may change at any time.  

## Widgets
Opening `SpectreTuff.Widgets` gives you a function to create each widget, such as `paragraph`, `table` or `textBox`. Everything else about a widget is in a module of its own:

```fsharp
open SpectreTuff
open SpectreTuff.Widgets

paragraph "Nothing here yet." |> Paragraph.withLook (Look.fromColor Color.Grey)

table [ tableColumn "Name" |> TableColumn.withWrap true ] rows
|> Table.withSelectedIndex (Some 0)
```

`paragraph` takes a string or a sequence of lines; for markup there is `Paragraph.ofMarkup`.

The module for `list` is called `ListWidget`, to keep it apart from F#'s own `List`.

## Key bindings
`SpectreTuff.Keymap` lets one list of bindings drive both input handling and the help bar, so a key and its description can't drift apart:

```fsharp
open SpectreTuff.Keymap

let bindings = [
  KeyBinding.createSpecial ConsoleKey.UpArrow "up" MoveUp |> KeyBinding.orKey (CharKey 'k')
  KeyBinding.dynamic (CharKey 's') (fun model -> {
    Description = "save"
    Message = if model.Dirty then Some Save else None // None: disabled and hidden from help
  })
]

KeyBinding.handleKey bindings key model // ConsoleKeyInfo -> 'Msg option
KeyBinding.toKeyMap bindings model      // IKeyMap for the help widget
```

A trigger is a `CharKey 'k'`, a `SpecialKey ConsoleKey.UpArrow` or a `CtrlKey ConsoleKey.W`.

## Elmish
The `EluciusFTW.SpectreTuff.Elmish` package runs an [Elmish](https://github.com/elmish/elmish) program on SpectreTuff. It sets up and restores the terminal, runs all updates and drawing on one thread, and handles exiting. A minimal app that shows the last key pressed:

```fsharp
open System
open Elmish
open SpectreTuff.Widgets
open SpectreTuff.Elmish

type Model = { LastKey: string }

type Msg = KeyPressed of ConsoleKeyInfo

let init () = { LastKey = "none" }, Cmd.none

let update msg model =
  match msg with
  | KeyPressed key when key.KeyChar = 'q' -> model, TuiCmd.exit
  | KeyPressed key -> { LastKey = string key.Key }, Cmd.none

let view model _dispatch =
  textBox $"Last key: {model.LastKey} (press q to quit)"

Program.mkProgram init update view
|> Program.withSubscription (fun _ -> Subscriptions.keys KeyPressed)
|> Tui.run // blocks until TuiCmd.exit
```

For periodic updates, add `Subscriptions.tick (TimeSpan.FromSeconds 1.0) Tick` to the subscriptions. To forward a child component's subscriptions to its parent, use Elmish's `Sub.map "child" ChildMsg childSubs`.

`Tui.run` ends on `TuiCmd.exit`, on Elmish's `Program.withTermination`, and on Ctrl+C or SIGTERM. Each way stops the subscriptions, calls the termination handler and restores the terminal.

Dispatching is safe from any thread. An exception in the view ends the application; one in `update` goes to the program's error handler (`Program.withErrorHandler`) and the application continues. Elmish's default handler writes to stderr, which is held back while the application runs and shown once it has ended.

For a complete application, see [tuff-edit](src/tuff-edit/README.md), a small vim-like text editor in this repository.

## Versioning
We are using [NerdBank.GitVersioning](https://github.com/dotnet/Nerdbank.GitVersioning) and follow the version scheme: `<major>.<minor>.<git-depth>` for out releases.

Since this package is a wrapper around _Spectre.Tui_, we will synchronize our major and minor versions with the ones of the Spectre dependency we are wrapping.

> <b>Note</b>: In particular, the _third number_ in the version does not have the same meaning as the patches in SemVer. Increments in that number may contain breaking changes, in contrast to patch versions in SemVer.

## License
Copyright © Guy Buss, Daniel Muckelbauer

SpectreTuff is provided as-is under the MIT license.
See the LICENSE.md file included in the repository.
