using UnityEngine;

namespace MyProject.Characters
{
    /// <summary>
    /// Plays authored sprite frames. It changes only the visual body's SpriteRenderer
    /// and never moves or animates the Player transform.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterVisualController))]
    public sealed class CharacterSpriteAnimationDriver : MonoBehaviour
    {
        [SerializeField] private CharacterSpriteAnimationSet animationSet;
        [SerializeField] private bool useAutomaticMovementDetection = true;
        [SerializeField, Min(0.01f)] private float walkThreshold = 0.08f;
        [SerializeField, Min(0.1f)] private float runThreshold = 4f;
        [SerializeField, Range(1f, 1.5f)] private float directionHysteresis = 1.15f;

        private CharacterVisualController visual;
        private CharacterSpriteMotion motion = CharacterSpriteMotion.Idle;
        private CharacterSpriteMotion lastMotion;
        private CharacterDirection lastDirection;
        private float elapsed;
        private bool hasLastSelection;
        private bool manualMotionOverride;

        public CharacterSpriteMotion Motion => motion;

        public void SetAnimationSet(CharacterSpriteAnimationSet nextAnimationSet)
        {
            animationSet = nextAnimationSet;
            hasLastSelection = false;
            elapsed = 0f;
        }

        public void SetMotion(CharacterSpriteMotion nextMotion)
        {
            motion = nextMotion;
            manualMotionOverride = true;
        }

        public void UseAutomaticMovementDetection(bool enabled = true)
        {
            useAutomaticMovementDetection = enabled;
            manualMotionOverride = !enabled;
        }

        private void Awake()
        {
            visual = GetComponent<CharacterVisualController>();
        }

        private void Update()
        {
            if (visual == null)
                return;

            if (useAutomaticMovementDetection && !manualMotionOverride)
            {
                float speed = visual.MovementSpeed;
                motion = speed >= runThreshold
                    ? CharacterSpriteMotion.Run
                    : speed >= walkThreshold
                        ? CharacterSpriteMotion.Walk
                        : CharacterSpriteMotion.Idle;
            }

            CharacterDirection direction = visual.CurrentDirection;
            if (!hasLastSelection || motion != lastMotion || direction != lastDirection)
            {
                elapsed = 0f;
                lastMotion = motion;
                lastDirection = direction;
                hasLastSelection = true;
            }

            ApplyFrame(direction);
        }

        private void ApplyFrame(CharacterDirection direction)
        {
            if (animationSet == null)
            {
                visual.SetAnimatedBodySprite(null);
                return;
            }

            CharacterSpriteFrameSequence sequence = animationSet.GetSequence(direction, motion);

            // A missing Run sequence may reuse Walk; any other missing sequence falls back to Idle.
            if (IsEmpty(sequence) && motion == CharacterSpriteMotion.Run)
                sequence = animationSet.GetSequence(direction, CharacterSpriteMotion.Walk);
            if (IsEmpty(sequence) && motion != CharacterSpriteMotion.Idle)
                sequence = animationSet.GetSequence(direction, CharacterSpriteMotion.Idle);

            if (IsEmpty(sequence))
            {
                visual.SetAnimatedBodySprite(null);
                return;
            }

            elapsed += Time.deltaTime;
            int frameCount = sequence.frames.Length;
            int frameIndex = Mathf.FloorToInt(elapsed * Mathf.Max(0.1f, sequence.framesPerSecond));

            if (sequence.loop)
                frameIndex %= frameCount;
            else
                frameIndex = Mathf.Clamp(frameIndex, 0, frameCount - 1);

            Sprite frame = sequence.frames[frameIndex];
            if (frame == null)
            {
                for (int offset = 1; offset < frameCount; offset++)
                {
                    int candidate = sequence.loop
                        ? (frameIndex + offset) % frameCount
                        : Mathf.Min(frameIndex + offset, frameCount - 1);
                    if (sequence.frames[candidate] != null)
                    {
                        frame = sequence.frames[candidate];
                        break;
                    }
                }
            }

            visual.SetAnimatedBodySprite(frame);
        }

        private static bool IsEmpty(CharacterSpriteFrameSequence sequence)
        {
            if (sequence == null || sequence.frames == null || sequence.frames.Length == 0)
                return true;

            for (int i = 0; i < sequence.frames.Length; i++)
                if (sequence.frames[i] != null)
                    return false;

            return true;
        }

        private void OnDisable()
        {
            if (visual != null)
                visual.SetAnimatedBodySprite(null);
        }
    }
}