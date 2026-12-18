# Individual Explanation
**Roman Calles** (GitHub: BroMaan)

Pilot Cat is a 2D side-scrolling arcade shooter made in Unity 6000.6.8f1 by Team Gateroller. You play as Duke, a pilot cat smuggling Cat Nip across the Catlantic while the Watch Dogs try to shoot him down. You fill your hold with 50 Cat Nip, grab Fish Snacks for shields, deliver to either the Catmerica Market or the Settaria Orphanage, and then have to beat BOSSDOGG to finish the run.

## What I built
I started the Unity project and built the first playable version, then kept adding systems on top of it.

- **Core gameplay:** plane movement and tilt, the scrolling sky and background, the spawners for Watch Dogs, Cat Nip and Fish Snacks, bullets, and the Fish Snack shield (E spends 3 fish).
- **Mission and endings:** the mission state machine (Briefing → Flying → Extraction → Boss Fight → ending), the Market and Orphanage beacons, and the Shot Down ending.
- **Boss fight:** set up the BOSSDOGG model and its propellers, the boss fight, boss bullets and health, and tuned it to be harder.
- **Menus:** the main menu, mission briefing, controls page, a title image that bobs along with the menu plane, and the Settings menu with Easy / Normal / Hard difficulty that stays saved after the game is closed.
- **Balance update:** players could camp at the far left and spam bullets, so I added score zones (×1 / ×2 / ×3 the further forward you fly), a gun overheat bar, Watch Dogs that weave and spawn spaced apart, and a difficulty score multiplier (Easy ×1, Normal ×1.5, Hard ×2). I used bot simulations to check that the riskier zones and Hard mode actually pay off.
- **Music:** swapped in the menu, level, boss and game-over tracks.

## How the code is organized
The game rules are plain C# classes in their own `PilotCat.Core` assembly (`CargoHold`, `MissionMachine`, `Health`, `Overheat`, `ScoreRules`, `DifficultyRules`, `SpacingRules`, `WeaveRules`). The Unity scripts in `Assets/Scripts` handle what you see and call those classes for the rules. That way the rules can be tested without opening a scene.

## Testing
I wrote the NUnit EditMode test fixtures in `Assets/Tests`. Each one has normal, boundary and failure tests, for example the 50th Cat Nip fitting in the hold but the 51st being refused, or a damaged saved difficulty falling back to Normal instead of crashing. The suite is at 66/66 passing.

## What I learned
I learned how to use Unity on this project, starting from nothing: setting up scenes, prefabs and colliders, working in the Inspector, building UI with Canvases and TextMeshPro, and running tests with the Test Runner. Keeping the rules separate from the Unity objects made bugs much easier to find, because a failing test points straight at the problem. I also learned how to work in one repo with six people, including resolving merge conflicts in scene files, and how to balance a game with numbers instead of guessing.
