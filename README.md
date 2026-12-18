# 🐈 Pilot Cat: Skies of Settaria
**CS077 Finale Project Documentation & Team Charter** · **Team Gateroller (Gaterollin)**

> **Live Product Page:** [https://pilot-cat.vercel.app/](https://pilot-cat.vercel.app/) · **Milestone:** Action 12A — Independence Day

---

## 📌 Executive Summary
**Pilot Cat** is an original 2D side-scrolling aircraft game built in Unity by **Team Gateroller**. Conceived during a 10-minute whiteboard session in Action 11B as a complete departure from the *VOID RUNNERS* framework, the project introduces an original world, cast, and narrative.

* **The Premise:** Players pilot the *Golden Claw* biplane as **Duke ("Pilot Cat")**, an ace Catlandian aviator trained by the legendary **Trigger**. Flying across the **Catlantic** toward **K-9topia**, Duke smuggles high-value **Cat Nip** while evading the **Watch Dogs Order** and the **International Cat Police**.
* **The Twist:** Despite his outlaw reputation, Duke secretly donates his smuggled earnings to fund orphanages across **Settaria**.
* **Character Traits:** 💤 Sleeping · ✈️ Flying · 🐈 Collecting Cat Nip

---

## 👥 Team Roster & Ownership

| Role | Member | Primary Responsibilities |
| :--- | :--- | :--- |
| **Team Lead** | Vinh Khang Nguyen Pham | Project direction, technical coordination, Unity gameplay architecture & integration. |
| **Coordinator** | Pascual Ramirez | Team communication, task delegation, repository structure, and submission evidence. |
| **Developer** | Roman Calles | Gameplay programming, C# systems implementation, and functional testing. |
| **Developer** | Luisa Ramirez | Narrative design, character development, game design, and documentation. |
| **Media & PR** | Kevin F | Visual presentation, promotional graphics, branding assets, and project media. |
| **Test Developer** | Paulina Ramirez | Gameplay test development that collaborates with external play testers to gather feedback, identify issues, and improve overall game quality. | 

---

## 🌍 World & Cast Reference

| Entity | Classification | Role in Story & Gameplay |
| :--- | :--- | :--- |
| **Settaria** | World | Overarching fictional world containing all continents and oceans. |
| **Catlandia / K-9topia** | Territories | Duke's home continent (Catlandia) and target smuggling territory (K-9topia). |
| **Catlantic** | Environment | The expansive ocean setting where flight missions take place. |
| **Duke (Pilot Cat)** | Protagonist | Playable feline ace piloting the custom vintage biplane, the **Golden Claw**. |
| **Cat Nip** | Collectible | Primary smuggling resource that drives scoring and progression. |
| **Watch Dogs Order** | Opposing Faction | International police force pursuing Duke across the skies. |
| **BossDogg** | Boss Antagonist | Commander of the Watch Dogs Order who ambushes Duke in his armored purple-and-gold airship after Duke reaches an extraction beacon (dodges shots, fires 4–5 bullet bursts, drops bonus cargo at 75%/50%/25% HP, and enrages below 50% HP). |
| **Rouge** | Concept / WIP Antagonist | Duke's childhood friend from early concept/lore notes; **BossDogg** serves as the implemented in-game final boss. |
| **Mason** | Ally / Support | Childhood friend providing Watch Dogs intel and in-flight radio support. |
| **Trigger** | Mentor | Legendary flight ace from Strangereal who trained Duke. |

---

## ⚙️ Gameplay Systems & Unity Architecture

| System | Gameplay Function | Core C# Scripts |
| :--- | :--- | :--- |
| **Flight & Controls** | Multi-axis horizontal/vertical movement, dynamic banking tilt, and propeller spin. | `PlayerMover.cs`, `PlaneTilt.cs`, `Spin.cs` |
| **World & Camera** | Parallax sky/ocean scrolling, moving obstacles, and camera-facing sprites. | `BackgroundScroll.cs`, `ScrollLeft.cs`, `SkyPan.cs`, `FaceCamera.cs` |
| **Combat, Heat & Spawning** | Projectile firing, 12-shot gun overheat gauge, particles, and automated enemy/obstacle waves. | `Bullet.cs`, `GunHeat.cs`, `Overheat.cs`, `Spawner.cs` |
| **Boss Encounter (BossDogg)** | Post-delivery airship ambush with 35 HP, shot dodging, burst fire, cargo drops, enraged phase, hearts HUD, and boss health bar. | `BossDogg.cs`, `BossFight.cs`, `BossBullet.cs` |
| **Scoring, Cargo & Persistence** | Cat Nip (`50` cap) & Fish Snacks cargo hold, `CARGO TIERS` (`Tab`), mission states, risk-zone/difficulty multipliers, save validation, and cloud leaderboard. | `ScoreKeeper.cs`, `CargoHold.cs`, `CargoTierMenuController.cs`, `SaveManager.cs` |

---

## 📋 Master Requirements Tracker (812 Points)

> **Immediate Objective:** Assign an owner to each requirement below and update status tags (`NOT STARTED`, `IN PROGRESS`, `NEEDS REVIEW`, `COMPLETED`) as milestones are verified.

| # | Requirement | Pts | Owner | Status |
| :---: | :--- | :---: | :--- | :--- |
| **R01** | **Working Project Foundation** | 150 | `Everyone` | `Completed` |
| **R02** | **Save and Restore Progress** | 50 | `Luisa + Roman` | `Completed` |
| **R03** | **Branching Story or Mission State** | 75 | `Vinh` | `Completed` |
| **R04** | **Settings That Persist** | 50 | `Luisa + Roman` | `Completed` |
| **R05** | **Inventory or Structured Collection** | 75 | `Luisa + Roman` | `Completed` |
| **R09** | **Modular Architecture** | 75 | `Luisa + Roman` | `Completed` |
| **R10** | **Automated Regression Tests** | 75 | `Luisa + Roman` | `Completed` |
| **R13** | **External Playtest and Revision** | 75 | `Paulina` | `Completed` |
| **R19** | **Public Release on Approved Platform** | 100 | `Kevin + Pascual` | `Completed` |
| **R20** | **Front-Facing HTML Product Page** | 75 | `Luisa` | `Completed` |
| **R24** | **Project T-Shirt Design + Mockup** | 3 | `Kevin` | `Completed` |
| **R25** | **AI-assisted promotional illustration** | 3 | `Kevin` | `Completed` |
| **R26** | **Project logo or title treatment** | 3 | `Kevin` | `Completed` |
| **R27** | **Illustrated Player Quick Start** | 3 | `Kevin` | `Completed` |

<details>
<summary><strong>📂 View Detailed Deliverable Criteria (Click to Expand)</strong></summary>

<br>

R01. **Working Project Foundation (150 pts):** Working source code and build, authored program logic, meaningful tests, run guide, evidence map, and individual explanation.
R02. **Save and Restore Progress (50 pts):** Save meaningful player progress, close and reopen the game, demonstrate restoration, and handle invalid save files.
R03. **Branching Story or Mission State (75 pts):** Implement at least two meaningful outcomes, define outcome conditions, and demonstrate state-transition testing.
R04. **Settings That Persist (50 pts):** Create useful settings, validate changes, save settings, and demonstrate restoration after reopening (separate from progress data).
R05. **Inventory or Structured Collection (75 pts):** Add, remove, and inspect items; test inventory limits and invalid actions.
R10. **Automated Regression Tests (75 pts):** Run meaningful normal, boundary and failure tests. Show a defect the suite detects.
R13. **External Playtest and Revision (75 pts):** Obtain consent from at least three testers, document feedback, implement improvements, and provide retest evidence.
R19. **Public Release (100 pts):** Publish an accessible working build with versioned release notes and installation/run instructions on an approved platform.
R20. **HTML Product Page (75 pts):** Responsive website with screenshots, accurate features, credits, accessibility info, and a working release/download link.
R24. **Project T-Shirt Design (3 pts):** Original project graphic, editable source or export, readable PNG, shirt mockup, and short explanation.
R26. **Project logo or title treatment (3 pts):** Design a project-specific logo or title mark. Include the editable source, a clean export, one in-context use and a short explanation. Use a separate artifact from the T-shirt graphic.
R27. **Illustrated Player Quick Start (3 pts):** One-page illustrated controls guide (source + export) and documentation of one person trying the instructions. 

</details>

---

## 🛡️ Governance, Evidence & Project Standards

* **Evidence Standards:** All submissions are backed by Unity Editor scene screenshots, Play Mode captures, authored C# scripts, testing logs, and individual contribution records.
* **AI Verification Protocol:** Any AI-assisted technical work requires logged prompts/responses, verification against official Unity documentation, in-engine testing, and documented review decisions (kept, modified, or rejected).
* **Core Presentation Pillars:** 🎨 Original Creativity · 💻 Functional Unity Architecture · 👥 Transparent Collaboration · 🧪 Verified Testing · 🌐 Public Accessibility

---

*Pilot Cat: Skies of Settaria — An Original Production by Team Gateroller.* 🐈✈️
