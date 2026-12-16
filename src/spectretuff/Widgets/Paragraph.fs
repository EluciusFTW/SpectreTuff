namespace SpectreTuff.Widgets

open Spectre.Tui
open System.Collections.Generic
open SpectreTuff.Look

[<RequireQualifiedAccess>]
module Paragraph =
  let ofMarkup text =
    ParagraphExtensions.FromMarkup text

  let withLook look (paragraph: Paragraph) =
    paragraph.Style <- toStyle look
    paragraph

  let withHorizontalAlignment alignment (paragraph: Paragraph) =
    paragraph.Alignment <- alignment
    paragraph

  let withVerticalAlignment alignment (paragraph: Paragraph) =
    paragraph.VerticalAlignment <- alignment
    paragraph

  let withOverflow overflow (paragraph: Paragraph) =
    paragraph.Overflow <- overflow
    paragraph

// A type instead of a module, because only methods can be overloaded.
[<AutoOpen>]
type ParagraphConstructors =
  static member paragraph(lines: TextLine seq) =
    Paragraph(List<TextLine> lines)

  static member paragraph(text: string) =
    ParagraphExtensions.FromString text
