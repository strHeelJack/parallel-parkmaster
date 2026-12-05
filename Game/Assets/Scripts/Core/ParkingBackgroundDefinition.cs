using System;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    [Serializable]
    public class ParkingBackgroundDefinition
    {
        public ParkingBackgroundKind Kind;
        public string DisplayName = "Background";
        public Color CameraClearColor = new Color(0.12f, 0.14f, 0.18f);
        public Color AmbientLight = new Color(0.9f, 0.9f, 0.92f);
        public Vector2 LotWorldScale = new Vector2(12f, 20f);
        public Color LotFill = new Color(0.28f, 0.3f, 0.33f);
        public Color LotStripe = new Color(0.24f, 0.26f, 0.29f);
        public bool UseRallyDirtTile;
        public bool UseGrassInfieldTile;
        public bool SpawnMudOverlay;
        public Vector3 MudOverlayLocalPosition = new Vector3(3f, -3f, 0f);
        // Paint-only left strip is confusing next to the real gameplay Curb (right of lead).
        // Main game uses Curb.SpawnBesideLead — keep background free of fake curb props.
        public bool SpawnLeftCurb = false;
        public Color CurbColor = new Color(0.5f, 0.52f, 0.55f);
        public bool SpawnBoundaryWalls = false;
        public string LeftHazardLabel = "curb";

        public ParkingBackgroundDefinition Clone()
        {
            return (ParkingBackgroundDefinition)MemberwiseClone();
        }
    }
}