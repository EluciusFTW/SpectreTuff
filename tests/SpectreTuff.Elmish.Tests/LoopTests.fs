module SpectreTuff.Elmish.Tests.LoopTests

open System
open System.Threading
open Elmish
open Expecto
open Spectre.Tui
open SpectreTuff.Elmish
open SpectreTuff.Widgets

type private FakeTerminal() =
  member val Size = Size(40, 10) with get, set

  interface ITerminal with
    member _.Clear() =
      ()

    member this.GetSize() =
      this.Size

    member _.MoveTo(_, _) =
      ()

    member _.Write _ =
      ()

    member _.Flush() =
      ()

    member _.HideCursor() =
      ()

    member _.ShowCursor _ =
      ()

    member _.Dispose() =
      ()

let private timeout = TimeSpan.FromSeconds 20.0

let private runOn terminal program =
  let exitSignal = ExitSignal.renew ()
  let running = Tasks.Task.Run(fun () -> Loop.run terminal exitSignal program)
  Expect.isTrue (running.Wait timeout) "the loop should have ended"

let private run program =
  runOn (new FakeTerminal()) program

let private view _ _ =
  textBox "test"

let private onDispose action = {
  new IDisposable with
    member _.Dispose() =
      action ()
}

let private startThread (work: unit -> unit) =
  Thread(work, IsBackground = true).Start()

// Sequenced, since TuiCmd.exit acts on the most recently started program.
[<Tests>]
let tests =
  testSequenced
  <| testList "Loop" [
    test "no message is lost or applied twice when many threads dispatch" {
      let threads, perThread = 8, 5000
      let mutable applied = 0

      let update () count =
        applied <- count + 1

        match applied = threads * perThread with
        | true -> applied, TuiCmd.exit
        | false -> applied, Cmd.none

      let producers dispatch =
        for _ in 1..threads do
          startThread (fun () ->
            for _ in 1..perThread do
              dispatch ())

      Program.mkProgram (fun () -> 0, Cmd.ofEffect producers) update view |> run

      Expect.equal applied (threads * perThread) "every message applied once"
    }

    test "a message dispatched by an update is handled before waiting ones" {
      let mutable handled = []

      let update msg () =
        handled <- handled @ [ msg ]

        match msg with
        | "key1" -> (), Cmd.ofMsg "follow-up"
        | "key2" -> (), TuiCmd.exit
        | _ -> (), Cmd.none

      // Both keys are waiting before the first one is handled.
      let typeKeys dispatch =
        let typing =
          Thread(fun () ->
            dispatch "key1"
            dispatch "key2")

        typing.Start()
        typing.Join()

      Program.mkProgram (fun () -> (), Cmd.ofEffect typeKeys) update view |> run

      Expect.equal handled [ "key1"; "follow-up"; "key2" ] "follow-up comes first"
    }

    test "TuiCmd.exit stops the subscriptions and calls the termination handler once" {
      let mutable stopped = 0
      let mutable terminated = []

      Program.mkProgram (fun () -> 1, Cmd.ofMsg ()) (fun () model -> model + 1, TuiCmd.exit) view
      |> Program.withSubscription (fun _ -> [ [ "sub" ], fun _ -> onDispose (fun () -> stopped <- stopped + 1) ])
      |> Program.withTermination (fun _ -> false) (fun model -> terminated <- model :: terminated)
      |> run

      Expect.equal stopped 1 "subscription stopped"
      Expect.equal terminated [ 2 ] "handler called with the final model"
    }

    test "the program's own termination ends the loop" {
      let mutable terminated = 0

      Program.mkProgram (fun () -> (), Cmd.ofMsg "quit") (fun _ model -> model, Cmd.none) view
      |> Program.withTermination ((=) "quit") (fun () -> terminated <- terminated + 1)
      |> run

      Expect.equal terminated 1 "handler called once"
    }

    test "an exception in the view ends the loop and stops the subscriptions" {
      let mutable stopped = 0

      let failingView _ _ : IWidget =
        failwith "broken view"

      let program =
        Program.mkProgram (fun () -> (), Cmd.none) (fun () model -> model, Cmd.none) failingView
        |> Program.withSubscription (fun _ -> [ [ "sub" ], fun _ -> onDispose (fun () -> stopped <- stopped + 1) ])

      Expect.throws (fun () -> run program) "the exception reaches the caller"
      Expect.equal stopped 1 "subscription stopped"
    }

    test "an exception in an update is reported and the loop continues" {
      let mutable errors = 0

      let update msg () =
        match msg with
        | "fail" -> failwith "broken update"
        | _ -> (), TuiCmd.exit

      Program.mkProgram (fun () -> (), Cmd.batch [ Cmd.ofMsg "fail"; Cmd.ofMsg "quit" ]) update view
      |> Program.withErrorHandler (fun _ -> errors <- errors + 1)
      |> run

      Expect.equal errors 1 "error handler called"
    }

    test "a resized terminal is redrawn without a message" {
      let terminal = new FakeTerminal()
      let mutable frames = 0

      let countingView _ _ =
        frames <- frames + 1

        match frames with
        | 1 -> terminal.Size <- Size(80, 20)
        | _ -> ExitSignal.current.Set()

        textBox "test"

      Program.mkProgram (fun () -> (), Cmd.none) (fun () model -> model, Cmd.none) countingView
      |> runOn terminal

      Expect.equal frames 2 "drawn again after the resize"
    }
  ]
