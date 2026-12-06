using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Puts the four cars in two rows and frames that block for the phone.
    /// </summary>
    public class VehicleSelectCameraFit : MonoBehaviour
    {
        private Camera cam;
        private int lastWidth;
        private int lastHeight;

        public static void ArrangeAndEnsure()
        {
            ArrangePickers();
            Camera main = Camera.main;
            if (main != null && main.GetComponent<VehicleSelectCameraFit>() == null)
            {
                main.gameObject.AddComponent<VehicleSelectCameraFit>();
            }
        }

        private static void ArrangePickers()
        {
            VehicleGalleryPicker[] pickers = Object.FindObjectsByType<VehicleGalleryPicker>(FindObjectsSortMode.None);
            var playable = new System.Collections.Generic.List<VehicleGalleryPicker>();
            for (int i = 0; i < pickers.Length; i++)
            {
                if (PlayerVehicleCatalog.IsPlayable(pickers[i].VehicleId))
                {
                    playable.Add(pickers[i]);
                }
            }

            playable.Sort((a, b) =>
                System.Array.IndexOf(PlayerVehicleCatalog.PlayableIds, a.VehicleId)
                    .CompareTo(System.Array.IndexOf(PlayerVehicleCatalog.PlayableIds, b.VehicleId)));

            for (int i = 0; i < playable.Count; i++)
            {
                playable[i].transform.position = VehicleSelectLayout.PlayableSlot(i);
            }

            VehicleSelectConfirmDock dock = Object.FindAnyObjectByType<VehicleSelectConfirmDock>();
            if (dock != null)
            {
                dock.transform.position = VehicleSelectLayout.SelectedDockPosition;
            }
        }

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            ArrangePickers();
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

            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;
            bool any = false;
            VehicleGalleryPicker[] pickers = Object.FindObjectsByType<VehicleGalleryPicker>(FindObjectsSortMode.None);
            for (int i = 0; i < pickers.Length; i++)
            {
                if (!PlayerVehicleCatalog.IsPlayable(pickers[i].VehicleId))
                {
                    continue;
                }

                SpriteRenderer[] sprites = pickers[i].GetComponentsInChildren<SpriteRenderer>();
                for (int s = 0; s < sprites.Length; s++)
                {
                    Bounds bounds = sprites[s].bounds;
                    minX = Mathf.Min(minX, bounds.min.x);
                    maxX = Mathf.Max(maxX, bounds.max.x);
                    minY = Mathf.Min(minY, bounds.min.y);
                    maxY = Mathf.Max(maxY, bounds.max.y);
                    any = true;
                }
            }

            if (!any)
            {
                return;
            }

            float rowHalf = (maxX - minX) * 0.5f;
            float halfHeight = (maxY - minY) * 0.5f;
            float centerY = (maxY + minY) * 0.5f;
            float centerX = (maxX + minX) * 0.5f;
            float aspect = (float)Screen.width / Screen.height;
            const float pad = 1.18f;
            float sizeForHeight = halfHeight * pad;
            float sizeForWidth = rowHalf * pad / Mathf.Max(0.25f, aspect);
            cam.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);

            Vector3 position = cam.transform.position;
            cam.transform.position = new Vector3(centerX, centerY, position.z);
        }
    }
}
