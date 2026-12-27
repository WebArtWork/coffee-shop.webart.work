# AI.md: 3d-unity-social (for coding agents)

`com.itkamianets.3d-unity-social`: a social page of a business. Two assemblies: `ITKamianets.Engine.Social` (data, `noEngineReferences`) and `ITKamianets.Engine.Social.UI` (uGUI). It depends on `com.unity.ugui` only. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/SocialPage.cs` | `SocialPost`, `SocialPage` (`Followers`, `Posts`, `Published`, `Publish(post, luck)`, `Follow(change)`, static `Likes`, `Comments`) |
| `UI/SocialPageView.cs` | `ISocialSkin`, `SocialColours`, `SocialContent`, `SocialPostCard`, `SocialReviewCard`, `SocialPageView` (`Draw`, `Show(feedback)`, `ShowsFeedback`, `Pressed`, `FeedbackSeen`) |

## Usage rules

- The view gets ready texts: translate before filling `SocialContent`.
- A post keeps a camera view (`View`), not a picture. The game renders the photo and gives the texture.
- The reviews themselves come from the game, for example from `3d-unity-service`. The two packages do not know each other.
- Do not copy the name, logo or look of a real social network.

## Traps

- `Draw` fills the parent again. Call it again after the content changed.
- Only the last 30 posts are kept; `Published` counts all.
