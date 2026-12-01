using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Models;
using Program;
using StringConstants;
using UnityEngine.Localization.Settings;
using Utils;
using Windows;

namespace RTLC.DesktopExplorer.RussianTranslate
{
    internal static class RussianCardCodes
    {
        private const string NativeFaceRanks = "AJQK";
        private const string RussianFaceRanks = "ТВДК";
        private const string NativeSuits = "SHDC";
        private const string RussianSuits = "ПЧБТ";

        internal static bool IsCard(DEFile file) =>
            file.type == DEFileType.img && file.parentDirectoryID == FileSysConstants.Maximus.CardDeckDirectoryId;

        internal static string ConvertCode(string code, bool toRussian)
        {
            if (code == null || code.Length < 2 || code.Length > 3)
                return code;

            var rank = code.Substring(0, code.Length - 1).ToUpperInvariant();
            char suit = char.ToUpperInvariant(code[code.Length - 1]);
            int suitIndex = (toRussian ? NativeSuits : RussianSuits).IndexOf(suit);
            if (suitIndex < 0 && !toRussian)
                suitIndex = NativeSuits.IndexOf(suit);
            if (suitIndex < 0)
                return code;

            if (rank.Length == 1)
            {
                int rankIndex = (toRussian ? NativeFaceRanks : RussianFaceRanks).IndexOf(rank[0]);
                if (rankIndex < 0 && !toRussian)
                    rankIndex = NativeFaceRanks.IndexOf(rank[0]);
                if (rankIndex >= 0)
                    rank = (toRussian ? RussianFaceRanks : NativeFaceRanks)[rankIndex].ToString();
                else if (rank[0] < '2' || rank[0] > '9')
                    return code;
            }
            else if (!string.Equals(rank, "10", StringComparison.Ordinal))
                return code;

            return rank + (toRussian ? RussianSuits : NativeSuits)[suitIndex];
        }
    }

    [HarmonyPatch(typeof(DEFileData), nameof(DEFileData.UpdateFilenameAndExtension), typeof(string), typeof(string))]
    internal static class RussianCardRenamePatch
    {
        private static void Prefix(DEFileData __instance, ref string newFileName, string extension)
        {
            if (LocalizationSettings.SelectedLocale?.Identifier.Code == Plugin.RussianCode &&
                extension == nameof(DEFileType.img) && RussianCardCodes.IsCard(__instance.file))
                newFileName = RussianCardCodes.ConvertCode(newFileName, toRussian: false);
        }
    }

    [HarmonyPatch(typeof(DesktopExplorerUtils), nameof(DesktopExplorerUtils.ConstructLocalizedFileName), typeof(DEFile), typeof(bool))]
    internal static class RussianCardDisplayNamePatch
    {
        private static void Postfix(DEFile file, ref UniTask<string> __result)
        {
            if (LocalizationSettings.SelectedLocale?.Identifier.Code == Plugin.RussianCode && RussianCardCodes.IsCard(file))
                __result = Localize(__result);
        }

        private static async UniTask<string> Localize(UniTask<string> operation)
        {
            string value = await operation;
            if (value == null)
                return null;
            const string extension = ".img";
            return value.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? RussianCardCodes.ConvertCode(value.Substring(0, value.Length - extension.Length), toRussian: true) + extension
                : RussianCardCodes.ConvertCode(value, toRussian: true);
        }
    }

    [HarmonyPatch(typeof(WindowController), nameof(WindowController.SetupAndFocusWindow))]
    internal static class RussianCardViewerTitlePatch
    {
        private static void Prefix(ref string windowTitle, DESoftwareType softwareType, string filepath)
        {
            if (softwareType == DESoftwareType.ImageViewer &&
                LocalizationSettings.SelectedLocale?.Identifier.Code == Plugin.RussianCode &&
                filepath != null &&
                filepath.StartsWith(FileSysConstants.Maximus.CardDeckDirectoryId + "/", StringComparison.Ordinal))
                windowTitle = RussianCardCodes.ConvertCode(windowTitle, toRussian: true);
        }
    }
}
