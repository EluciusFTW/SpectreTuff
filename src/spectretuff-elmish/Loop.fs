namespace SpectreTuff.Elmish

open System
open System.Collections.Concurrent
open System.Threading
open Elmish
open Spectre.Tui

module internal ExitSignal =
  let mutable current = new ManualResetEventSlim false

  let renew () =
    current <- new ManualResetEventSlim false
    current

module internal Loop =
  // How often an idle loop checks for a resized terminal and for an exit requested from another thread.
  let private idleInterval = TimeSpan.FromMilliseconds 100.0

  /// Runs the program on the calling thread until `exitSignal` is set or the program terminates.
  /// Elmish's dispatch is not thread-safe, so only this thread ever updates or draws:
  /// messages dispatched from other threads wait in a queue.
  let run (terminal: ITerminal) (exitSignal: ManualResetEventSlim) (program: Program<unit, 'model, 'msg, #IWidget>) =
    let renderer = Renderer terminal
    renderer.NoTargetFps()

    let view = Program.view program
    let loopThread = Environment.CurrentManagedThreadId
    let queue = new BlockingCollection<'msg>()

    let elmishDispatch = ref ignore
    let updating = ref true
    let stopping = ref false
    let draw = ref ignore
    let outdated = ref false

    // A message dispatched by an update (e.g. Cmd.ofMsg) goes straight to Elmish, which handles it
    // before any queued one. Otherwise the next key would be applied to a stale model.
    let syncDispatch dispatch =
      elmishDispatch.Value <- dispatch

      fun msg ->
        match updating.Value && Environment.CurrentManagedThreadId = loopThread with
        | true -> dispatch msg
        | false -> queue.Add msg

    let update msg =
      updating.Value <- true
      elmishDispatch.Value msg
      updating.Value <- false

    // Only remembers what to draw, so that a burst of messages costs a single frame.
    let setState model dispatch =
      draw.Value <- fun () -> renderer.Draw(fun context _ -> context.Render(view model dispatch :> IWidget))
      outdated.Value <- true

    // Elmish stops its subscriptions only when terminating, so every exit goes through its termination.
    let terminateOnExit (isTermination, terminate) =
      (fun msg -> stopping.Value || isTermination msg),
      (fun model ->
        try
          terminate model
        finally
          exitSignal.Set())

    let stop () =
      stopping.Value <- true
      update Unchecked.defaultof<'msg>

    let drawIfNeeded size =
      match outdated.Value || terminal.GetSize() <> size with
      | true ->
        outdated.Value <- false
        draw.Value()
      | false -> ()

    let updateNext (wait: TimeSpan) =
      let mutable msg = Unchecked.defaultof<'msg>

      match queue.TryTake(&msg, wait) with
      | true -> update msg
      | false -> ()

    // Plain loops, as debug builds don't eliminate tail calls.
    let processMessages () =
      let mutable size = terminal.GetSize()

      while not exitSignal.IsSet do
        let currentSize = terminal.GetSize()
        drawIfNeeded size
        size <- currentSize
        updateNext idleInterval

        // Limited to what is waiting now: a steady stream of messages must not keep the loop from drawing.
        let mutable waiting = queue.Count

        while waiting > 0 && not exitSignal.IsSet do
          updateNext TimeSpan.Zero
          waiting <- waiting - 1

    try
      program
      |> Program.withSetState setState
      |> Program.mapTermination terminateOnExit
      |> Program.runWithDispatch syncDispatch ()

      updating.Value <- false
      processMessages ()
    finally
      stop ()
