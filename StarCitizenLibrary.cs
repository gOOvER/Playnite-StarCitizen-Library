using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Controls;

namespace StarCitizenLibrary
{
    public class StarCitizenLibrary : LibraryPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        private StarCitizenLibrarySettingsViewModel settings { get; set; }

        public override Guid Id { get; } = Guid.Parse("d2146b15-4cfc-40cc-93dd-1297e2e0aa49");

        public override string Name => "Roberts Space Industries";

        public override string LibraryIcon => Path.Combine(GetPluginFolder(), "icon.png");

        public override LibraryClient Client { get; }

        public StarCitizenLibrary(IPlayniteAPI api) : base(api)
        {
            settings = new StarCitizenLibrarySettingsViewModel(this);
            Client = new StarCitizenLibraryClient(this);
            Properties = new LibraryPluginProperties
            {
                HasSettings = true
            };
        }

        public string GetPluginFolder()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        public override IEnumerable<PlayController> GetPlayActions(GetPlayActionsArgs args)
        {
            var installations = StarCitizenDetector.DetectInstallations(
                settings.Settings.CustomInstallPath,
                settings.Settings.ImportPtu,
                settings.Settings.ImportEptu,
                settings.Settings.ImportTechPreview,
                computeSizeAndPilot: false
            );

            var install = installations.FirstOrDefault(i =>
                string.Equals(string.Format("RSI_SC_{0}", i.Channel), args.Game.GameId, StringComparison.OrdinalIgnoreCase));

            if (install != null)
            {
                var bin64Dir = Path.Combine(install.InstallDirectory, "Bin64");
                var gameRoot = Path.GetDirectoryName(install.InstallDirectory) ?? install.InstallDirectory;
                var launcherPath = !string.IsNullOrEmpty(install.LauncherExePath) && File.Exists(install.LauncherExePath)
                    ? install.LauncherExePath
                    : install.ExecutablePath;

                yield return new AutomaticPlayController(args.Game)
                {
                    Name = ResourceProvider.GetString("LOCStarCitizenActionPlay"),
                    Path = launcherPath,
                    WorkingDir = gameRoot,
                    TrackingMode = TrackingMode.Directory,
                    TrackingPath = bin64Dir,
                    InitialTrackingDelay = 0,
                    TrackingFrequency = 2000
                };
            }
        }

        public override IEnumerable<GameMetadata> GetGames(LibraryGetGamesArgs args)
        {
            var games = new List<GameMetadata>();
            var pluginFolder = GetPluginFolder();

            var customPath = settings.Settings.CustomInstallPath;
            var scanPathText = !string.IsNullOrWhiteSpace(customPath) ? customPath : ResourceProvider.GetString("LOCStarCitizenAutoScan");
            logger.Info($"Searching for Star Citizen installations at {scanPathText}...");

            var installations = StarCitizenDetector.DetectInstallations(
                settings.Settings.CustomInstallPath,
                settings.Settings.ImportPtu,
                settings.Settings.ImportEptu,
                settings.Settings.ImportTechPreview,
                computeSizeAndPilot: true
            );

            if (installations.Any())
            {
                var channels = string.Join(", ", installations.Select(i => i.Channel));
                logger.Info($"RSI: {installations.Count()} Star Citizen installation(s) found ({channels}).");
            }
            else
            {
                PlayniteApi.Notifications.Add(new NotificationMessage(
                    "RSI_SEARCH_NONE",
                    ResourceProvider.GetString("LOCStarCitizenNotifyNotFound"),
                    NotificationType.Error
                ));
            }

            // Prüfen, ob bereits ein manueller Star Citizen Eintrag mit Spielzeit/Notizen in Playnite existiert
            var manualGame = PlayniteApi.Database.Games.FirstOrDefault(g =>
                g.PluginId == Guid.Empty &&
                !string.IsNullOrEmpty(g.Name) &&
                g.Name.IndexOf("Star Citizen", StringComparison.OrdinalIgnoreCase) >= 0);

            var unknownStr = ResourceProvider.GetString("LOCStarCitizenUnknown");

            foreach (var install in installations)
            {
                var gameId = string.Format("RSI_SC_{0}", install.Channel);
                var bin64Dir = Path.Combine(install.InstallDirectory, "Bin64");
                var gameRoot = Path.GetDirectoryName(install.InstallDirectory) ?? install.InstallDirectory;
                var launcherPath = !string.IsNullOrEmpty(install.LauncherExePath) && File.Exists(install.LauncherExePath)
                    ? install.LauncherExePath
                    : install.ExecutablePath;

                var screenshotsDir = Path.Combine(install.InstallDirectory, "ScreenShots");
                var logbackupsDir = Path.Combine(install.InstallDirectory, "logbackups");
                var gameLogFile = Path.Combine(install.InstallDirectory, "Game.log");
                var userCfgFile = Path.Combine(install.InstallDirectory, "user.cfg");

                var tags = new HashSet<MetadataProperty>
                {
                    new MetadataNameProperty("Persistent Universe"),
                    new MetadataNameProperty(string.Format("Channel: {0}", install.Channel))
                };

                if (install.Pilot != null && !string.IsNullOrEmpty(install.Pilot.Name))
                {
                    tags.Add(new MetadataNameProperty("Pilot: " + install.Pilot.Name));
                    if (!string.IsNullOrEmpty(install.Pilot.AccountId))
                    {
                        tags.Add(new MetadataNameProperty("RSI Account: " + install.Pilot.AccountId));
                    }
                }

                var descriptionHtml = ResourceProvider.GetString("LOCStarCitizenGameDescription");

                var actions = new List<GameAction>();

                // Schnellzugriff-Aktionen für Ordner und Dateien
                if (Directory.Exists(screenshotsDir))
                {
                    actions.Add(new GameAction
                    {
                        Name = ResourceProvider.GetString("LOCStarCitizenActionScreenshots"),
                        Type = GameActionType.File,
                        Path = "explorer.exe",
                        Arguments = string.Format("{0}", screenshotsDir),
                        IsPlayAction = false
                    });
                }

                if (Directory.Exists(logbackupsDir))
                {
                    actions.Add(new GameAction
                    {
                        Name = ResourceProvider.GetString("LOCStarCitizenActionLogBackups"),
                        Type = GameActionType.File,
                        Path = "explorer.exe",
                        Arguments = string.Format("{0}", logbackupsDir),
                        IsPlayAction = false
                    });
                }

                if (File.Exists(gameLogFile))
                {
                    actions.Add(new GameAction
                    {
                        Name = ResourceProvider.GetString("LOCStarCitizenActionGameLog"),
                        Type = GameActionType.File,
                        Path = "notepad.exe",
                        Arguments = string.Format("{0}", gameLogFile),
                        IsPlayAction = false
                    });
                }

                var game = new GameMetadata
                {
                    Source = new MetadataNameProperty("RSI"),
                    GameId = gameId,
                    Name = install.ChannelName,
                    InstallDirectory = install.InstallDirectory,
                    InstallSize = install.InstallSize,
                    IsInstalled = true,
                    Version = install.Version,
                    Platforms = new HashSet<MetadataProperty> { new MetadataSpecProperty("pc_windows") },
                    Developers = new HashSet<MetadataProperty> { new MetadataNameProperty("Cloud Imperium Games") },
                    Publishers = new HashSet<MetadataProperty> { new MetadataNameProperty("Roberts Space Industries") },
                    Genres = new HashSet<MetadataProperty>
                    {
                        new MetadataNameProperty("Space Sim"),
                        new MetadataNameProperty("MMO"),
                        new MetadataNameProperty("First-Person Shooter")
                    },
                    Features = new HashSet<MetadataProperty>
                    {
                        new MetadataNameProperty("Multiplayer"),
                        new MetadataNameProperty("Co-op")
                    },
                    Tags = tags,
                    Description = descriptionHtml,
                    Links = new List<Link>
                    {
                        new Link("Official Website", "https://robertsspaceindustries.com/"),
                        new Link("Server Status", "https://status.robertsspaceindustries.com/"),
                        new Link("Comm-Link", "https://robertsspaceindustries.com/comm-link"),
                        new Link("Issue Council", "https://issue-council.robertsspaceindustries.com/"),
                        new Link("Erkul Ship Loadout", "https://www.erkul.games/live/calculator"),
                        new Link("SC-Trade Tools", "https://sc-trade.tools/")
                    },
                    GameActions = actions
                };

                // Wenn ein manueller Eintrag existiert, Spielzeit & Statistiken für den Hauptchannel (LIVE) automatisch übernehmen
                if (manualGame != null && install.Channel.Equals("LIVE", StringComparison.OrdinalIgnoreCase))
                {
                    if (manualGame.Playtime > 0) game.Playtime = manualGame.Playtime;
                    if (manualGame.PlayCount > 0) game.PlayCount = manualGame.PlayCount;
                    if (manualGame.LastActivity.HasValue) game.LastActivity = manualGame.LastActivity;
                    game.Favorite = manualGame.Favorite;
                    if (manualGame.UserScore.HasValue) game.UserScore = manualGame.UserScore;

                    // Falls der Nutzer bereits eigene Bilder gewählt hatte, diese übernehmen
                    if (!string.IsNullOrEmpty(manualGame.CoverImage)) game.CoverImage = new MetadataFile(manualGame.CoverImage);
                    if (!string.IsNullOrEmpty(manualGame.BackgroundImage)) game.BackgroundImage = new MetadataFile(manualGame.BackgroundImage);
                    if (!string.IsNullOrEmpty(manualGame.Icon)) game.Icon = new MetadataFile(manualGame.Icon);
                }

                // Standard-Artworks falls keine manuellen vorhanden
                if (game.Icon == null)
                {
                    var iconPath = Path.Combine(pluginFolder, "icon.png");
                    if (File.Exists(iconPath)) game.Icon = new MetadataFile(iconPath);
                }

                if (game.CoverImage == null)
                {
                    game.CoverImage = new MetadataFile("https://media.robertsspaceindustries.com/o2x5s5x7omj1g/source.jpg");
                }

                if (game.BackgroundImage == null)
                {
                    game.BackgroundImage = new MetadataFile("https://media.robertsspaceindustries.com/y4pve9y7y9p3y/source.jpg");
                }

                games.Add(game);
            }

            return games;
        }

        public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args)
        {
            try
            {
                var installations = StarCitizenDetector.DetectInstallations(
                    settings.Settings.CustomInstallPath,
                    settings.Settings.ImportPtu,
                    settings.Settings.ImportEptu,
                    settings.Settings.ImportTechPreview
                );

                var rsiSource = PlayniteApi.Database.Sources.FirstOrDefault(s => s.Name.Equals("RSI", StringComparison.OrdinalIgnoreCase))
                    ?? PlayniteApi.Database.Sources.Add("RSI");

                // Vorhandene Star Citizen Spiele in der Playnite-Datenbank mit neuester Version & SSD-Größe synchronisieren
                foreach (var install in installations)
                {
                    var gameId = string.Format("RSI_SC_{0}", install.Channel);
                    var dbGame = PlayniteApi.Database.Games.FirstOrDefault(g => g.PluginId == Id && string.Equals(g.GameId, gameId, StringComparison.OrdinalIgnoreCase));
                    if (dbGame != null)
                    {
                        bool modified = false;

                        // Sicherstellen, dass Quelle auf RSI gesetzt ist (für Penumbra / DuplicateHider)
                        if (rsiSource != null && dbGame.SourceId != rsiSource.Id)
                        {
                            dbGame.SourceId = rsiSource.Id;
                            modified = true;
                        }

                        // Redundante Play-Actions / alte Tracking-Aktionen aus GameActions bereinigen
                        if (dbGame.GameActions != null && dbGame.GameActions.Any(a => a.IsPlayAction || a.Name == "Tracking" || a.Name == "SCTracking" || a.Name == "Normal starten"))
                        {
                            var cleaned = dbGame.GameActions.Where(a => !a.IsPlayAction && a.Name != "Tracking" && a.Name != "SCTracking" && a.Name != "Normal starten").ToList();
                            dbGame.GameActions = new System.Collections.ObjectModel.ObservableCollection<GameAction>(cleaned);
                            modified = true;
                        }

                        if (install.InstallSize.HasValue && dbGame.InstallSize != install.InstallSize.Value)
                        {
                            dbGame.InstallSize = install.InstallSize.Value;
                            modified = true;
                        }
                        if (!string.IsNullOrEmpty(install.Version) && dbGame.Version != install.Version)
                        {
                            dbGame.Version = install.Version;
                            modified = true;
                        }

                        // Remove legacy stale HTML stats table from Description
                        if (!string.IsNullOrEmpty(dbGame.Description) && dbGame.Description.Contains("<table style='border-collapse: collapse;"))
                        {
                            dbGame.Description = ResourceProvider.GetString("LOCStarCitizenGameDescription");
                            modified = true;
                        }

                        // Remove duplicate "Space Sim" tag (already present in Genres)
                        if (dbGame.TagIds != null && dbGame.TagIds.Count > 0)
                        {
                            var dupTag = PlayniteApi.Database.Tags.FirstOrDefault(t => string.Equals(t.Name, "Space Sim", StringComparison.OrdinalIgnoreCase));
                            if (dupTag != null && dbGame.TagIds.Remove(dupTag.Id))
                            {
                                modified = true;
                            }
                        }

                        // Ensure Star Citizen has the official RSI icon instead of an empty or old 9326-byte gamepad placeholder
                        var iconPath = Path.Combine(GetPluginFolder(), "icon.png");
                        if (File.Exists(iconPath))
                        {
                            bool needsIcon = string.IsNullOrEmpty(dbGame.Icon);
                            if (!needsIcon)
                            {
                                try
                                {
                                    var existingIconPath = PlayniteApi.Database.GetFullFilePath(dbGame.Icon);
                                    if (!File.Exists(existingIconPath) || new FileInfo(existingIconPath).Length == 9326)
                                    {
                                        needsIcon = true;
                                    }
                                }
                                catch { }
                            }

                            if (needsIcon)
                            {
                                dbGame.Icon = PlayniteApi.Database.AddFile(iconPath, dbGame.Id);
                                modified = true;
                            }
                        }

                        if (modified)
                        {
                            PlayniteApi.Database.Games.Update(dbGame);
                            logger.Info(string.Format("Updated {0}: Source=RSI, Version={1}, InstallSize={2}", dbGame.Name, dbGame.Version, dbGame.InstallSize));
                        }
                    }
                }

                // Nach dem Bibliotheks-Update: Prüfen ob ein manueller Eintrag existiert und die Spielzeit übertragen
                var libraryLiveGame = PlayniteApi.Database.Games.FirstOrDefault(g => g.PluginId == Id && g.GameId.Equals("RSI_SC_LIVE", StringComparison.OrdinalIgnoreCase));
                var manualGame = PlayniteApi.Database.Games.FirstOrDefault(g =>
                    g.PluginId == Guid.Empty &&
                    !string.IsNullOrEmpty(g.Name) &&
                    g.Name.IndexOf("Star Citizen", StringComparison.OrdinalIgnoreCase) >= 0);

                if (libraryLiveGame != null && manualGame != null && manualGame.Playtime > 0 && libraryLiveGame.Playtime == 0)
                {
                    libraryLiveGame.Playtime = manualGame.Playtime;
                    libraryLiveGame.PlayCount = manualGame.PlayCount;
                    libraryLiveGame.LastActivity = manualGame.LastActivity;
                    libraryLiveGame.Favorite = manualGame.Favorite;
                    if (!string.IsNullOrWhiteSpace(manualGame.Notes)) libraryLiveGame.Notes = manualGame.Notes;

                    PlayniteApi.Database.Games.Update(libraryLiveGame);
                    logger.Info(string.Format("Successfully migrated {0} seconds of playtime from manual entry to library entry.", manualGame.Playtime));
                }
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "Failed to update Star Citizen library metadata or migrate playtime.");
            }
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return settings;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new StarCitizenLibrarySettingsView();
        }
    }
}
