using System;
using System.Collections.Generic;
using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Monetization
{
    /// <summary>
    /// Collectible avatars + car skins serve TWO jobs:
    /// 1. Teaching — track which lessons the student unlocked and selected (progress trail).
    /// 2. Marketing — aggregate anonymous trend picks so Forge can hype what's hot ("follow the trends").
    /// </summary>
    public class CollectibleProgressTracker : MonoBehaviour
    {
        private const string PrefEquippedAvatar = "ep_equipped_avatar";
        private const string PrefEquippedSkin = "ep_equipped_skin";
        private const string PrefSelectionCounts = "ep_selection_counts_json";

        [Serializable]
        private class SelectionCounts
        {
            public List<string> ids = new();
            public List<int> counts = new();
        }

        [SerializeField] private LessonUnlockService lessonUnlocks;

        public event Action<string, string> OnLoadoutChanged;

        public void Configure(LessonUnlockService unlockService)
        {
            lessonUnlocks = unlockService;
        }

        public void RecordLessonUnlock(LessonType lesson, string avatarId, string skinId)
        {
            Debug.Log($"[Progress] Lesson unlocked: {lesson} → avatar={avatarId}, skin={skinId}");
            // Teaching trail: lesson completion is already in LessonUnlockService PlayerPrefs.
        }

        public void EquipLoadout(string avatarId, string skinId)
        {
            PlayerPrefs.SetString(PrefEquippedAvatar, avatarId);
            PlayerPrefs.SetString(PrefEquippedSkin, skinId);
            PlayerPrefs.Save();

            BumpSelectionCount(avatarId);
            BumpSelectionCount(skinId);
            OnLoadoutChanged?.Invoke(avatarId, skinId);

            Debug.Log($"[Progress] Equipped avatar={avatarId}, skin={skinId}");
        }

        public string GetEquippedAvatar() => PlayerPrefs.GetString(PrefEquippedAvatar, "forge_default");
        public string GetEquippedSkin() => PlayerPrefs.GetString(PrefEquippedSkin, "car_default");

        /// <summary>
        /// Marketing / trends — which collectibles players pick most (local stub; cloud sync later).
        /// </summary>
        public IReadOnlyList<(string id, int count)> GetTrendingSelections(int topN = 5)
        {
            SelectionCounts data = LoadCounts();
            var pairs = new List<(string id, int count)>();
            for (int i = 0; i < data.ids.Count; i++)
            {
                pairs.Add((data.ids[i], data.counts[i]));
            }

            pairs.Sort((a, b) => b.count.CompareTo(a.count));
            if (pairs.Count > topN)
            {
                pairs = pairs.GetRange(0, topN);
            }

            return pairs;
        }

        private void BumpSelectionCount(string collectibleId)
        {
            if (string.IsNullOrWhiteSpace(collectibleId))
            {
                return;
            }

            SelectionCounts data = LoadCounts();
            int index = data.ids.IndexOf(collectibleId);
            if (index < 0)
            {
                data.ids.Add(collectibleId);
                data.counts.Add(1);
            }
            else
            {
                data.counts[index]++;
            }

            SaveCounts(data);
        }

        private static SelectionCounts LoadCounts()
        {
            string json = PlayerPrefs.GetString(PrefSelectionCounts, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new SelectionCounts();
            }

            return JsonUtility.FromJson<SelectionCounts>(json) ?? new SelectionCounts();
        }

        private static void SaveCounts(SelectionCounts data)
        {
            PlayerPrefs.SetString(PrefSelectionCounts, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}