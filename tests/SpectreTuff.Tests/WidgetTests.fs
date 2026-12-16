module SpectreTuff.Tests.WidgetTests

open System
open Expecto
open Spectre.Console
open Spectre.Tui
open SpectreTuff
open SpectreTuff.Widgets

let private red = Look.fromColor Color.Red

let private emptyRow = {
  new ITableRow with
    member _.CreateCells _ = [||]
}

// Several widgets have modifiers of the same name: each must stay reachable with only `SpectreTuff.Widgets` opened.
[<Tests>]
let tests =
  testList "Widgets" [
    test "withLook exists for paragraph, text box and help" {
      Expect.equal (paragraph [] |> Paragraph.withLook red).Style.Value.Foreground Color.Red "paragraph"
      Expect.equal (textBox "" |> TextBox.withLook red).Style.Value.Foreground Color.Red "text box"
      Expect.equal (help [] |> Help.withLook red).Style.Value.Foreground Color.Red "help"
    }

    test "paragraph takes a string or lines" {
      let lineCount (paragraph: Paragraph) =
        paragraph.Lines.Count

      Expect.equal (paragraph "one\ntwo" |> lineCount) 2 "string"
      Expect.equal (paragraph [ Text.line [ Text.span "one" ] ] |> lineCount) 1 "lines"
      Expect.equal ([ "a"; "b" ] |> List.map (paragraph >> lineCount)) [ 1; 1 ] "as a function"
    }

    test "withSelectedIndex exists for list, table and tabs" {
      let items = [ "a"; "b" ]

      Expect.equal
        (items |> List.map ListItem |> list |> ListWidget.withSelectedIndex (Some 1)).SelectedIndex
        (Nullable 1)
        "list"

      Expect.equal
        (table [ tableColumn "" ] [ emptyRow; emptyRow ]
         |> Table.withSelectedIndex (Some 1))
          .SelectedIndex
        (Nullable 1)
        "table"

      Expect.equal (items |> List.map TabItem |> tabs |> Tabs.withSelectedIndex (Some 1)).SelectedIndex 1 "tabs"
    }

    test "withHorizontalAlignment exists for paragraph and table column" {
      Expect.equal
        (paragraph "x" |> Paragraph.withHorizontalAlignment Justify.Right).Alignment
        Justify.Right
        "paragraph"

      Expect.equal
        (tableColumn "x" |> TableColumn.withHorizontalAlignment Justify.Right).Alignment
        Justify.Right
        "table column"
    }
  ]
