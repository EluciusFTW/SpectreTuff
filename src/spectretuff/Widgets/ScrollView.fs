namespace SpectreTuff.Widgets

open Spectre.Tui
open SpectreTuff.Look

[<RequireQualifiedAccess>]
module ScrollView =
  let withVerticalScroll mode (scrollView: ScrollViewWidget) =
    scrollView.VerticalScroll <- mode
    scrollView

  let withHorizontalScroll mode (scrollView: ScrollViewWidget) =
    scrollView.HorizontalScroll <- mode
    scrollView

  let withContentSize width height (scrollView: ScrollViewWidget) =
    scrollView.ContentSize <- System.Nullable(Size(width, height))
    scrollView

  let withScrollbarLook look (scrollView: ScrollViewWidget) =
    scrollView.ScrollbarStyle <- toStyle look
    scrollView

  let withScrollbarThumbLook look (scrollView: ScrollViewWidget) =
    scrollView.ScrollbarThumbStyle <- toStyle look
    scrollView

[<AutoOpen>]
module ScrollViewConstructors =
  let scrollView (inner: IWidget) =
    ScrollViewWidget(Inner = inner)
