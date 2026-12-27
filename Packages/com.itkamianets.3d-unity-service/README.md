# 3d-unity-service

Rules for a business that serves people: guests with patience, staff who take a pause, and reviews that name the person they are about. Plain C#, deterministic: the same numbers give the same day, so time away can be calculated.

### Logic

- `WaitingLine` and `Waiter`: every guest has their own patience; `WhoLeaves` finds who gives up.
- `Attention`: counts how long somebody does nothing. `Pauses.In` says if and when a person takes a pause in an hour.
- `Opinion`: turns what a guest noticed (`Impression`: score and weight) into stars and into the one thing they write about.
- `ReviewBook`: the latest reviews, the score of each person, unseen ones.
- `Chance`: repeatable random numbers from an id.

### Status

v0.1, not a repository of its own yet: it is embedded in Coffee Shop Business Simulator, the first game that uses it. To use it in another game now, copy the folder into `Packages/`. The folder is a complete package, so it can move to its own repository without changes.
