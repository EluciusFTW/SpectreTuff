# tuff-edit

A small terminal text editor built with [SpectreTuff](../../README.md) and Elmish. Run the commands below from this folder.

```sh
dotnet run            # browse the current directory
dotnet run -- <path>  # a directory to browse, or a file to open
```

Alternatively, use the included scripts to build a single-file, framework-dependent executable and copy it
onto your `PATH` as `tuff-edit`.

**Linux / macOS:**

```bash
./scripts/install.sh             # installs to ~/.local/bin (or $TUFF_EDIT_INSTALL_DIR)
./scripts/install.sh /custom/dir # or a custom directory
```

**Windows (PowerShell):**

```powershell
scripts\install.ps1                      # installs to %LOCALAPPDATA%\Programs\tuff-edit
scripts\install.ps1 -InstallDir C:\tools # or a custom directory
```

If the chosen directory is not already on your `PATH`, the script prints how to add it.

It works like a tiny vim, with a normal and an insert mode.

| Normal mode             | Action                                       |
| ----------------------- | -------------------------------------------- |
| `h` `j` `k` `l` / arrows | move                                        |
| `0` `$` / Home End      | start / end of line                          |
| PgUp PgDn               | page up / down                               |
| `i`                     | insert mode (`Esc` returns to normal mode)   |
| `?`                     | show all keys (`Esc` or `?` closes them)     |
| `Ctrl+W`                | switch between file tree and editor          |
| `:w`                    | write                                        |
| `:q` / `:q!`            | quit / quit discarding changes               |
| `:wq` / `:x`            | write and quit                               |
| `:tree`                 | show / hide the file tree                    |

In the file tree: `j` `k` to move, `l` / `Enter` to open a file or expand a directory, `h` to collapse or
go to the parent directory, `Esc` to go back to the editor. Opening another file with unsaved changes
asks you to press `Enter` again to discard them.

## Structure
In compile order:

- `Buffer.fs` – the text and cursor, with pure editing functions
- `FileTree.fs` – the side panel's directory tree, read lazily on expand
- `Viewport.fs` – sizes and scrolling, shared by update and views
- `Model.fs` – Elmish model and messages, plus small model transitions (status, open, save)
- `Keys.fs` – the key bindings of each mode, used for handling keys as well as for the keys popup
- `Commands.fs` – the `:` commands, also listed in the popup
- `Update.fs` – Elmish `init` and `update`
- `Views/` – one file per widget (`EditorView`, `TreeView`, `StatusLine`, `KeysPopup`, the `Panel` box, colors in `Theme`),
  composed by `AppView`
- `Program.fs` – entry point
