using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using UnityEngine;

namespace MolecularLab.Managers
{
    public static class LevelProgress
    {
        // Level asset names are the save identifiers and should stay unique and stable.
        private const string CompletionKeyPrefix = "MolecularLab.LevelProgress.Completed.";
        private const string ChapterKey = "MolecularLab.LevelProgress.Chapter";

        private static LevelSO _cachedFirstLevel;
        private static IReadOnlyList<LevelSO> _cachedLevels;
        private static LevelSO _pendingSelection;

        public static IReadOnlyList<LevelSO> GetLevels(LevelSO first)
        {
            if (first == null)
                return Array.Empty<LevelSO>();

            if (_cachedFirstLevel == first)
                return _cachedLevels;

            var levels = new List<LevelSO>();
            var visited = new HashSet<LevelSO>();
            for (var level = first; level != null && visited.Add(level); level = level.NextLevel)
                levels.Add(level);

            _cachedFirstLevel = first;
            _cachedLevels = levels.AsReadOnly();
            return _cachedLevels;
        }

        public static bool IsComplete(LevelSO level)
        {
            return level != null && !string.IsNullOrWhiteSpace(level.name)
                && PlayerPrefs.GetInt(CompletionKeyPrefix + level.name) == 1;
        }

        public static bool IsChapterTwoUnlocked(LevelSO first)
        {
            bool hasChallenge = false;
            foreach (var level in GetLevels(first))
            {
                if (level.IsChallenge)
                    hasChallenge = true;
                else if (!IsComplete(level))
                    return false;
            }

            return hasChallenge;
        }

        public static int PreferredChapter(LevelSO first)
        {
            if (!IsChapterTwoUnlocked(first))
                return 1;

            return PlayerPrefs.GetInt(ChapterKey, 2) == 1 ? 1 : 2;
        }

        public static bool IsUnlocked(LevelSO first, LevelSO level)
        {
            if (level == null)
                return false;

            if (level.IsChallenge && !IsChapterTwoUnlocked(first))
                return false;

            var levels = GetLevels(first);
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == level)
                    return i == 0 || IsComplete(level) || IsComplete(levels[i - 1]);
            }

            return false;
        }

        public static bool Select(LevelSO first, LevelSO level)
        {
            if (!IsUnlocked(first, level))
                return false;

            _pendingSelection = level;
            RememberChapter(level);
            return true;
        }

        internal static void RememberChapter(LevelSO level)
        {
            if (level == null)
                return;

            int chapter = level.IsChallenge ? 2 : 1;
            if (PlayerPrefs.GetInt(ChapterKey) == chapter)
                return;

            PlayerPrefs.SetInt(ChapterKey, chapter);
            PlayerPrefs.Save();
        }

        internal static LevelSO ConsumeSelection(LevelSO first)
        {
            var selected = _pendingSelection;
            _pendingSelection = null;
            return IsUnlocked(first, selected) ? selected : first;
        }

        internal static void RecordCompletion(LevelSO level)
        {
            if (level == null || string.IsNullOrWhiteSpace(level.name) || IsComplete(level))
                return;

            PlayerPrefs.SetInt(CompletionKeyPrefix + level.name, 1);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            _cachedFirstLevel = null;
            _cachedLevels = null;
            _pendingSelection = null;
        }
    }
}
