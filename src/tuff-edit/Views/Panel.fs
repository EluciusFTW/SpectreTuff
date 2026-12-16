/// A titled box, highlighted while it has the focus.
module internal TuffEdit.Views.Panel

open Spectre.Tui
open SpectreTuff
open SpectreTuff.Widgets
open Theme

let framed title focused content =
  let color =
    match focused with
    | true -> focusColor
    | false -> blurColor

  box (Look.fromColor color) |> Box.withTitle title |> Box.withInnerWidget content :> IWidget

let boxed title focused (lines: TextLine list) =
  framed title focused (paragraph lines)
