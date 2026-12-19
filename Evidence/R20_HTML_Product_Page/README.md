<div align="center">

# 🌐 Pilot Cat — HTML Product Page

**By Luisa Ramirez** · Team Gateroller (`CS077`)

[![Live Site](https://img.shields.io/badge/Live%20Website-pilot--cat.vercel.app-16a34a?labelColor=2a140c)](https://pilot-cat.vercel.app/)
[![Release](https://img.shields.io/badge/Release-v1.0.1%20Das%20Finale-f4be37?labelColor=2a140c)](https://github.com/vnp3960/CS077-Gaterollers_Das-Finale/releases/tag/1.0.1_Finale_Refined)

[Visit Live Website](https://pilot-cat.vercel.app/) · [Source (`index.html`)](index.html) · [Leaderboard Proxy (`api/leaderboard.js`)](api/leaderboard.js) · [Reviews API (`api/reviews.js`)](api/reviews.js) · [Play on itch.io](https://gateroller.itch.io/pilot-cat-skies-of-settaria)

</div>

---

## 📖 Overview

The Pilot Cat product page ([index.html](index.html), deployed on Vercel at [pilot-cat.vercel.app](https://pilot-cat.vercel.app/) with serverless endpoints in [api/leaderboard.js](api/leaderboard.js) and [api/reviews.js](api/reviews.js)) is an original responsive website styled around the game's golden-hour Catlantic sky, animated SVG biplane, and parchment-and-espresso UI cards.

- **Live Cloud Leaderboard:** Pulls real-time top scores from Unity Leaderboards (`pilot_cat_high_scores`) via `/api/leaderboard`, converting 0-based UGS ranks to `#1`/`#2`/`#3` podium badges and stripping Unity Auth `#` suffixes.
- **Universal Player Reviews:** Visitors can submit 1–5 star ratings and pilot feedback via the **Leave a Pilot Review** form (`#reviews`), stored universally in Upstash Redis through [api/reviews.js](api/reviews.js) (`/api/reviews`) so all visitors see live shared reviews.
- **v1.0.1 Das Finale Story, Features & Media:** Presents Duke's story and the **BOSSDOGG** dossier (leader of the Watch Dogs Order flying the fortified sky airship) with an interactive **Declassify** toggle, accurate V1.0+ mechanics (gun heat, risk-zone & difficulty multipliers, and the `Tab` Cargo Powerups table), and 4 high-resolution in-game screenshots inside a keyboard-accessible lightbox modal.
- **Accessibility, Credits & Working Downloads:** Includes semantic landmarks, skip link, focus rings, `prefers-reduced-motion` support, a full keyboard controls table, Team Gateroller & tool credits, and working release links to [GitHub Releases (`1.0.1_Finale_Refined`)](https://github.com/vnp3960/CS077-Gaterollers_Das-Finale/releases/tag/1.0.1_Finale_Refined) and [itch.io](https://gateroller.itch.io/pilot-cat-skies-of-settaria).

---

## 🧩 Site Structure & Releases

| Section | Highlights | Source / Links |
| :--- | :--- | :--- |
| **Live Leaderboard** | Live top pilots via Unity Leaderboards REST proxy (`/api/leaderboard`) | [index.html](index.html) · [api/leaderboard.js](api/leaderboard.js) |
| **Shared Player Reviews** | Universal star-rating & pilot review wall persisted via Upstash Redis (`/api/reviews`) | [index.html](index.html) · [api/reviews.js](api/reviews.js) |
| **v1.0.1 Downloads** | `Pilot.Cat.v1.0.1.exe` (`77.6 MB`) · `Pilot.Cat.v1.0.1.zip` (`101.6 MB`) · `PilotCat1.0.1.HTML.zip` (`77.2 MB`) | [GitHub Releases](https://github.com/vnp3960/CS077-Gaterollers_Das-Finale/releases/tag/1.0.1_Finale_Refined) · [itch.io](https://gateroller.itch.io/pilot-cat-skies-of-settaria) |
| **Story, Features & Powerups** | Declassified briefing & BOSSDOGG dossier, `Tab` Cargo Powerups table, 12-shot gun heat, `×1/×2/×3` multipliers | [index.html](index.html) |
| **Accessibility & Credits** | Keyboard controls (`WASD`/Arrows, `Space`, `E`, `Tab`+`Enter`, `L`, `Esc`/`P`), Team Gateroller & tool credits | [index.html](index.html) |

---

## 📸 In-Game Screenshots

| Main Menu (`V1.0.0`) | Beacon & Cargo Run |
| :---: | :---: |
| ![Updated Main Menu](CS077_WEBSITE_MENU.png) | ![Beacon Objective](CS077_WEBSITE_BEACON.png) |

| BOSSDOGG Airship Fight | Special Delivery Summary |
| :---: | :---: |
| ![Bossdogg Battle](CS077_WEBSITE_BOSSDOG.png) | ![Victory Summary](CS077_WEBSITE_VICTORY.png) |
