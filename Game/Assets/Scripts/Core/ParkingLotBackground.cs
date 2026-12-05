using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Scene component — spawns a catalog background at this transform on load.
    /// </summary>
    public class ParkingLotBackground : MonoBehaviour
    {
        [SerializeField] private ParkingBackgroundKind backgroundKind = ParkingBackgroundKind.AsphaltLot;
        [SerializeField] private bool applyGlobalEnvironment = true;
        // Main play uses ParkingCurb (WorldShape2D). Background paint must not spawn hazards.
        [SerializeField] private bool spawnHazards = false;

        private void Awake()
        {
            Camera camera = applyGlobalEnvironment ? Camera.main : null;
            if (applyGlobalEnvironment)
            {
                ParkingBackgroundSpawner.SetupScene(
                    backgroundKind,
                    transform.position,
                    camera,
                    transform,
                    spawnHazards);
                return;
            }

            ParkingBackgroundDefinition definition = ParkingBackgroundCatalog.Get(backgroundKind);
            ParkingBackgroundSpawner.Spawn(definition, transform.position, transform, spawnHazards);
        }
    }
}