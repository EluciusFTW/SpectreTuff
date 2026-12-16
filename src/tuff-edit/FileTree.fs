/// The directory tree in the side panel. Directories are read when first expanded.
module TuffEdit.FileTree

open System
open System.IO

type Entry = {
  Name: string
  Path: string
  IsDir: bool
}

type Tree = {
  Root: string
  Expanded: Set<string>
  /// Directory contents read so far, by directory path.
  Children: Map<string, Entry list>
  Selected: int
}

let private read dir =
  try
    let dirs =
      Directory.GetDirectories dir
      |> Array.map (fun p -> {
        Name = Path.GetFileName p
        Path = p
        IsDir = true
      })

    let files =
      Directory.GetFiles dir
      |> Array.map (fun p -> {
        Name = Path.GetFileName p
        Path = p
        IsDir = false
      })

    let byName = Array.sortWith (fun a b -> String.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase))
    List.ofArray (byName dirs) @ List.ofArray (byName files)
  with
  | :? UnauthorizedAccessException
  | :? IOException -> []

let private load dir tree =
  match tree.Children.ContainsKey dir with
  | true -> tree
  | false -> {
      tree with
          Children = tree.Children |> Map.add dir (read dir)
    }

let create root =
  {
    Root = root
    Expanded = Set.empty
    Children = Map.empty
    Selected = 0
  }
  |> load root

/// The entries currently shown, depth-first, with their nesting depth.
let visible tree =
  let rec walk depth dir = [
    for entry in tree.Children |> Map.tryFind dir |> Option.defaultValue [] do
      yield depth, entry

      match entry.IsDir && tree.Expanded.Contains entry.Path with
      | true -> yield! walk (depth + 1) entry.Path
      | false -> ()
  ]

  walk 0 tree.Root

let selected tree =
  visible tree |> List.tryItem tree.Selected |> Option.map snd

let move delta tree =
  let count = visible tree |> List.length

  {
    tree with
        Selected = max 0 (min (count - 1) (tree.Selected + delta))
  }

let toggle dir tree =
  match tree.Expanded.Contains dir with
  | true -> {
      tree with
          Expanded = tree.Expanded.Remove dir
    }
  | false ->
    {
      tree with
          Expanded = tree.Expanded.Add dir
    }
    |> load dir

/// Collapses the selected directory, or else jumps to the directory containing the selection.
let collapse tree =
  match selected tree with
  | Some entry when entry.IsDir && tree.Expanded.Contains entry.Path -> toggle entry.Path tree
  | Some entry ->
    let parent = Path.GetDirectoryName entry.Path

    match visible tree |> List.tryFindIndex (fun (_, e) -> e.Path = parent) with
    | Some index -> { tree with Selected = index }
    | None -> tree
  | None -> tree
