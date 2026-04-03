<div align="center">

<img src="https://img.shields.io/badge/version-v1.1-FF6600?style=for-the-badge&labelColor=050C1A" />
<img src="https://img.shields.io/badge/platform-Windows-4B9FE8?style=for-the-badge&labelColor=050C1A" />
<img src="https://img.shields.io/badge/.NET-8.0-purple?style=for-the-badge&labelColor=050C1A" />
<img src="https://img.shields.io/badge/license-MIT-3AE87A?style=for-the-badge&labelColor=050C1A" />

# CS2 RPC
### Discord Rich Presence for Counter-Strike 2

**Real-time match stats, map, team, HP and K/D — live on your Discord profile.**  
No setup required. No accounts. No data collection. 100% local.

[**⬇ Download v1.1**](../../releases/latest) · [Report a Bug](../../issues) · [Steam Profile](https://steamcommunity.com/id/rememberMeSIMo/)

</div>

---

## What it looks like on Discord

```
Playing Counter-Strike 2
────────────────────────────────────────────────
Competitive  •  Dust II
🏆 CT 7  :  7 T  |  Round 15  |  ❤ 75  |  K/D 2.40  |  ★ 2
⏱ 0:23
[ Steam Profile ]  [ Get CS2 ]
```

---

## Requirements

| | Requirement | Notes |
|---|---|---|
| ✅ | **Windows 10 or 11** | 64-bit only |
| ✅ | **.NET 8 Desktop Runtime** | Free — [download here](https://dotnet.microsoft.com/download/dotnet/8.0) if the app doesn't open |
| ✅ | **Discord Desktop App** | Must be running — browser Discord does NOT work |
| ✅ | **Counter-Strike 2** | Any version, free to play |

---

## Installation

> **⚠ Windows may show a security warning** when running the exe for the first time because it is unsigned.  
> Click **"More info" → "Run anyway"** to proceed. Full source code is available here to verify.

### Step 1 — Download
Click **[Download v1.1](../../releases/latest)** and download `CS2RPC_v1.1.zip`.  
Do **not** download "Source code" — that is for developers only.

### Step 2 — Extract
Right-click the zip → **Extract All** → choose a permanent folder like `C:\CS2RPC\`.  
Do **not** run the app directly from inside the zip file.

### Step 3 — Install .NET 8 (if needed)
If the app doesn't open, download [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) → install → try again.

### Step 4 — Run CS2RPC.exe
Double-click **`CS2RPC.exe`**.  
The app automatically creates the CS2 config file — no manual file editing needed.

### Step 5 — Play
Open **Discord first**, then open **CS2**.  
Your Discord profile updates with live stats within seconds automatically.

### Step 6 — (Optional) Steam Profile Button
Paste your Steam profile URL into the app and click **Save**.  
A clickable button appears on your Discord presence linking to your Steam.

---

> **ℹ CS2 Config File — Created Automatically**  
> The app writes `gamestate_integration_cs2rpc.cfg` into your CS2 folder on every launch.  
> If CS2 is on an unusual drive (G:\\ etc.), copy the cfg file from the app folder to:  
> `...\Counter-Strike Global Offensive\game\csgo\cfg\` once manually.

---

## Features

| Feature | Description |
|---|---|
| 📊 **Live Match Stats** | HP, K/D ratio, assists, MVP stars and score update in real time |
| 🗺️ **Map Thumbnails** | All Competitive, Casual, Wingman, Arms Race and Retakes maps with images |
| 👁️ **Spectating Detection** | Detects team switches and spectating mid-match automatically |
| 💣 **Bomb Events** | Shows planted / defused / exploded on your Discord profile live |
| 🔗 **Steam Profile Button** | Optional clickable button linking to your Steam profile |
| 🎮 **Lobby Detection** | Shows game mode and party size while queuing (e.g. `🎮 ? / 5`) |
| ⚙️ **Fully Configurable** | Toggle each stat on/off. Runs in system tray. Start with Windows option |
| 🔒 **100% Local** | No servers, no accounts, no data collection. Everything stays on your machine |

---

## Discord Emoji Guide

| Emoji | Meaning |
|---|---|
| 🏆 | Team score — CT score : T score |
| ❤ | Current HP while alive |
| ☠ | Dead — eliminated this round |
| ★ | MVP stars earned this match |
| 👁 | Spectating another player |
| 💣 | Bomb planted — bomb is live |
| ✅ | Bomb defused — CT wins the round |
| 💥 | Bomb exploded — T wins the round |
| 🎮 | In lobby — searching for a match |
| ⏱ | Warmup phase before the match starts |

---

## Supported Game Modes

`Competitive` `Premier` `Wingman` `Casual` `Deathmatch` `Arms Race` `Retakes` `Danger Zone` `Scrimmage` `Workshop Maps`

---

## Known Limitations

**CS2 Lobby Screen** — Discord shows "Not in a match" while browsing the map selection screen. CS2 does not send any data until you press GO. This is a CS2 limitation and cannot be fixed.

**Antivirus Warning** — Some antivirus flags unsigned executables. Full source code is here — build it yourself with Visual Studio if preferred.

**Non-standard Steam Library** — If CS2 is on G:\\, H:\\ etc., copy `gamestate_integration_cs2rpc.cfg` from the app folder to CS2's cfg folder once manually.

---

## Building from Source

```bash
git clone https://github.com/rememberMeSIMo/CS2-RPC.git
cd CS2-RPC
dotnet build
dotnet run
```

Requires Visual Studio 2022 or .NET 8 SDK. All NuGet packages restore automatically.

---

## License

MIT — use freely, just keep the credits.

---

<div align="center">

Made by [rememberMeSIMo](https://steamcommunity.com/id/rememberMeSIMo/) · [GitHub](https://github.com/rememberMeSIMo)

*Not affiliated with Valve Corporation or Counter-Strike 2.*

</div>
