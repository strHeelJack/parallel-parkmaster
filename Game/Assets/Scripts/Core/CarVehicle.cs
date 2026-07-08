using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Scene instance of a CarDefinition — sprite, collider, and archetype travel together.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CarWheelVisualizer))]
    public class CarVehicle : MonoBehaviour
    {
        [SerializeField] private CarDefinition definition = new CarDefinition();

        private SpriteRenderer spriteRenderer;
        private BoxCollider2D boxCollider;

        public CarDefinition Definition => definition;
        public CarArchetype Archetype => definition != null ? definition.Archetype : CarArchetype.Sedan;
        public CarWheelAxleLayout AxleLayout => definition != null
            ? definition.AxleLayout
            : CarWheelAxleLayout.FromDefinition(CarDefinitionCatalog.PlayerSedan);

        public void ApplyDefinition(CarDefinition def, bool refreshCollider = true)
        {
            definition = def != null ? def.Clone() : CarDefinitionCatalog.Get(CarArchetype.Sedan);
            EnsureComponents();
            spriteRenderer.sprite = CompassSquareSprites.CreateCarBody(definition);
            if (refreshCollider && boxCollider != null)
            {
                CarSpriteMetrics metrics = CompassSquareSprites.GetMetrics(definition);
                boxCollider.size = metrics.Size;
                boxCollider.offset = metrics.Offset;
            }

            if (TryGetComponent(out CarWheelVisualizer visualizer))
            {
                visualizer.Rebuild();
            }
        }

        private void Awake()
        {
            EnsureComponents();
            if (spriteRenderer.sprite == null && definition != null)
            {
                ApplyDefinition(definition, false);
            }
        }

        private void EnsureComponents()
        {
            spriteRenderer ??= GetComponent<SpriteRenderer>();
            boxCollider ??= GetComponent<BoxCollider2D>();
        }
    }
}