CloneSpotify
A full-stack Spotify clone built with ASP.NET Core MVC, Entity Framework Core (SQLite), Tailwind CSS, Alpine.js, and HTMX.  
The application replicates Spotify's core desktop experience with seamless SPA-like navigation, continuous playback across pages, global online search, an automatic genre-based Mix generator, and persistent user libraries.
---
✨ Key Features
1. Continuous Music Player
Persistent Global Player: Powered by Alpine.js and HTMX (`hx-boost`), music continues playing seamlessly while navigating between Home, Search, Library, Artist, Album, and Playlist pages.
Hybrid Playback Engine:
Local Audio: Direct HTML5 audio playback for tracks stored locally.
Full Online Tracks (YouTube IFrame API): Automatically resolves online tracks via the YouTube Data API v3 (`Full • YT` mode) with a toggleable mini-video player.
Smart Fallback: If YouTube embedding is restricted or an API key is not configured, playback automatically falls back to exact 0:30 iTunes previews (`Preview 0:30`).
Full Player Controls: Play/Pause, Next/Previous, Shuffle, Repeat (`off` / `all` / `one`), Seek bar, Volume & Mute, 6-band Equalizer (persisted in `localStorage`), Queue management, and a full-screen Lyrics modal.
2. Smart Search & Global Catalog
Unified Search: Searches both the local SQLite database and the global online catalog (iTunes Search API + YouTube resolver).
Filter Tabs: `All`, `Songs`, `Artists`, `Albums`, and `Playlists`.
Auto-Generated Search Playlists: Entering any track name (even with minor typos) automatically builds a zero-duplicate playlist of 20–50 similar tracks matched by genre cluster and related artists (e.g., searching Psychosocial generates a Metal • Hard Rock • Rock mix featuring Slipknot and similar bands).
Full view on the Playlists tab.
Preview card with Show all tracks toggle on the All tab.
Direct actions: Play Playlist, Shuffle, Open in Mix, and ↻ New Mix.
3. Auto-Mix Radio & Right Sidebar
Now Playing Panel: Displays album art, track info, quick Mix launcher, Lyrics preview, and Credits.
Mix Panel: Automatically generates up to 50 unique similar tracks for the currently playing song using genre clustering and artist balancing to prevent duplicates (strips `Remaster`, `Live`, `feat.`, etc.).
Queue Panel: Shows upcoming tracks and allows instant reordering/playback; auto-fills with Mix tracks when the queue runs out.
4. User Library & Authentication
ASP.NET Core Identity: User registration, login, and personalized libraries.
Liked Songs: Like/unlike both local database tracks and online tracks directly from the player, Mix panel, or search results (online tracks are saved into SQLite so they can be replayed anytime from Liked Songs).
Playlists & Following: Create custom playlists, add tracks, follow/unfollow artists, and filter/search within the left sidebar library.
Spotify-Inspired UI: Dark theme with responsive layout, top navbar, collapsible left library sidebar, and right Now Playing/Mix/Queue panel.
---
🛠️ Tech Stack
Backend: ASP.NET Core MVC (.NET), C#, Entity Framework Core, SQLite, ASP.NET Core Identity
Frontend: Razor Views (`.cshtml`), Tailwind CSS, Alpine.js 3, HTMX 2
External APIs & Integrations:
YouTube Data API v3 & YouTube IFrame Player API (full track resolution & playback)
iTunes Search API (online catalog metadata, high-res artwork, and 0:30 audio previews)
---
🚀 Getting Started
Prerequisites
.NET SDK (compatible with the project target framework in `.csproj`)
Visual Studio 2022/2026, Rider, or VS Code
(Optional) A YouTube Data API v3 key for full online track playback
Installation & Run
Clone the repository:
```bash
   git clone https://github.com/studyXlab/CloneSpotify.git
   cd CloneSpotify
   ```
Restore dependencies and run:
```bash
   dotnet restore
   dotnet run --project CloneSpotify
   ```
Open the local HTTPS URL shown in the terminal (e.g., `https://localhost:7285`).
Configuring the YouTube API Key (Recommended)
To enable full-length online playback (`Full • YT`) instead of 0:30 previews, store your YouTube Data API v3 key using .NET User Secrets so it is never committed to Git:
Navigate to the project folder containing the `.csproj` file and run:
```bash
   dotnet user-secrets set "YouTube:ApiKey" "YOUR_YOUTUBE_API_KEY"
   ```
Alternatively, in Visual Studio: right-click the project → Manage User Secrets, and add:
```json
   {
     "YouTube": {
       "ApiKey": "YOUR_YOUTUBE_API_KEY"
     }
   }
   ```
Ensure `Program.cs` loads User Secrets (enabled by default in `Development`), then restart the application.
---
📁 Project Structure
```text
CloneSpotify/
├── CloneSpotify.slnx
├── .gitignore
└── CloneSpotify/
    ├── Controllers/
    │   ├── MixController.cs          # Auto-Mix generator (20–50 unique similar tracks) & online track likes
    │   ├── PlaybackController.cs     # Online search & YouTube/iTunes track resolution
    │   ├── LibraryController.cs      # Liked Songs, Playlists, Artist follows
    │   └── SearchController.cs       # Local SQLite search
    ├── Data/                         # ApplicationDbContext & migrations
    ├── Models/                       # Track, Artist, Album, Playlist, UserLikedTrack, etc.
    ├── Services/
    │   └── YouTubeTrackResolverService.cs
    ├── Views/
    │   └── Shared/
    │       ├── _Layout.cshtml        # Global shell, player state (Alpine.js), search injection
    │       ├── _RightNowPlaying.cshtml # Now / Mix / Queue panel
    │       ├── _LeftSidebar.cshtml
    │       ├── _TopNavbar.cshtml
    │       └── _BottomPlayer.cshtml
    ├── appsettings.json              # Keep YouTube:ApiKey empty here
    ├── Program.cs
    └── spotify.db                    # Local SQLite database
```
---
✅ What Works & Planned Improvements
Working Now
SPA-like navigation with uninterrupted audio/video playback
Local SQLite library + global online catalog search
Automatic 20–50 song zero-duplicate Mix playlist generation on search and playback
Saving both local and online tracks to Liked Songs with cross-panel heart state sync
Full track playback via YouTube IFrame API with automatic fallback to 0:30 iTunes previews
Queue auto-fill, Shuffle, Repeat, Seek, Volume, and persistent 6-band Equalizer
Roadmap
Finalize `YouTube:ApiKey` configuration verification across environments
Add custom cover uploads and drag-and-drop track reordering in playlists
Expand synced lyrics support and user listening history insights
Add automated unit/integration tests for mix deduplication and track resolution
---
📝 License
This project is created for educational purposes (coursework project).
