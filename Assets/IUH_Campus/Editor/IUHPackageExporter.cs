using System.IO;
using UnityEditor;
using UnityEngine;

namespace IUHCampus.Editor
{
    /// <summary>
    /// Xuất file .unitypackage chuẩn cho toàn bộ dự án (bao gồm dependencies).
    /// </summary>
    public static class IUHPackageExporter
    {
        private static readonly string[] ExportRoots =
        {
            "Assets/IUH_Campus",
            "Assets/Settings",
            "Assets/Starter Assets",
            "Assets/InputSystem_Actions.inputactions",
            "Assets/Resources",
            "Assets/Models",
            "Assets/SIV",
            "Assets/XR",
            "Assets/Fantasy Skybox FREE",
            "Assets/Fence Modular System",
            "Assets/LuceedStudio",
            "Assets/Mini Legion Footman PBR HP Polyart",
            "Assets/Urban_Props_Pack_Rozity"
        };

        [MenuItem("IUH Campus/Build/Export Standard UnityPackage")]
        public static void ExportStandardPackage()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "report_final", "report_all"));
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "IUH_Campus.unitypackage");

            Debug.Log("[IUHPackageExporter] Starting export to: " + outPath);
            AssetDatabase.ExportPackage(
                ExportRoots,
                outPath,
                ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies);

            if (File.Exists(outPath))
            {
                long sizeMb = new FileInfo(outPath).Length / (1024 * 1024);
                Debug.Log($"[IUHPackageExporter] Export succeeded: {outPath} ({sizeMb} MB)");
            }
            else
            {
                Debug.LogError("[IUHPackageExporter] Export failed: output file not found at " + outPath);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
