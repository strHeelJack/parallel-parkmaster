using ExpertParkmaster.Core;
using UnityEditor;
using UnityEngine;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Quick editor hooks to preview switchable Spy Hunter pixel archetypes.
    /// </summary>
    public static class SpyHunterArchetypeMenu
    {
        [MenuItem("ParkMaster/Spy Hunter/Apply Purple Corolla Template")]
        public static void ApplyPurpleCorolla()
        {
            ApplyToNamed("Gallery_Interceptor_PurpleCorolla", CarDefinitionCatalog.PurpleCorollaSedan);
        }

        [MenuItem("ParkMaster/Spy Hunter/Rebuild Gallery Row")]
        public static void RebuildGallery()
        {
            Phase1SceneBuilder.BuildScene();
        }

        [MenuItem("ParkMaster/Spy Hunter/Log Available Archetypes")]
        public static void LogArchetypes()
        {
            foreach (CarPixelArchetype archetype in CarDefinitionCatalog.SpyHunterArchetypes)
            {
                foreach (CarPaletteId palette in CarDefinitionCatalog.SpyHunterPalettes)
                {
                    CarDefinition def = CarDefinitionCatalog.GetSpyHunter(archetype, palette);
                    Debug.Log($"[SpyHunter] {archetype} + {palette} → {def.DisplayName} ({def.BodyWidthPx}×{def.BodyHeightPx}px)");
                }
            }
        }

        private static void ApplyToNamed(string objectName, CarDefinition definition)
        {
            GameObject obj = GameObject.Find(objectName);
            if (obj == null || !obj.TryGetComponent(out CarVehicle vehicle))
            {
                Debug.LogWarning($"[SpyHunter] '{objectName}' not found. Run Build Phase 1 Scene first.");
                return;
            }

            vehicle.ApplyDefinition(definition);
            EditorUtility.SetDirty(vehicle);
            Debug.Log($"[SpyHunter] Applied {definition.DisplayName} to '{objectName}'.");
        }
    }
}