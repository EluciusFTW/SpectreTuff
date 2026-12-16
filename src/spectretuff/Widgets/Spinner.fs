namespace SpectreTuff.Widgets

open Spectre.Tui

[<AutoOpen>]
module SpinnerConstructors =
  let spinner (kind: SpinnerKind) =
    let widget = SpinnerWidget()
    widget.Kind <- kind
    widget
