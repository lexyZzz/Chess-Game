# Chess

Local two-player chess in Unity 6 with a comic-style title screen, a move review panel and a replayable checkmate animation.

![Chess title art](Assets/Chess/Resources/TitlePoster.png)

## Play

Open the project in Unity Hub with editor **6000.0.79f1**. Open `Assets/Scenes/SampleScene.unity`, press Play and choose **Local Play**. Select a piece and then a marked square. Use **Flip** to switch perspective or **Undo** to take back a move.

**Review** lets you step through positions, compare up to three candidate moves and see how the last move scored. Positive scores favor White. The offline engine searches three plies with limited tactical extensions. Treat the evaluations and move grades as estimates.

To see the finisher quickly, play **1. f3 e5 2. g4 Qh4#**. Choose **Replay** to watch again or **Board** to return to the final position.

## Development

- `Assets/Chess/Position.cs` and `Match.cs` implement move legality and game history.
- `Assets/Chess/ChessBoard*.cs` manage the board, menus, review and victory sequence.
- `Assets/Chess/ReviewEngine.cs` ranks moves and assigns grades.
- `Tests/Run.ps1` runs the rules and engine tests using Unity's bundled Mono on Windows. Run it from PowerShell with Unity installed at the default Hub location.

## Repository history

The initial feature commits reconstruct the December 16, 2026 project snapshot by topic using the source files' modification dates. The Git repository was initialized on December 22, 2026. The original snapshot had no Git history.
