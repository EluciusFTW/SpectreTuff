namespace SpectreTuff.Elmish

open System
open System.IO
open System.Runtime.InteropServices
open System.Threading
open Elmish
open Spectre.Tui

module TuiCmd =
  // Ends the application started with `Tui.run`.
  let exit<'msg> : Cmd<'msg> = Cmd.ofEffect (fun _ -> ExitSignal.current.Set())

module Tui =
  // Work around ConPTY alt-screen sizing bug: exit and re-enter alt-screen
  // so ConPTY allocates the buffer with the real window dimensions.
  let private reenterAltScreen () =
    Console.Write "\x1b[?1049l"
    Console.Out.Flush()
    Thread.Sleep 30
    Console.Write "\x1b[?1049h"
    Console.Out.Flush()

  // Text written to stderr while the TUI is shown would end up on top of it, so it is held back
  // until disposal. A redirected stderr doesn't reach the screen and is left alone.
  let private holdErrorOutput () =
    match Console.IsErrorRedirected with
    | true -> {
        new IDisposable with
          member _.Dispose() =
            ()
      }
    | false ->
      let original = Console.Error
      let held = new StringWriter()
      Console.SetError held

      {
        new IDisposable with
          member _.Dispose() =
            Console.SetError original
            original.Write(held.ToString())
      }

  // The first signal exits gracefully. A second one is not cancelled and kills the process,
  // in case an update is stuck and the loop can't react.
  let private exitOn signal (exitSignal: ManualResetEventSlim) =
    PosixSignalRegistration.Create(
      signal,
      fun context ->
        context.Cancel <- not exitSignal.IsSet
        exitSignal.Set()
    )

  let private runInTerminal exitSignal program =
    use _ = holdErrorOutput ()
    use terminal = Terminal.Create()
    use _ = exitOn PosixSignal.SIGINT exitSignal
    use _ = exitOn PosixSignal.SIGTERM exitSignal
    reenterAltScreen ()

    Loop.run terminal exitSignal program

  /// Runs the program in the terminal and blocks until `TuiCmd.exit` is executed, the program
  /// terminates (`Program.withTermination`) or the process is asked to stop (e.g. by Ctrl+C).
  /// In each case the subscriptions are stopped, the termination handler is called and the terminal
  /// is restored. The program's view returns the widget to draw (any IWidget).
  ///
  /// Updates and drawing happen on the calling thread only; dispatching is safe from any thread.
  /// An exception in the view ends the application. One in an update goes to the program's error
  /// handler; Elmish's default handler writes to stderr, which is shown after the application ended.
  let run (program: Program<unit, 'model, 'msg, #IWidget>) =
    // .NET reports an unhandled exception before it runs any cleanup, so the report would vanish with
    // the alt-screen. Rethrowing from here restores the terminal first.
    try
      runInTerminal (ExitSignal.renew ()) program
    with _ ->
      reraise ()
