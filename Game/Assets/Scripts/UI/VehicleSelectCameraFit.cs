using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Frames the four-car row and the dock car for the current screen.
    /// A fixed camera shows only the middle cars on a tall phone.
    /// </summary>
    public class VehicleSelectCameraFit : MonoBehaviour
    {
        private Camera cam;
        private int lastWidth;
        private int lastHeight;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            Fit();
        }

        private void LateUpdate()
        {
            if (Screen.width == lastWidth && Screen.height == lastHeight)
            {
                return;
            }

            Fit();
        }

        private void Fit()
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            if (cam == null || !cam.orthographic || Screen.height < 1)
            {
                return;
            }

            lastWidth = Screen.width;
            lastHeight = Screen.height;

            float maxHalfWidth = 0.9f;
            float maxHalfLength = 2.2f;
            string[] ids = PlayerVehicleCatalog.PlayableIds;
            for (int i = 0; i < ids.Length; i++)
            {
                CarDefinition def = PlayerVehicleCatalog.Get(ids[i]);
                if (def == null)
                {
                    continue;
                }

                maxHalfWidth = Mathf.Max(maxHalfWidth, def.WorldWidth * 0.5f);
                maxHalfLength = Mathf.Max(maxHalfLength, def.WorldLength * 0.5f);
            }

            float rowHalf = (VehicleSelectLayout.PlayableCount - 1) * 0.5f * VehicleSelectLayout.SlotSpacing
                + maxHalfWidth;
            float yMax = maxHalfLength;
            float yMin = VehicleSelectLayout.SelectedDockPosition.y - maxHalfLength;
            float halfHeight = (yMax - yMin) * 0.5f;
            float centerY = (yMax + yMin) * 0.5f;
            float aspect = (float)Screen.width / Screen.height;
            const float pad = 1.18f;
            float sizeForHeight = halfHeight * pad;
            float sizeForWidth = rowHalf * pad / Mathf.Max(0.25f, aspect);
            cam.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);

            Vector3 position = cam.transform.position;
            cam.transform.position = new Vector3(0f, centerY, position.z);
        }
    }
}
