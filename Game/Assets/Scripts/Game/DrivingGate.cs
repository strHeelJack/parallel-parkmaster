using ExpertParkmaster.Core;
using ExpertParkmaster.Input;
using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Single owner for "can the player drive right now?"
    /// FailFlow / WinFlow / RunDirector call Halt / Resume — no scattered Find+disable.
    /// </summary>
    public class DrivingGate : MonoBehaviour
    {
        private CarController player;
        private bool driving = true;

        public bool IsDrivingEnabled => driving;

        /// <summary>Cache the player after each stage spawn.</summary>
        public void BindPlayer(CarController car)
        {
            player = car;
        }

        public void Halt()
        {
            driving = false;
            if (player != null)
            {
                player.HaltMotion();
                player.SetInputs(0f, 0f, 0f);
            }

            SetInputEnabled(false);
        }

        public void Resume()
        {
            driving = true;
            if (player != null)
            {
                player.enabled = true;
                GameplayPhysics2D.EnsureDynamicPlayer(player.gameObject);
            }

            SetInputEnabled(true);

            // Bay may accept another P after retry / next stage.
            ParkingZone[] zones = FindObjectsByType<ParkingZone>(FindObjectsInactive.Include);
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i]?.UnlockScoring();
            }
        }

        private static void SetInputEnabled(bool enabled)
        {
            CarInputAggregator agg = FindFirstObjectByType<CarInputAggregator>();
            if (agg != null)
            {
                agg.enabled = enabled;
            }

            DiscreteSteeringInput discrete = FindFirstObjectByType<DiscreteSteeringInput>();
            if (discrete != null)
            {
                discrete.enabled = enabled;
            }

            DesktopLuxuryInput luxury = FindFirstObjectByType<DesktopLuxuryInput>();
            if (luxury != null)
            {
                luxury.enabled = enabled;
            }
        }
    }
}
