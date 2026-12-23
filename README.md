# Jackpot Slot Machine

A three-reel 2D slot game built with **Unity 6.2 (6000.2.3f1)** and C# for the Underpin Technologies assignment. The full Unity project and a playable [WebGL build](Build/WebGL/) are included. All credits are virtual and reset when the game reloads.

## Play in a browser

Run a local HTTP server from the repository root. The included build is uncompressed, so a standard Python 3 server works.

**Windows**

```powershell
py -3 -m http.server 8000 --bind 127.0.0.1 --directory Build/WebGL
```

**macOS or Linux**

```sh
python3 -m http.server 8000 --bind 127.0.0.1 --directory Build/WebGL
```

Open [http://127.0.0.1:8000/](http://127.0.0.1:8000/) in a WebGL-capable browser. Leave the terminal running while playing. Press **Ctrl+C** to stop the server. Opening `index.html` directly can prevent the browser from loading the game data.

## How to play

1. Start with **500 G** and select **10 G**, **50 G** or **100 G**.
2. Press **SPIN**. The game deducts the bet once and locks the controls until the reels stop.
3. Check the three symbols between the gold markers. Only the center line pays. A match highlights the corresponding row in the paytable.

| Three matching symbols | Multiplier | 10 G bet | 50 G bet | 100 G bet |
| --- | ---: | ---: | ---: | ---: |
| Seven | 30× | 300 G | 1,500 G | 3,000 G |
| BAR | 15× | 150 G | 750 G | 1,500 G |
| Bell | 10× | 100 G | 500 G | 1,000 G |
| Cherry | 5× | 50 G | 250 G | 500 G |

The table shows the full amount credited after the stake is deducted. For example, starting with 500 G and betting 100 G leaves 400 G. Three bells then pay 1,000 G, bringing the balance to **1,400 G**. A miss leaves 400 G.

Unaffordable bets are disabled. If the selected bet becomes too high, the game falls back to 10 G. Below 10 G, **NEW GAME** restores the starting balance.

## Design approach

- **Outcome first.** Each [SlotReel](Assets/Scripts/SlotReel.cs) draws one of four positions using Unity's integer `Random.Range` at spin start. Each strip contains one of each symbol. The animation follows that choice, so frame rate does not decide the result.
- **Reel motion.** [ReelMotion](Assets/Scripts/ReelMotion.cs) computes travel from elapsed time. The reels accelerate, cruise and brake at staggered intervals. A short settling movement brings each symbol back to the exact center. Reusing four masked cells per reel keeps the symbols aligned during motion.
- **One settlement per spin.** [ReelSpinner](Assets/Scripts/ReelSpinner.cs) coordinates all three reels. [CoinSession](Assets/Scripts/CoinSession.cs) handles the balance and payout rules independently of the UI, making every combination easy to test. [CoinPanel](Assets/Scripts/CoinPanel.cs) displays the results.
- **Extra feedback.** The game highlights winning rows and plays a reel roll, individual stop clicks and a coin sound on wins. It uses a single payline without bonus rounds or free spins.

## Open, verify and rebuild in Unity

1. Open the repository root in Unity Hub with **6000.2.3f1**. Open [MainGame.unity](Assets/Scenes/MainGame.unity) and press **Play**. The scene is already configured.
2. Run **Tools → Jackpot → Verify Payouts**. It checks all 64 center-line outcomes at each bet, covering **192 cases, 12 wins and 180 misses**, plus credit limits, duplicate settlement and restart.
3. To check the included build, run **Tools → Jackpot → Verify WebGL Files**. This checks the loader, framework, data file and WebAssembly header.
4. For a fresh build, install Web Build Support and activate **Web** under **File → Build Profiles**. Move the existing `Build/WebGL` folder outside the repository as a backup. The build command requires an empty destination.
5. With `MainGame` saved and Play Mode stopped, select **Tools → Jackpot → Build WebGL and Run Locally**. Test all three bets and confirm that repeated clicks during a spin do not deduct additional credits.

## Assets and organization

The supplied cabinet, background and symbol sprites are in [Assets/Art](Assets/Art/). The [ReelRig prefab](Assets/Prefabs/ReelRig.prefab) provides the reels. The scene contains the UI, and C# drives the animations. `Assets/UI` and `Assets/Animations` are reserved for standalone assets. [Assets/Sounds](Assets/Sounds/) contains three WAV effects created with OpenAI Sound. [Assets/Editor](Assets/Editor/) contains the setup, validation and build commands.
