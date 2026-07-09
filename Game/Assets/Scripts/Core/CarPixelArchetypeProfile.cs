using UnityEngine;

namespace ExpertParkmaster.Core
{
    public readonly struct CarPixelArchetypeProfile
    {
        public readonly int DefaultWidthPx;
        public readonly int DefaultHeightPx;
        public readonly int WheelCount;
        public readonly float NosePinch;
        public readonly float TailPinch;
        public readonly float WaistPinch;
        public readonly float FenderBulge;
        public readonly float HoodScoopDepth;
        public readonly bool DualStripe;
        public readonly CarFrameLayout Layout;

        public CarPixelArchetypeProfile(
            int defaultWidthPx,
            int defaultHeightPx,
            int wheelCount,
            float nosePinch,
            float tailPinch,
            float waistPinch,
            float fenderBulge,
            float hoodScoopDepth,
            bool dualStripe,
            CarFrameLayout layout)
        {
            DefaultWidthPx = defaultWidthPx;
            DefaultHeightPx = defaultHeightPx;
            WheelCount = wheelCount;
            NosePinch = nosePinch;
            TailPinch = tailPinch;
            WaistPinch = waistPinch;
            FenderBulge = fenderBulge;
            HoodScoopDepth = hoodScoopDepth;
            DualStripe = dualStripe;
            Layout = layout;
        }

        public static CarPixelArchetypeProfile Get(CarPixelArchetype archetype)
        {
            return archetype switch
            {
                // Compact reference @ GameScale (1 u = 1 m, PPU 32 → ~57×146 px).
                CarPixelArchetype.Interceptor => new CarPixelArchetypeProfile(
                    GameScale.CompactWidthPx, GameScale.CompactLengthPx, 4,
                    nosePinch: 0.38f, tailPinch: 0.08f, waistPinch: 0f,
                    fenderBulge: 0.22f, hoodScoopDepth: 0.40f, dualStripe: true,
                    layout: CarFrameLayout.SpyHunterDefault),

                CarPixelArchetype.Enforcer => new CarPixelArchetypeProfile(
                    GameScale.CompactWidthPx + 2, GameScale.CompactLengthPx, 4,
                    nosePinch: 0.04f, tailPinch: 0.04f, waistPinch: 0f,
                    fenderBulge: 0.08f, hoodScoopDepth: 0f, dualStripe: false,
                    layout: CarFrameLayout.SpyHunterDefault),

                CarPixelArchetype.Pursuit => new CarPixelArchetypeProfile(
                    GameScale.CompactWidthPx - 4, GameScale.CompactLengthPx - 12, 4,
                    nosePinch: 0.34f, tailPinch: 0.30f, waistPinch: 0.18f,
                    fenderBulge: 0.20f, hoodScoopDepth: 0.15f, dualStripe: true,
                    layout: new CarFrameLayout
                    {
                        AxleToEndSpan = GameScale.CompactAxleToEndSpan,
                        HoodTrunkLengthMultiplier = 0.60f,
                        DriverLineFraction = 0.50f,
                    }),

                CarPixelArchetype.Roadster => new CarPixelArchetypeProfile(
                    GameScale.CompactWidthPx - 2, GameScale.CompactLengthPx - 16, 4,
                    nosePinch: 0.18f, tailPinch: 0.26f, waistPinch: 0f,
                    fenderBulge: 0.14f, hoodScoopDepth: 0.55f, dualStripe: false,
                    layout: new CarFrameLayout
                    {
                        AxleToEndSpan = GameScale.CompactAxleToEndSpan + 0.02f,
                        HoodTrunkLengthMultiplier = 0.78f,
                        DriverLineFraction = 0.40f,
                    }),

                CarPixelArchetype.Limousine => new CarPixelArchetypeProfile(
                    58, 228, 4,
                    nosePinch: 0.06f, tailPinch: 0.06f, waistPinch: 0f,
                    fenderBulge: 0.06f, hoodScoopDepth: 0f, dualStripe: false,
                    layout: CarFrameLayout.LimousineDefault),

                CarPixelArchetype.SemiRig => new CarPixelArchetypeProfile(
                    76, 304, 18,
                    nosePinch: 0.12f, tailPinch: 0.04f, waistPinch: 0f,
                    fenderBulge: 0.10f, hoodScoopDepth: 0f, dualStripe: false,
                    layout: new CarFrameLayout
                    {
                        AxleToEndSpan = 0.18f,
                        HoodTrunkLengthMultiplier = 0.50f,
                        DriverLineFraction = 0.14f,
                    }),

                CarPixelArchetype.MonsterTruck => new CarPixelArchetypeProfile(
                    78, 168, 4,
                    nosePinch: 0.08f, tailPinch: 0.10f, waistPinch: 0f,
                    fenderBulge: 0.35f, hoodScoopDepth: 0.25f, dualStripe: true,
                    layout: new CarFrameLayout
                    {
                        AxleToEndSpan = 0.28f,
                        HoodTrunkLengthMultiplier = 0.68f,
                        DriverLineFraction = 0.46f,
                    }),

                _ => Get(CarPixelArchetype.Interceptor),
            };
        }

        public float WidthAt(float lengthT, float axleProximity, CarPixelArchetype archetype)
        {
            if (archetype == CarPixelArchetype.SemiRig)
            {
                return SemiCabTrailerWidth(lengthT);
            }

            if (archetype == CarPixelArchetype.MonsterTruck)
            {
                return 0.98f + FenderBulge * axleProximity * 0.15f;
            }

            if (archetype == CarPixelArchetype.Limousine)
            {
                float cap = lengthT < 0.08f || lengthT > 0.92f ? 0.88f : 1f;
                return cap;
            }

            if (archetype == CarPixelArchetype.Enforcer)
            {
                return 0.96f + FenderBulge * axleProximity * 0.5f;
            }

            if (archetype == CarPixelArchetype.Pursuit)
            {
                float nose = lengthT < 0.5f ? Mathf.Lerp(1f, 1f - NosePinch, lengthT * 2f) : 1f;
                float tail = lengthT > 0.5f ? Mathf.Lerp(1f, 1f - TailPinch, (lengthT - 0.5f) * 2f) : 1f;
                float waist = 1f - WaistPinch * Mathf.Exp(-Mathf.Pow((lengthT - 0.5f) / 0.22f, 2f));
                float pinch = lengthT < 0.5f ? nose : tail;
                return pinch * waist * (1f + FenderBulge * axleProximity);
            }

            if (archetype == CarPixelArchetype.Roadster)
            {
                float hood = lengthT > 0.42f ? Mathf.Lerp(1f, 0.72f, (lengthT - 0.42f) / 0.58f) : 1f;
                float deck = lengthT < 0.22f ? Mathf.Lerp(0.78f, 1f, lengthT / 0.22f) : 1f;
                return Mathf.Min(hood, deck) * (1f + FenderBulge * axleProximity);
            }

            float nosePinch = Mathf.Lerp(1f, 1f - NosePinch, lengthT < 0.5f ? lengthT * 2f : 0f);
            float tailPinch = Mathf.Lerp(1f, 1f - TailPinch, lengthT > 0.5f ? (lengthT - 0.5f) * 2f : 0f);
            float blend = lengthT < 0.5f ? nosePinch : tailPinch;
            return blend * (1f + FenderBulge * axleProximity);
        }

        private float SemiCabTrailerWidth(float lengthT)
        {
            if (lengthT > 0.72f)
            {
                return Mathf.Lerp(0.88f, 0.76f, (lengthT - 0.72f) / 0.28f);
            }

            if (lengthT > 0.68f)
            {
                return 0.70f;
            }

            return 1f;
        }
    }
}