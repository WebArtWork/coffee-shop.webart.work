# AI.md: 3d-unity-journal (for coding agents)

`com.itkamianets.3d-unity-journal`: activities recorded by programs. Two assemblies: `ITKamianets.Engine.Journal` (data and outbox, `noEngineReferences`) and `ITKamianets.Engine.Journal.UI` (uGUI). It depends on `com.unity.ugui` only. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/Journal.cs` | `Activity`, `KindTotal`, `ActivityBook` (`Add`, `Find`, `Latest`, `Failures`, `UnseenFailures`, `MarkSeen`, `SentId`), `IActivitySink.Send(activities, arrived)`, `Outbox` (`Send`, `Busy`, `Missed`) |
| `UI/JournalView.cs` | `IJournalSkin`, `JournalColours`, `JournalContent`, `JournalRow`, `JournalView` (`Draw`, `OnlyFailures`, `Pressed`) |

## Usage rules

- `App` and `Kind` are ids of the game. They are in saves and will be in real software: never rename them. The game keeps the words.
- `Negative` means a failure, not a cost. Wages are below zero and not negative.
- The rules of a game write activities; a sink only reads them. Never change the business from a sink.
- Keep keys and tokens of real software out of `Activity` and out of the save.

## Traps

- Only the last 100 activities are kept. Send often enough, or `Outbox.Missed` grows.
- An activity can arrive twice. An adapter tells them apart by `Id`. Ids start again when the player starts a new business.
