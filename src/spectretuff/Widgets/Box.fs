namespace SpectreTuff.Widgets

open Spectre.Console
open Spectre.Tui
open SpectreTuff.Look

type FocusState =
  | Unfocused
  | Focused
  | Capturing

[<RequireQualifiedAccess>]
module Box =
  let withBoxTitle (title: BoxTitle) (box: BoxWidget) =
    box.Titles.Add title
    box

  let withTitle title =
    withBoxTitle (BoxTitle(TextLine(TextSpan title), TitlePosition.Top, Justify.Left))

  let withBorder border (box: BoxWidget) =
    box.Border <- border
    box

  let withInnerWidget widget (box: BoxWidget) =
    box.Inner <- widget
    box

[<AutoOpen>]
module BoxConstructors =
  let box (look: Look) =
    BoxWidget(toStyle look)

  let focusableBox (title: string) (focusNumber: int) (focusState: FocusState) (innerWidget: IWidget) =
    let look =
      match focusState with
      | Unfocused -> fromColor Color.Grey
      | Focused -> fromColor Color.Green
      | Capturing -> fromColor Color.Red

    box look
    |> Box.withTitle $"[{focusNumber}] {title}"
    |> Box.withInnerWidget innerWidget
