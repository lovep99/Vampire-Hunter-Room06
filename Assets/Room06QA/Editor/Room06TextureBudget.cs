using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class Room06TextureBudget
{
    public static void Apply()
    {
        string workspace = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (string list in new[] { "motion-assets.txt.resolved", "world-assets.txt.resolved" })
            foreach (string path in File.ReadAllLines(Path.Combine(workspace, ".room06-update", list)))
                paths.Add(path.Trim());
        int changed = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                bool high = path.IndexOf("Hooded", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("Creep Horror", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("ShirtlessZombie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("wall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("stone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("Cathedral", StringComparison.OrdinalIgnoreCase) >= 0;
                var platform = importer.GetPlatformTextureSettings("Standalone");
                var defaults = importer.GetDefaultPlatformTextureSettings();
                int maximum = Mathf.Min(high ? 2048 : 1024,
                    platform.overridden ? platform.maxTextureSize : defaults.maxTextureSize);
                if (platform.overridden && platform.maxTextureSize == maximum &&
                    platform.format == TextureImporterFormat.Automatic &&
                    platform.textureCompression == TextureImporterCompression.Compressed) continue;
                platform.name = "Standalone";
                platform.overridden = true;
                platform.maxTextureSize = maximum;
                platform.format = TextureImporterFormat.Automatic;
                platform.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformTextureSettings(platform);
                importer.SaveAndReimport();
                changed++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log("ROOM06_TEXTURE_BUDGET " + changed + " imported texture settings updated.");
    }
}
