# 3d-unity-social

A social page of a business inside a game: a photo grid, an open post with likes and comments, and guest feedback. Everything is made up by the game; nothing goes online.

### Logic

- `SocialPage` and `SocialPost`: posts and followers as plain data for a save. Better posts reach more people; likes grow in the days after.
- `SocialPageView`: draws the page on uGUI. The game gives the look (`ISocialSkin`, `SocialColours`) and the finished texts (`SocialContent`), so the page looks and speaks like the game.

### Status

v0.1, not a repository of its own yet: it is embedded in Coffee Shop Business Simulator, the first game that uses it. To use it in another game now, copy the folder into `Packages/`. The folder is a complete package, so it can move to its own repository without changes.
