# CloneSpotify

A full-stack Spotify Web Player clone built with **ASP.NET Core MVC**, **Entity Framework Core (SQLite)**, **ASP.NET Core Identity**, **Tailwind CSS**, **Alpine.js**, and **HTMX**.

## Key Features

- **SPA-like Persistent Playback:** Seamless navigation via HTMX (`hx-boost="true"`) that swaps only the main content area without interrupting audio or video playback.
- **Dual Audio/Video Engine:** Plays local files and 30-second iTunes previews via HTML5 `<audio>`, and resolves full tracks via the **YouTube IFrame API** with automatic fallback.
- **Global Online Search:** Combines the local SQLite database with live iTunes catalog search right from the main search bar.
- **Auto-Mix Playlist Generator:** Automatically builds balanced 20–50 track playlists of similar genres with zero duplicates on search and playback (including a dedicated `Playlists` tab card).
- **Library & Liked Songs:** Save both local and online tracks to **Liked Songs** (online tracks are persisted to SQLite on like), create custom playlists, and follow artists.
- **Player Controls:** Play/Pause, Next/Previous, Shuffle, Repeat (Off / All / One), Seek bar, Volume/Mute, Queue management with auto-fill, and a persistent 6-band Equalizer.
- **Authentication & Portals:** Registration, login, guest preview mode, user profile settings, **What's New** feed, **Browse Categories**, and portals for **Account**, **Premium**, **Support**, and **For Artists**.

## Tech Stack

- **Backend:** ASP.NET Core MVC (.NET 8 / .NET 10), C#
- **Database:** Entity Framework Core (Code First) + SQLite (`spotify.db`)
- **Auth:** ASP.NET Core Identity
- **Frontend:** Razor Views (`.cshtml`), Tailwind CSS (CDN), Alpine.js (CDN), HTMX (CDN)
- **External APIs:** iTunes Search API, YouTube Data API v3 & YouTube IFrame API

## Project Structure

```text
CloneSpotify/
├── Backend/
│   ├── Controllers/         # Core MVC & Mix controllers (Home, Search, Media, Library, Mix, etc.)
│   ├── Data/                # ApplicationDbContext (EF Core) & DbSeeder
│   ├── Models/              # Entity models (Artist, Album, Track, Playlist, etc.)
│   └── ViewModels/          # View models for pages and partials
├── Frontend/
│   ├── Controllers/         # PlaybackController (/api/playback/resolve, /api/playback/search)
│   ├── Services/            # ItunesSearchService & YouTubeTrackResolverService
│   └── Views/               # Razor views, HTMX-boosted layout & persistent player
├── Data/                    # track_resolve_cache.json (cached YouTube matches)
├── appsettings.json         # App configuration (YouTube API key stored in User Secrets)
└── Program.cs               # App startup, DI, Identity & database setup
```

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/studyXlab/CloneSpotify.git
cd CloneSpotify/CloneSpotify
```

### 2. Configure YouTube API Key (optional, for full tracks)

Keep `YouTube:ApiKey` empty in `appsettings.json` and store your key in **User Secrets**:

```bash
dotnet user-secrets set "YouTube:ApiKey" "YOUR_YOUTUBE_API_KEY"
```

Alternatively, in Visual Studio: right-click the project → **Manage User Secrets**, and add:

```json
{
  "YouTube": {
    "ApiKey": "YOUR_YOUTUBE_API_KEY"
  }
}
```

Ensure `Program.cs` loads User Secrets (enabled by default in `Development`), then restart the application. Without a YouTube API key, the player automatically falls back to exact 0:30 iTunes previews.

### 3. Run the application

```bash
dotnet restore
dotnet ef database update
dotnet run
```

Open the URL shown in the terminal (e.g., `https://localhost:7285`). The database is automatically seeded on startup.

## What Works & Roadmap

### Working Now
- SPA-like navigation with uninterrupted audio/video playback
- Local SQLite library + global online catalog search
- Automatic 20–50 song zero-duplicate Mix playlist generation on search and playback
- Saving both local and online tracks to Liked Songs with cross-panel heart state sync
- Full track playback via YouTube IFrame API with automatic fallback to 0:30 iTunes previews
- Queue auto-fill, Shuffle, Repeat, Seek, Volume, and persistent 6-band Equalizer

### Roadmap
- Further refinements to Mix curation and online track persistence
- Additional UI polish and playlist management features
