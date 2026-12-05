using System.Text.Json.Serialization;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>Source-generated JSON for the files ZoomIN keeps in a game folder (install manifest, live config).</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ModInstallManifest))]
[JsonSerializable(typeof(GameModConfig))]
internal sealed partial class GamesJsonContext : JsonSerializerContext;
