# PILOT CAT — GAME DEVELOPMENT DOCUMENT (GDD) 

**Course:** CS077 — Action 12A: Independence Day (Finale)  
**Team Name:** Gateroller / Gaterollin  
**Contributors:** Vinh Khang Nguyen Pham, Roman Calles, Luisa Ramirez, Kevin F, Pascual Ramirez  
**Team Lead:** Vinh | **Coordinator:** Pascual | **Media Director:** Kevin  

---

## 🖼️ VISUAL ARTWORK & CONCEPT SHOWCASE

| FIGURE 1: DUKE PORTRAIT | FIGURE 2: SIDE-SCROLLER GAMEPLAY |
| :---: | :---: |
| <img width="169" height="168" alt="CS077_DUKE_PORTRAIT" src="https://github.com/user-attachments/assets/c88887f9-5d68-4862-a6c6-5f807d574e3f" /> | <img width="626" height="352" alt="CS077_SIDE_SCROLLER_GAMEPLAY" src="https://github.com/user-attachments/assets/99751aa2-2d7d-484a-a82c-98c7cb5dd158" /> |
| **Duke "Pilot Cat"** *(Rogue Smuggler with a Heart of Gold)* | **3D Side-Scroller Flight & Collectibles** |

---

## 📌 TABLE OF CONTENTS
1. [Game Overview & Narrative](#1-game-overview--narrative)
2. [Gameplay Mechanics & Controls](#2-gameplay-mechanics--controls)
3. [Level Design & Technical Architecture](#3-level-design--technical-architecture)
4. [Testing & Quality Assurance](#4-testing--quality-assurance)
5. [Team Matrix & AI Verification](#5-team-matrix--ai-verification)
6. [Final Requirements & Task Assignments](#6-final-requirements--task-assignments)
7. [Appendices](#-appendices)

---

## 1. GAME OVERVIEW & NARRATIVE

### 1.1 Premise & Vision
*Pilot Cat* is an original 3D side-scrolling arcade shooter built in **Unity 6 (URP)**. The concept came out of a collaborative 10-minute whiteboard brainstorm in Action 11B, where the team moved away from the VOID RUNNERS framework to create an original character, fictional world and central storyline.

The game features **Duke "Pilot Cat"**, an ace aviator flying his biplane (*The Viridescent Claw*) across the **Catlantic**. Duke flies freely around the screen while Cat Nip supplies, Fish Snacks, and Watch Dogs Order balloons stream in from the right over a slowly drifting sky.

### 1.2 Story & Lore
Duke, also known as Pilot Cat, is one of the most infamous felines in **Catlandia**. Under the tutelage of the legendary ace "Trigger" from Strangereal, Duke became an expert aviator. He now operates as an international Cat Nip smuggler, flying across the Catlantic into **K-9topia**.

Despite being relentlessly pursued by the **Watch Dogs Order** and the **International Cat Police**, Duke stays true to his feline roots.

**Duke's three favorite things:** 💤 Sleeping · ✈️ Flying · 🐈 His precious Cat Nip

**Secret identity:** Though branded a criminal, Duke anonymously funds local orphanages across **Settaria**, making him a hidden role model to the youth he supports.

* **Genre:** 3D Arcade Side-Scroller / Flight Shooter
* **Target Audience:** Casual gamers and arcade flight fans
* **Engine / Stack:** Unity 6.6 (6000.6.8f1) | URP | C# | TextMeshPro | Meshy AI (3D models)

> **Version note:** The project must be opened in Unity **6000.6.8f1 or newer**. Older Unity 6 versions (such as 6000.0.7f1) will not open it correctly.

### 1.3 Fictional World Reference
| Name | Category | Description |
| :--- | :--- | :--- |
| **Settaria** | World | The fictional world containing all continents and oceans |
| **Catlandia** | Continent | Duke's home continent and primary base |
| **Catlantic** | Environment | The vast ocean Duke navigates |
| **K-9topia** | Destination | Territory Duke flies into during his operations |
| **Duke the Pilot Cat** | Protagonist | The player, main character |
| **Golden Claw** | Vehicle | Duke's custom vintage biplane |
| **Cat Nip** | Collectible | The valuable resource central to the story |
| **Fish Snacks** | Collectible | Secondary resource used for defensive shields and unlocking the Market extraction route |
| **Watch Dogs Order** | Enemy Faction | International police authority pursuing Duke |
| **BossDogg** | Boss Antagonist | Watch Dogs commander who ambushes Duke after reaching an extraction beacon |
| **Rogue the Pirate Cat** | Antagonist | Duke's old friend from early age, reduced to a malicious entity due to jealousy and greed |
| **Madison the Golden Retriever** | Support | Duke's most trustworthy ally |
| **Trigger/3 Strikes** | Background Support | Legendary ace who trained Duke |

---

## 2. GAMEPLAY MECHANICS & CONTROLS

### 2.1 Core Gameplay Loop
```
[ Mission Briefing ] ➔ [ Dodge & Shoot Watch Dogs ] ➔ [ Collect 50 Cat Nip & Fish Snacks ] ➔ [ Extraction Beacon Appears ] ➔ [ Defeat BossDogg = Win ]
                                │                                                                 │
                                │                                                                 ├─ 3+ Fish = Gold Market Beacon (2x Score)
                                │                                                                 └─ <3 Fish = Green Orphanage Beacon (1x Score)
                                └─ Hit a Watch Dog / Boss Shot = Shot Down (Game Over)
```

### 2.2 Player Controls & Keyboard Shortcuts
| Control Input | In-Game Action | Engine Mechanics / Logic |
| :--- | :--- | :--- |
| **W / Up Arrow** | Ascend Aircraft / Navigate UI Up | `Input.GetAxis("Vertical")` translates +Y, clamped to screen; `ArrowKeySelect.cs` highlights previous menu button |
| **S / Down Arrow** | Descend Aircraft / Navigate UI Down | `Input.GetAxis("Vertical")` translates −Y, clamped to screen; `ArrowKeySelect.cs` highlights next menu button |
| **A / Left Arrow** | Move Left / Navigate UI Left | `Input.GetAxis("Horizontal")` translates −X, clamped to screen; `ArrowKeySelect.cs` moves UI selection |
| **D / Right Arrow** | Move Right / Navigate UI Right | `Input.GetAxis("Horizontal")` translates +X, clamped short of the spawn zone; `ArrowKeySelect.cs` moves UI selection |
| **Spacebar** | Fire / Quick-Start Briefing | `Input.GetKeyDown(KeyCode.Space)` instantiates a bullet prefab in flight, or starts the mission from Briefing if no button is selected |
| **Enter / Return** | Confirm Highlighted UI Button | Submits the currently selected `EventSystem` button across `MainMenu`, `BriefingPanel`, and `PauseMenuPanel` |
| **Tab (Hold)** | Inspect Cargo Hold | `Input.GetKey(KeyCode.Tab)` toggles `cargoPanel` showing live `Cat Nip` capacity and `Fish Snacks` count |
| **Esc / Pause Button** | Toggle Pause Menu | Opens/closes `PauseMenuPanel` (`Resume`, `Restart`, `Quit`) and freezes/restores `Time.timeScale` |
| **R** | Restart (after win or game over) | Reloads `MainScene` via `SceneManager` |

### 2.3 Scoring & Difficulty
* **Cat Nip:** +1 per bag collected. Collecting **50** sends in the Extraction Beacon.
* **Fish Snacks:** +1 per fish collected. Carrying **3 or more** Fish Snacks upon reaching extraction calls the gold **Catmerica Market Beacon** (`2×` final score); carrying fewer than 3 calls the green **Orphanage Beacon** (`1×` final score).
* **Kills:** +1 per Watch Dog balloon shot down.
* **Final Score:** `Cat Nip × Kills` (or `Cat Nip × Kills × 2` for a Market Delivery), shown on both the win and game-over screens.
* **Difficulty ramp:** every 10 Cat Nip, Watch Dogs spawn more often and fly faster.

| Cat Nip | Watch Dog spawn interval | Watch Dog speed |
| :---: | :---: | :---: |
| 0–9 | 1.00 s | 8 |
| 10–19 | 0.85 s | 9.5 |
| 20–29 | 0.70 s | 11 |
| 30–39 | 0.55 s | 12.5 |
| 40–49 | 0.40 s | 14 |

### 2.4 Characters & In-Game Assets
| Element | Gameplay Role | In-Game Object |
| :--- | :--- | :--- |
| **Duke / Pilot Cat** | Main playable character | `PilotCat_Aircraft` |
| **Golden Claw** | Player aircraft | Biplane model (child of `PilotCat_Aircraft`) |
| **Watch Dogs Order** | Main opposing faction | `Hazard` prefab (Watch Dog balloon) |
| **BossDogg** | Post-delivery boss enemy | `BossDogg` prefab / `BossDogg_Scene` |
| **Cat Nip** | Collectible and score resource | `CatNip` prefab, `Catnip_Icon` HUD sprite |
| **Fish Snacks** | Collectible for shields & Market extraction route | `FishSnack` prefab, `FishSnack_Icon` HUD sprite |
| **Madison the Golden Retriever** | Main support character | WIP |
| **Rogue the Pirate Cat** | Main Antagonist/Boss | WIP |
| **Trigger** | Duke's legendary flight instructor | Story only |

### 2.5 Feature Status
| Feature | Description | Status | Implemented By |
| :--- | :--- | :---: | :--- |
| Aircraft Movement | Control Duke's aircraft with keyboard input | ✅ Done | `PlayerMover.cs` |
| Multi-Axis Flight | Move horizontally and vertically | ✅ Done | `PlayerMover.cs` |
| Aircraft Banking | Tilt the aircraft while maneuvering | ✅ Done | `PlaneTilt.cs` |
| Propeller Animation | Continuously rotate the propeller | ✅ Done | `Spin.cs` |
| Environment Scrolling | Scrolling sky and ocean backgrounds | 🟡 Partial — sky and clouds done; ocean planned | `SkyPan.cs`, `BackgroundScroll.cs` |
| Projectile System | Fire projectiles with particle effects | ✅ Done | `Bullet.cs`, `BalloonPop` |
| Enemy Spawning | Generate obstacles and opposing entities | ✅ Done | `Spawner.cs` |
| Cat Nip & Fish Collection | Collect resources, inspect hold (`Tab`), and update HUD counters | ✅ Done | `PlayerMover.cs`, `ScoreKeeper.cs`, `CargoHold` |
| Multi-Stat Icon HUD | Top-left `HudPill` with Catnip, Fish, and Kills icons and dynamic counters | ✅ Done | `ScoreKeeper.cs`, `ModelToSprite.cs` |
| Keyboard UI Shortcuts | Arrow-key / WASD button highlighting and `Enter` confirmation on menus | ✅ Done | `ArrowKeySelect.cs`, `MainMenu.cs` |
| Mission Progression | Briefing, Market vs. Orphanage beacons, and BossDogg battle | ✅ Done | `ScoreKeeper.cs`, `MissionMachine`, `BossFight.cs` |

---

## 3. LEVEL DESIGN & TECHNICAL ARCHITECTURE

### 3.1 Scene Hierarchy (`MainScene.unity`)
* **Environment:** Panoramic skybox rotated slowly by `SkyPan.cs`; low-poly clouds (`Cloud` to `Cloud (4)`) drifting and wrapping via `BackgroundScroll.cs`.
* **Player:** `PilotCat_Aircraft` with kinematic Rigidbody, Box Collider, Audio Source, `PlayerMover.cs` and `FaceCamera.cs`. Child objects: biplane model (nose tilts with `PlaneTilt.cs`) and a `Propeller` (spinning via `Spin.cs`, looping engine audio).
* **Camera:** `Main Camera` carries the background music Audio Source.
* **Spawners:** `Spawner` (Cat Nip, random height), `FishSpawner` (Fish Snacks), and `HazardSpawner` (Watch Dogs, difficulty scaling), all using `Spawner.cs`.
* **Prefabs:** `CatNip`, `FishSnack`, `Hazard` (Watch Dog balloon), `Bullet`, `BeaconMarket`, `BeaconOrphanage`, `BossDogg`, `BalloonPop` (particle burst). Gameplay prefabs use trigger colliders and tags.
* **UI:** `Canvas` with `HudPill` (containing three nested icon-text stat groups: `CatnipStat`, `FishStat`, and `KillsStat`), `BriefingPanel`, `CargoPanel`, `BeaconAlertPill`, `PauseButton`, `PauseMenuPanel`, and `WinText` (end screen). Managed by `ScoreKeeper.cs` and `ArrowKeySelect.cs`.

### 3.2 Scripts
| Script | Purpose |
| :--- | :--- |
| `PlayerMover.cs` | 2D flight (W/A/S/D), screen clamping, shooting, pickup/hazard/beacon collisions, shoot and pickup audio |
| `ScrollLeft.cs` | Moves pickups, hazards and the beacon leftward; destroys them off-screen |
| `Spawner.cs` | Timed spawning at random heights; optional score-based difficulty scaling |
| `Bullet.cs` | Bullet movement, destroys hazards, damages BossDogg, counts kills, explosion sound and balloon-pop particles |
| `ScoreKeeper.cs` | Updates `HudPill` (`catNipText`, `fishText`, `killsText`), manages `CargoHold` (`Tab` overlay) and `MissionMachine`, triggers Market/Orphanage beacons, win/lose end screen, crash sound, stops music on crash, restart |
| `BossFight.cs` | Runs BossDogg intro, arena movement/shooting, player hearts UI, and boss health bar after beacon delivery |
| `ArrowKeySelect.cs` | Enables keyboard arrow-key / WASD button selection and `Enter` confirmation on menu and briefing panels |
| `MainMenu.cs` | Handles Main Menu scene loading and application quit |
| `ModelToSprite.cs` | Editor tool (`Assets/Editor`) that converts 3D prefabs (`CatNip`, `FishSnack`) into transparent 2D HUD sprites |
| `PlaneTilt.cs` | Eases the plane's nose up/down with vertical input |
| `FaceCamera.cs` | Turns the plane with the camera's line of sight so it stays side-on anywhere on screen |
| `BackgroundScroll.cs` | Drifting, wrapping background clouds |
| `SkyPan.cs` | Slow skybox rotation |
| `Spin.cs` | Propeller rotation |

### 3.3 C# Player Movement Script (`PlayerMover.cs`)
```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMover : MonoBehaviour
{
    [Header("Flight Parameters")]
    public float verticalSpeed = 8.0f;
    public float minY = -4f;
    public float maxY = 4f;
    public float horizontalSpeed = 7.0f;
    public float minX = -9f;
    public float maxX = 6f;

    [Header("Shooting")]
    public GameObject bulletPrefab;

    [Header("Audio Settings")]
    public AudioSource pickupAudio;
    public AudioClip shootSound;
    [Range(0f, 1f)] public float shootVolume = 0.3f;
    public AudioClip pickupSound;
    [Range(0f, 3f)] public float pickupVolume = 2f;

    void Update()
    {
        // Game is frozen after a win or game over
        if (Time.timeScale == 0f) return;

        // W/S or Up/Down = vertical, A/D or Left/Right = horizontal
        float vInput = Input.GetAxis("Vertical");
        float hInput = Input.GetAxis("Horizontal");
        Vector3 move = new Vector3(hInput * horizontalSpeed, vInput * verticalSpeed, 0f);
        transform.Translate(move * Time.deltaTime, Space.World);

        // Keep the plane on screen
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        transform.position = pos;

        // Spacebar shoots
        if (Input.GetKeyDown(KeyCode.Space) && bulletPrefab != null)
        {
            Vector3 spawnPos = transform.position + Vector3.right * 1.5f;
            Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
            if (pickupAudio != null && shootSound != null) pickupAudio.PlayOneShot(shootSound, shootVolume);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("CatNip"))
        {
            if (pickupAudio != null && pickupSound != null)
            {
                // Stack copies to go louder than 1
                float v = pickupVolume;
                while (v > 0f)
                {
                    pickupAudio.PlayOneShot(pickupSound, Mathf.Min(v, 1f));
                    v -= 1f;
                }
            }
            ScoreKeeper.catNip++;
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Hazard"))
        {
            // Crash: show the game-over screen
            if (ScoreKeeper.instance != null) ScoreKeeper.instance.Lose();
        }
        else if (other.CompareTag("Beacon"))
        {
            // Reached the extraction beacon: win
            if (ScoreKeeper.instance != null) ScoreKeeper.instance.Win();
        }
    }
}
```

### 3.4 Technical Notes & Fixes
* **Input:** Unity 6 defaults to the new Input System; *Active Input Handling* was set to **Both** so `Input.GetAxis` and keyboard UI shortcuts (`ArrowKeySelect.cs`) work together.
* **Dynamic HUD Layout:** Migrated `HudPill` from a single `ScoreText` string to three nested `Horizontal Layout Group` + `Content Size Fitter` containers (`CatnipStat`, `FishStat`, `KillsStat`) with 2D sprites generated via `ModelToSprite.cs` so counters resize dynamically without overlapping.
* **UI visibility:** The Game view occasionally stopped drawing UI; closing and reopening the Game tab fixed it. Test in **16:9**.
* **Git:** Long Meshy file names exceeded the Windows path limit and blocked commits; all imported assets were renamed to short names. The `Packages` folder had to be force-added so teammates get URP and TextMeshPro.
* **Missing `.meta` files:** The repo's root `.gitignore` (a Visual Studio template) contained `*.meta`, which silently excluded every Unity `.meta` file. Fixed by adding `!*.meta` as the first line of the PilotCat `.gitignore`, then committing the `.meta` files.
* **Audio:** Unity cannot import `.m4a`; audio was converted to WAV/OGG. Pickup and crash sounds stack `PlayOneShot` / `PlayClipAtPoint` calls to exceed Unity's 1.0 volume cap.
* **Camera:** The wide field of view causes some edge stretching; `FaceCamera.cs` keeps the plane side-on, and the remaining stretch was accepted for this build.

---

## 4. TESTING & QUALITY ASSURANCE

| Test ID | Component | Expected Result | Observed Result | Status |
| :---: | :--- | :--- | :--- | :---: |
| **TC-01** | Project Launch | Loads `MainScene` without errors | Scene loads and enters Play mode | **PASS** |
| **TC-02** | Flight Input | W/A/S/D move the plane, clamped on screen | Smooth movement; stops at screen edges | **PASS** |
| **TC-03** | Item Collision | Pickup destroys Cat Nip, plays audio, adds to score | Bag destroyed, sound plays, counter increases | **PASS** |
| **TC-04** | URP Materials | 3D models render textures cleanly | Imported models textured via URP Lit materials | **PASS** |
| **TC-05** | Shooting | Space fires a bullet that destroys Watch Dogs | Bullet destroys hazard, explosion plays, kills increase | **PASS** |
| **TC-06** | Hazard Collision | Hitting a Watch Dog shows game over with final score | "Shot Down!" screen with Cat Nip × Kills | **PASS** |
| **TC-07** | Win Condition | 50 Cat Nip spawns beacon; touching it leads to delivery | Beacon appears; triggers BossDogg & delivery ending screen | **PASS** |
| **TC-08** | Difficulty Ramp | Watch Dogs spawn faster and move faster every 10 Cat Nip | Visibly denser and faster waves at 30–40+ Cat Nip | **PASS** |
| **TC-09** | Restart | R restarts after win or game over | Scene reloads; score, fish, and kills reset to 0 | **PASS** |
| **TC-10** | Audio | Music loops in play; stops on crash; crash, shoot and pickup sounds play | Music cuts on crash, crash sound plays once | **PASS** |
| **TC-11** | Plane Tilt | Nose eases up on W, down on S, levels when released | Smooth tilt; propeller follows the model | **PASS** |
| **TC-12** | Balloon Pop | Shooting a Watch Dog spawns a red/white particle burst | Burst plays and cleans itself up | **PASS** |
| **TC-13** | Multi-Stat Icon HUD | Catnip (`0 / 50`), Fish (`0`), and Kills (`0`) update cleanly without overlap | All three icon-counter groups auto-size inside `HudPill` | **PASS** |
| **TC-14** | Keyboard Shortcuts | Arrow keys / WASD highlight menu buttons; `Enter` confirms; `Tab` shows cargo | Menu navigation, briefing start, and `Tab` cargo hold work via keyboard | **PASS** |

---

## 5. TEAM MATRIX & AI VERIFICATION

### 5.1 Production Team Roles & Ownership
| Contributor | Position | Deliverables & Responsibilities |
| :--- | :--- | :--- |
| **Vinh Khang Nguyen Pham** | Team Lead | Directed the project and coordinated technical development; C# engine architecture, Unity project setup, gameplay implementation and integration, build sync |
| **Roman Calles** | Developer | Unity build of the playable game; gameplay programming and C# implementation; asset sourcing; functional and QA testing; video evidence |
| **Luisa Ramirez** | Developer | Original story, character development, game design and narrative lore; project documentation, including the Attention Accord docs |
| **Kevin F** | Media Director | Visual presentation, promotional materials, graphics and project media |
| **Pascual Ramirez** | Coordinator | Team communication and task delegation; whiteboard facilitation; Git repo initialization and repository structure; documentation and submission evidence |
| **Paulina Ramirez** | Test Developer | Gameplay test development that collaborates with external play testers to gather feedback, identify issues, and improve overall game quality. |

> Individual contributions will be updated as team members complete their assigned requirements (see [Section 6](#6-final-requirements--task-assignments)).

### 5.2 AI Assistance & Verification (Course Requirement R5)
* **Claude (Anthropic):** Used as a step-by-step guide while building the game in Unity. Provided scripts (`PlayerMover`, `Spawner`, `ScoreKeeper`, `Bullet`, `BossFight`, etc.), troubleshooting (input system, UI visibility, Git path limits) and asset search. All steps were carried out by hand in the editor.
* **Gemini (Google):** Assisted with migrating `HudPill` to a multi-stat icon layout (`CatnipStat`, `FishStat`, `KillsStat`), creating the `ModelToSprite.cs` 3D-to-2D UI sprite generator, updating `ScoreKeeper.cs` and `BossFight.cs` HUD references, and updating the GDD.
* **Meshy AI:** Generated the biplane, Cat Nip bag and Watch Dog balloon 3D models from prompts and reference art; remeshed to game-ready polygon counts.
* **Verification Check:** Every script was tested in Play mode (see TC-01 to TC-14). `Input.GetAxis("Vertical")` was checked against Unity API documentation (returns −1.0 to 1.0).
* **Status:** **VERIFIED & ACTIVE**.

AI assistance may be used to support programming explanations, documentation and development research, under these documentation rules:

| Requirement | Description |
| :--- | :--- |
| **Prompt Records** | Record prompts and AI responses used for technical work |
| **Technical Verification** | Verify technical claims against appropriate documentation |
| **Code Testing** | Test generated or AI-assisted code in Unity |
| **Review Decisions** | Document whether suggestions were kept, modified, or rejected |
| **Supporting Evidence** | Preserve AI records, Unity screenshots, source code, and testing results |

---

## 6. FINAL REQUIREMENTS & TASK ASSIGNMENTS

### 6.1 Final Project Goals
The Gateroller team aims to turn *Pilot Cat* into a complete, playable, documented and publicly accessible game.

| Goal | Description |
| :--- | :--- |
| 🎨 **Creativity** | Present an original story, character, fictional world, and gameplay concept |
| 💻 **Development** | Deliver a functional Unity game with meaningful gameplay systems |
| 👥 **Collaboration** | Clearly document individual team contributions and responsibilities |
| 🧪 **Testing** | Demonstrate functional verification and external playtesting |
| 🌐 **Presentation** | Provide a public release, product website, and supporting project materials |

> **Immediate team objective:** Assign owners to all 11 remaining requirements, establish individual responsibilities, and begin implementation.

### 6.2 Master Task Assignment Tracker
| # | Requirement | Points | Task Owner | Status |
| :---: | :--- | :---: | :--- | :---: |
| R01 | Working Project Foundation | 150 | Everyone | IN PROGRESS |
| R02 | Save and Restore Progress | 50 | Roman + Luisa | IN PROGRESS |
| R03 | Branching Story or Mission State | 75 | Vinh | IN PROGRESS |
| R04 | Settings That Persist | 50 | Roman + Luisa | IN PROGRESS |
| R05 | Inventory or Structured Collection | 75 | Roman + Luisa | IN PROGRESS |
| R09 | Modular Architecture | 75 | Everyone | IN PROGRESS |
| R10 | Automated Regression Tests | 75 | Roman + Luisa | IN PROGRESS |
| R13 | External Playtest and Revision | 75 | Everyone | IN PROGRESS |
| R19 | Public Release on Approved Platform | 100 | Pascual | IN PROGRESS |
| R20 | Front-Facing HTML Product Page | 75 | Luisa | IN PROGRESS |
| R24 | Project T-Shirt Design + Mockup | 3 | Kevin | IN PROGRESS |
| R25 | AI-assisted promotional illustration | 3 | Kevin | IN PROGRESS |
| R26 | Project logo or title treatment | 3 | Kevin | IN PROGRESS |
| R27 | Illustrated Player Quick Start | 3 | Kevin | IN PROGRESS |
| | **TOTAL** | **731** | | |

### 6.3 Required Deliverables
| # | Requirement | Points | Required Deliverables |
| :---: | :--- | :---: | :--- |
| R01 | Working Project Foundation | 150 | Working source code and build, authored program logic, meaningful tests, run guide, evidence map, and individual explanation |
| R02 | Save and Restore Progress | 50 | Save meaningful player progress, close and reopen the game, demonstrate restoration, and handle invalid save files |
| R03 | Branching Story or Mission State | 75 | Implement at least two meaningful outcomes, define outcome conditions, and demonstrate state-transition testing |
| R04 | Settings That Persist | 50 | Create useful settings, validate changes, save settings, and demonstrate restoration after reopening. Settings must extend beyond the same progress data |
| R05 | Inventory or Structured Collection | 75 | Add, remove, and inspect items; test inventory limits and invalid actions |
| R09 | Modular Architecture | 75 | Show a module/class diagram, clear responsibilities and a change made without rewriting unrelated systems |
| R10 | Automated Regression Tests | 75 | Run normal, boundary, and failure tests; demonstrate a defect detected by the test suite |
| R13 | External Playtest and Revision | 75 | Obtain consent from at least three testers, document feedback, implement improvements, and provide retest evidence |
| R19 | Public Release on Approved Platform | 100 | Publish an accessible working build, provide versioned release notes, and include installation and run instructions on Steam or an approved equivalent |
| R20 | HTML Product Page | 75 | Create an original responsive website with screenshots, accurate features, credits, accessibility information, and a working release/download link |
| R24 | Project T-Shirt Design | 3 | Create an original project graphic, provide editable source or export, readable PNG, shirt mockup, and short explanation |
| R25 | AI-assisted promotional illustration | 3 | Create a project-specific concept or promotional render. Save the tool name, prompt, selected output, your revisions and credits. Label concept artwork clearly; it is not evidence of working gameplay. |
| R26 | Project logo or title treatment | 3 | Design a project-specific logo or title mark. Include the editable source, a clean export, one in-context use and a short explanation. No purchase or paid account is required. |
| R27 | Illustrated Player Quick Start | 3 | Create a one-page illustrated controls guide, include source and export, and document one person trying the instructions |

### 6.4 Task Status Definitions
| Status | Meaning |
| :--- | :--- |
| **NOT STARTED** | Work has not begun |
| **IN PROGRESS** | Assigned member is actively working |
| **NEEDS REVIEW** | Work is complete and awaiting verification |
| **COMPLETED** | Requirement is implemented and evidence collected |

---

## 📁 APPENDICES

* **Appendix A – Whiteboard Planning:** Collaborative planning based on *Attention First* principles.  
  👉 [View Whiteboard Evidence](https://github.com/saines007/CS077-Fall-2026-Team/tree/main/12-Week-12-Independence-Day/Action-12A/Evidence)
* **Appendix B – Workflow & Pipeline Structure:** Pre-planning ➔ Whiteboard Session ➔ Task Delegation ➔ Working Checkpoint Loops.
* **Appendix C – Credits & References:** Character concept and third-party asset credits.  
  👉 [View Credits Page](https://github.com/saines007/CS077-Fall-2026-Team/blob/main/12-Week-12-Independence-Day/Action-12A/CREDITS.md)

  | Asset | Source | License |
  | :--- | :--- | :--- |
  | Biplane, Cat Nip bag, Watch Dog balloon models | Generated with Meshy AI | Meshy terms of service |
  | Low-poly clouds | Chadderbox, "Low Poly Clouds (Free)", itch.io | Free, commercial use permitted by author |
  | Sky panorama | Poly Haven | CC0 |
  | Pickup sound | *(fill in source — changed from "Plingy Coin")* | *(fill in license)* |
  | Explosion sound | Kutejnikov, OpenGameArt | CC0 |
  | Shoot sound ("laserpew") | OpenGameArt | CC0 |
  | Background music | Solar Striker | (0_0) |
  | Crash sound | Solar Striker | *(fill in license)* |
  | 8-bits Character voices | 8bits sounds | *(fill in license)* |

* **Appendix D – Screenshots & Media:** Play Mode tests, inspector setups, console logs, and gameplay captures (`2026-11-14_21-30-49.mp4`, `2026-11-15_17-24-12.mp4`).
* **Appendix E – Development Evidence Map:**

  | Evidence | Purpose |
  | :--- | :--- |
  | Unity Editor Screenshots | Show project organization and scene setup |
  | Play Mode Demonstrations | Show actual gameplay functionality |
  | C# Source Code | Demonstrate authored program logic |
  | Game Design Document | Document story, gameplay, and design decisions |
  | Testing Results | Demonstrate functionality and identify issues |
  | Individual Contributions | Show each member's completed work |

---

<p align="center"><b><i>Pilot Cat</i> — A Gateroller Original.</b><br>"Meow!" 🐈✈️</p>
