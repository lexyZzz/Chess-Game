# Chess

Local two-player chess in Unity 6 with a comic-style title screen, a move review panel and a replayable checkmate animation.

## [▶ Play in your browser](https://lexyzzz.github.io/Chess-Game/)

Choose **Local Play** to play with someone on the same device. Tap or click a piece, then a marked square. No installation or sign-in is needed. Refreshing the page clears the current match.

[![Play Chess](Assets/Chess/Resources/TitlePoster.png)](https://lexyzzz.github.io/Chess-Game/)

## Play on Windows

**[Download Chess for Windows (64-bit)](https://github.com/lexyZzz/Chess-Game/releases/download/v1.0.0/Chess-Windows-x64.zip)** · [Release notes](https://github.com/lexyZzz/Chess-Game/releases/tag/v1.0.0)

1. Right-click the downloaded ZIP and choose **Extract All**.
2. Open the extracted `Chess` folder and double-click **Chess.exe**. Keep the other files and folders beside it.
3. Choose **Local Play**. Select a piece and then a marked square. Use **Flip** to switch perspective or **Undo** to take back a move.

You can play offline without installing Unity.

**Review** lets you step through positions, compare up to three candidate moves and see how the last move scored. Positive scores favor White. The offline engine searches three plies with limited tactical extensions. Treat the evaluations and move grades as estimates.

To see the finisher quickly, play **1. f3 e5 2. g4 Qh4#**. Choose **Replay** to watch again or **Board** to return to the final position.

## Development

GitHub Pages serves the browser port from `docs/` on `main`. It uses JavaScript modules and a Web Worker for analysis. Run `node Tests/web.mjs` with Node.js 24 to check the browser rules and analysis. Serve `docs/` over HTTP for local play. The artwork in that folder is copied from `Assets/Chess/Resources/`.

Open the source project in Unity Hub with editor **6000.0.79f1**. Open `Assets/Scenes/SampleScene.unity` and press Play.

- `Assets/Chess/Position.cs` and `Match.cs` implement move legality and game history.
- `Assets/Chess/ChessBoard*.cs` manage the board, menus, review and victory sequence.
- `Assets/Chess/ReviewEngine.cs` ranks moves and assigns grades.
- `Tests/Run.ps1` runs the rules and engine tests using Unity's bundled Mono on Windows. Run it from PowerShell with Unity installed at the default Hub location.


