using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// One top-down tire on a car. Owned by <see cref="CarWheelSet"/>; cars do not spawn free wheels.
    /// Steerable wheels rotate about local Z (top-down yaw).
    /// </summary>
    [DisallowMultipleComponent]
    public class CarWheel : MonoBehaviour
    {
        [SerializeField] private int wheelIndex;
        [SerializeField] private bool steerable;
        [SerializeField] private float diameterM = 0.25f;

        private SpriteRenderer spriteRenderer;

        public int WheelIndex => wheelIndex;
        public bool Steerable => steerable;
        public float DiameterM => diameterM;

        public void Configure(
            int index,
            bool isSteer,
            Vector2 localCenter,
            float diameterMeters,
            float treadWidthM,
            float treadLengthM,
            Sprite treadSprite,
            int sortingOrder)
        {
            wheelIndex = index;
            steerable = isSteer;
            diameterM = diameterMeters;

            transform.localPosition = new Vector3(localCenter.x, localCenter.y, 0f);
            transform.localRotation = Quaternion.identity;

            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            spriteRenderer.sprite = treadSprite;
            spriteRenderer.color = Color.white;
            spriteRenderer.sortingOrder = sortingOrder;

            float spriteW = Mathf.Max(0.001f, treadSprite.bounds.size.x);
            float spriteH = Mathf.Max(0.001f, treadSprite.bounds.size.y);
            transform.localScale = new Vector3(
                treadWidthM / spriteW,
                treadLengthM / spriteH,
                1f);
        }

        /// <summary>Top-down steer angle in degrees (road-wheel). Art is negated for screen direction.</summary>
        public void SetSteerDegrees(float roadWheelDegrees)
        {
            if (!steerable)
            {
                transform.localRotation = Quaternion.identity;
                return;
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, -roadWheelDegrees);
        }
    }
}
