/// Colors and styles of all views.
module internal TuffEdit.Views.Theme

open System
open Spectre.Console

let focusColor = Color.Aqua
let blurColor = Color.Grey35
let gutterStyle = Nullable(Style Color.Grey42)
let cursorStyle = Nullable(Style(Nullable Color.Black, Nullable Color.Aqua))
let insertCursorStyle = Nullable(Style(Nullable Color.Black, Nullable Color.Green3))
let selectedStyle = Nullable(Style(Nullable Color.Black, Nullable Color.Aqua))
let selectedBlurStyle = Nullable(Style(Nullable(), Nullable Color.Grey27))
let dirStyle = Nullable(Style Color.SkyBlue1)
let modeStyle = Nullable(Style(Nullable(), Nullable(), Nullable Decoration.Bold))
let errorStyle = Nullable(Style(Nullable Color.White, Nullable Color.Red3))
let plain = Nullable<Style>()
