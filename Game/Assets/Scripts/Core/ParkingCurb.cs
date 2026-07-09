using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Visual + physical curb strip for scale reference (1 u = 1 m).
    /// </summary>
    public static class ParkingCurb
    {
        public static GameObject Spawn(Transform parent, Vector3 laneOrigin, float laneHalfWidth)
        {
            float thickness = GameScale.ToWorld(GameScale.CurbThicknessM);
            float length = GameScale.ToWorld(GameScale.CurbLengthM);
            float clearance = GameScale.ToWorld(GameScale.CurbClearanceM);

            // Curb sits outside the parked-car envelope (positive X = curb side for current layout).
            float curbX = laneOrigin.x + laneHalfWidth + clearance + thickness * 0.5f;
            var go = new GameObject("Curb");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(curbX, laneOrigin.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CompassSquareSprites.CreateSolid(new Color(0.75f, 0.72f, 0.68f, 1f), 8);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(thickness, length);
            sr.sortingOrder = 0;
            sr.color = new Color(0.82f, 0.78f, 0.72f, 1f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(thickness, length);

            // Optional fail-on-hit if ParkingHazard exists on this GO later.
            if (go.GetComponent<Training.ParkingHazard>() == null)
            {
                go.AddComponent<Training.ParkingHazard>();
            }

            return go;
        }
    }
}
