namespace SpectreTuff.Widgets

open Spectre.Tui

[<RequireQualifiedAccess>]
module Popup =
  let withContent (content: IWidget) (popup: PopupWidget) =
    popup.Content <- content
    popup

  let withoutBackdrop (popup: PopupWidget) =
    popup.Backdrop <- null
    popup

[<AutoOpen>]
module PopupConstructors =
  let popup (width: int) (height: int) =
    PopupWidget(Size(width, height))
