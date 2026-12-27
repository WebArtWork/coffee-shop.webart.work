# AI.md: 3d-unity-service (for coding agents)

`com.itkamianets.3d-unity-service`: waiting, attention and reviews. Namespace and assembly `ITKamianets.Engine.Service`, plain C# (`noEngineReferences`). It depends on no other package. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/Chance.cs` | `Mix`, `Unit`, `Of(number, kind)` (0 to 1), `Hash(text)` |
| `Runtime/WaitingLine.cs` | `Waiter` (`Number`, `Since`, `Patience`, `Waited`, `Annoyed`), `WaitingLine.Patience(number, least, most)`, `WhoLeaves(line, now, start)` |
| `Runtime/Attention.cs` | `Attention(grace)`: `Still`, `Idle`, `Active()`, `Tick()`, `Neglects(every)`; `Pauses.In(person, hour, chance, hourTicks, least, most, out from, out to)` |
| `Runtime/Reviews.cs` | `Review`, `StaffScore`, `ReviewBook` (`Add`, `Find`, `ScoreOf`, `Forget`, `Unseen`, `MarkSeen`), `Impression`, `Opinion.Stars(seen, mood)`, `Opinion.About(seen, stars)` |

## Usage rules

- Take every random number from `Chance.Of(id, kind)` with another `kind` for each question. Never use the clock or `UnityEngine.Random`.
- `Waiter` and `ReviewBook` are plain data for a save. Reasons are ids of the game; the game keeps the sentences.
- `Review.StaffName` stays after a person left, so an old review still reads well.

## Traps

- `ReviewBook` keeps only the last 40 reviews; `Good`, `Bad` and `ScoreOf` count all of them.
