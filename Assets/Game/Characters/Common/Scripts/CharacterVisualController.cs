using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyProject.Characters
{
    /// <summary>
    /// Sprite-only visual adapter for the existing Player.
    /// It never reads input, moves the Player, or changes gameplay collision/navigation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterVisualController : MonoBehaviour
    {
        private const string VisualRootName = "CharacterVisualRoot";

        [Header("Appearance")]
        [SerializeField] private CharacterAppearanceCatalog catalog;
        [SerializeField] private CharacterAppearanceData appearance = new CharacterAppearanceData();
        [SerializeField, Min(0.1f)] private float targetVisualHeight = 1.7f;

        [Header("Direction")]
        [SerializeField] private Camera directionCamera;
        [SerializeField, Min(0.01f)] private float movementThreshold = 0.02f;
        [SerializeField, Range(1f, 1.5f)] private float directionHysteresis = 1.15f;

        private Transform visualRoot;
        private SpriteRenderer bodyRenderer;
        private Sprite baseBodySprite;
        private Sprite animatedBodySprite;
        private CharacterDirection currentDirection = CharacterDirection.South;
        private Vector3 previousPosition;
        private Vector3 smoothedVelocity;
        private bool initialized;

        public CharacterAppearanceData Appearance => appearance.Clone();
        public CharacterDirection CurrentDirection => currentDirection;
        public Transform VisualRoot => visualRoot;
        public float MovementSpeed { get; private set; }
        public event Action AppearanceChanged;
        public event Action<CharacterDirection> DirectionChanged;

        private void Awake()
        {
            EnsureVisualHierarchy();
            previousPosition = transform.position;
            if (directionCamera == null)
                directionCamera = Camera.main;
        }

        private void LateUpdate()
        {
            if (!initialized)
                return;

            if (directionCamera != null && visualRoot != null)
                visualRoot.rotation = Quaternion.LookRotation(-directionCamera.transform.forward, directionCamera.transform.up);

            Vector3 delta = transform.position - previousPosition;
            delta.y = 0f;
            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 frameVelocity = delta / deltaTime;

            // Smooth render-frame velocity so FixedUpdate-driven movement does not
            // alternate between full-speed and zero-speed samples every other frame.
            float smoothing = 1f - Mathf.Exp(-deltaTime * 18f);
            smoothedVelocity = Vector3.Lerp(smoothedVelocity, frameVelocity, smoothing);
            MovementSpeed = smoothedVelocity.magnitude;

            if (MovementSpeed > movementThreshold && directionCamera != null)
            {
                CharacterDirection nextDirection = ResolveDirection(smoothedVelocity, directionCamera.transform, currentDirection);
                if (nextDirection != currentDirection)
                {
                    currentDirection = nextDirection;
                    RefreshAppearance(true);
                    DirectionChanged?.Invoke(currentDirection);
                }
            }

            previousPosition = transform.position;
        }

        public void ApplyAppearance(CharacterAppearanceData data)
        {
            if (data == null)
                return;

            EnsureVisualHierarchy();
            appearance = data.Clone();
            RefreshAppearance(false);
            AppearanceChanged?.Invoke();
        }

        public void SetBodyType(CharacterBodyType bodyType)
        {
            CharacterAppearanceData next = Appearance;
            next.bodyType = bodyType;
            ApplyAppearance(next);
        }

        public void SetOption(CharacterAppearanceSlot slot, string id)
        {
            CharacterAppearanceData next = Appearance;
            next.SetId(slot, id);
            ApplyAppearance(next);
        }

        /// <summary>Overrides only the body sprite for the current animation frame.</summary>
        public void SetAnimatedBodySprite(Sprite sprite)
        {
            animatedBodySprite = sprite;
            if (bodyRenderer == null)
                return;

            bodyRenderer.sprite = animatedBodySprite != null ? animatedBodySprite : baseBodySprite;
            bodyRenderer.enabled = bodyRenderer.sprite != null;
        }

        private void EnsureVisualHierarchy()
        {
            if (initialized)
                return;

            Transform existing = transform.Find(VisualRootName);
            visualRoot = existing != null ? existing : new GameObject(VisualRootName).transform;
            if (existing == null)
                visualRoot.SetParent(transform, false);

            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;

            if (visualRoot.GetComponent<SortingGroup>() == null)
                visualRoot.gameObject.AddComponent<SortingGroup>();

            initialized = true;
            RefreshAppearance(false);
        }

        private void RefreshAppearance(bool preserveAnimatedSprite)
        {
            if (visualRoot == null)
                return;

            Sprite previousAnimatedSprite = preserveAnimatedSprite ? animatedBodySprite : null;
            if (!preserveAnimatedSprite)
                animatedBodySprite = null;
            bodyRenderer = null;
            baseBodySprite = null;

            foreach (CharacterAppearanceSlot slot in Enum.GetValues(typeof(CharacterAppearanceSlot)))
            {
                if (IsColorOnlySlot(slot))
                    continue;

                CharacterAppearanceOption option = catalog != null
                    ? catalog.Find(slot, appearance.GetId(slot), appearance.bodyType)
                    : null;

                Sprite sprite = option != null ? option.GetSprite(currentDirection) : null;
                Color tint = option != null ? option.tint : Color.white;

                CharacterAppearanceSlot colorSlot;
                if (TryGetColorSlot(slot, out colorSlot))
                {
                    CharacterAppearanceOption colorOption = catalog != null
                        ? catalog.Find(colorSlot, appearance.GetId(colorSlot), appearance.bodyType)
                        : null;
                    if (colorOption != null)
                        tint *= colorOption.tint;
                }

                RefreshSlotRenderer(slot, sprite, tint, GetSortingOrder(slot));
            }

            if (preserveAnimatedSprite && bodyRenderer != null)
            {
                animatedBodySprite = previousAnimatedSprite;
                bodyRenderer.sprite = animatedBodySprite != null ? animatedBodySprite : baseBodySprite;
                bodyRenderer.enabled = bodyRenderer.sprite != null;
            }

            ApplyVisualHeight();
        }

        private void ApplyVisualHeight()
        {
            if (visualRoot == null)
                return;

            float sourceHeight = baseBodySprite != null ? baseBodySprite.bounds.size.y : 0f;
            float scale = sourceHeight > 0.001f ? targetVisualHeight / sourceHeight : 1f;
            visualRoot.localScale = Vector3.one * scale;
        }

        private void RefreshSlotRenderer(CharacterAppearanceSlot slot, Sprite sprite, Color tint, int sortingOrder)
        {
            string objectName = "Appearance_" + slot;
            Transform slotTransform = visualRoot.Find(objectName);

            if (slotTransform == null && sprite == null && slot != CharacterAppearanceSlot.Body)
                return;

            if (slotTransform == null)
            {
                slotTransform = new GameObject(objectName).transform;
                slotTransform.SetParent(visualRoot, false);
            }

            SpriteRenderer renderer = slotTransform.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = slotTransform.gameObject.AddComponent<SpriteRenderer>();

            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.enabled = sprite != null;
            renderer.sortingOrder = sortingOrder;

            if (slot == CharacterAppearanceSlot.Body)
            {
                bodyRenderer = renderer;
                baseBodySprite = sprite;
            }
        }

        private static bool IsColorOnlySlot(CharacterAppearanceSlot slot)
        {
            return slot == CharacterAppearanceSlot.SkinColor ||
                   slot == CharacterAppearanceSlot.EyeColor ||
                   slot == CharacterAppearanceSlot.HairColor ||
                   slot == CharacterAppearanceSlot.BeardColor;
        }

        private static bool TryGetColorSlot(CharacterAppearanceSlot slot, out CharacterAppearanceSlot colorSlot)
        {
            switch (slot)
            {
                case CharacterAppearanceSlot.Body:
                    colorSlot = CharacterAppearanceSlot.SkinColor;
                    return true;
                case CharacterAppearanceSlot.Eyes:
                    colorSlot = CharacterAppearanceSlot.EyeColor;
                    return true;
                case CharacterAppearanceSlot.Hair:
                    colorSlot = CharacterAppearanceSlot.HairColor;
                    return true;
                case CharacterAppearanceSlot.Beard:
                    colorSlot = CharacterAppearanceSlot.BeardColor;
                    return true;
                default:
                    colorSlot = CharacterAppearanceSlot.Body;
                    return false;
            }
        }

        private static int GetSortingOrder(CharacterAppearanceSlot slot)
        {
            switch (slot)
            {
                case CharacterAppearanceSlot.Body: return 0;
                case CharacterAppearanceSlot.Pants:
                case CharacterAppearanceSlot.Dress:
                case CharacterAppearanceSlot.Shoes: return 10;
                case CharacterAppearanceSlot.Shirt:
                case CharacterAppearanceSlot.Jacket: return 20;
                case CharacterAppearanceSlot.Face: return 30;
                case CharacterAppearanceSlot.Eyes:
                case CharacterAppearanceSlot.Eyebrows:
                case CharacterAppearanceSlot.Nose:
                case CharacterAppearanceSlot.Mouth: return 40;
                case CharacterAppearanceSlot.Beard: return 45;
                case CharacterAppearanceSlot.Hair: return 50;
                case CharacterAppearanceSlot.Hat:
                case CharacterAppearanceSlot.Glasses: return 60;
                case CharacterAppearanceSlot.Accessory: return 70;
                case CharacterAppearanceSlot.Tool: return 80;
                default: return 25;
            }
        }

        private CharacterDirection ResolveDirection(Vector3 movement, Transform cameraTransform, CharacterDirection previousDirection)
        {
            Vector3 right = cameraTransform.right;
            Vector3 forward = cameraTransform.forward;
            right.y = 0f;
            forward.y = 0f;
            right.Normalize();
            forward.Normalize();

            float horizontal = Vector3.Dot(movement.normalized, right);
            float vertical = Vector3.Dot(movement.normalized, forward);

            // The billboard faces the camera, which reverses its local horizontal axis.
            // Match the authored West/East sprite labels to the actual screen-space travel.
            float absHorizontal = Mathf.Abs(horizontal);
            float absVertical = Mathf.Abs(vertical);
            bool previousIsHorizontal = previousDirection == CharacterDirection.West || previousDirection == CharacterDirection.East;
            bool previousIsVertical = previousDirection == CharacterDirection.North || previousDirection == CharacterDirection.South;

            CharacterDirection candidate = absHorizontal >= absVertical
                ? (horizontal < 0f ? CharacterDirection.East : CharacterDirection.West)
                : (vertical < 0f ? CharacterDirection.South : CharacterDirection.North);

            // Keep the previous axis near a diagonal boundary, but never block a real
            // reversal from West to East (or South to North).
            bool candidateIsHorizontal = candidate == CharacterDirection.West || candidate == CharacterDirection.East;
            if (previousIsHorizontal && !candidateIsHorizontal &&
                absHorizontal >= absVertical * directionHysteresis)
                return previousDirection;
            if (previousIsVertical && candidateIsHorizontal &&
                absVertical >= absHorizontal * directionHysteresis)
                return previousDirection;

            return candidate;
        }
    }
}