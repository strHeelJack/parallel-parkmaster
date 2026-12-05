using System.Collections.Generic;
using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Master catalog — drag playable and parked kind assets here in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "VehicleCatalog", menuName = "ParkMaster/Vehicle Catalog")]
    public class VehicleCatalogData : ScriptableObject
    {
        [SerializeField] private PlayableVehicleKindData[] playableKinds;
        [SerializeField] private ParkedVehicleKindData[] parkedKinds;
        [SerializeField] private int startingLives = SceneFlow.StartingLives;

        public int StartingLives => Mathf.Max(1, startingLives);

        public IReadOnlyList<PlayableVehicleKindData> PlayableKinds => playableKinds ?? System.Array.Empty<PlayableVehicleKindData>();

        public PlayableVehicleKindData GetPlayable(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId) || playableKinds == null)
            {
                return null;
            }

            foreach (PlayableVehicleKindData kind in playableKinds)
            {
                if (kind != null && kind.VehicleId == vehicleId)
                {
                    return kind;
                }
            }

            return null;
        }

        public VehicleKindData GetAny(string vehicleId)
        {
            PlayableVehicleKindData playable = GetPlayable(vehicleId);
            if (playable != null)
            {
                return playable;
            }

            if (parkedKinds == null)
            {
                return null;
            }

            foreach (ParkedVehicleKindData parked in parkedKinds)
            {
                if (parked != null && parked.VehicleId == vehicleId)
                {
                    return parked;
                }
            }

            return null;
        }

        public VehicleKindData PickRandomParked(string playerVehicleId, string excludeLeadId = null)
        {
            var pool = new List<VehicleKindData>();

            if (parkedKinds != null)
            {
                foreach (ParkedVehicleKindData parked in parkedKinds)
                {
                    if (parked != null)
                    {
                        pool.Add(parked);
                    }
                }
            }

            if (playableKinds != null)
            {
                foreach (PlayableVehicleKindData playable in playableKinds)
                {
                    if (playable != null && playable.VehicleId != playerVehicleId)
                    {
                        pool.Add(playable);
                    }
                }
            }

            if (pool.Count == 0)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(excludeLeadId) && pool.Count > 1)
            {
                var filtered = new List<VehicleKindData>();
                for (int i = 0; i < pool.Count; i++)
                {
                    if (pool[i] != null && pool[i].VehicleId != excludeLeadId)
                    {
                        filtered.Add(pool[i]);
                    }
                }

                if (filtered.Count > 0)
                {
                    pool = filtered;
                }
            }

            return pool[Random.Range(0, pool.Count)];
        }

        public string DefaultPlayableId =>
            playableKinds != null && playableKinds.Length > 0 && playableKinds[0] != null
                ? playableKinds[0].VehicleId
                : PlayerVehicleCatalog.DefaultId;

#if UNITY_EDITOR
        public void EditorSetKinds(
            PlayableVehicleKindData[] playable,
            ParkedVehicleKindData[] parked)
        {
            playableKinds = playable;
            parkedKinds = parked;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}