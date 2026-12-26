using UnityEngine;

namespace MyProject.Characters
{
    /// <summary>
    /// Lightweight shared skeletal animation for the sprite character rig.
    /// Compatible skins reuse the same motion; no per-outfit clips are required.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterVisualController))]
    public sealed class CharacterSpriteAnimationDriver : MonoBehaviour
    {
        public enum MotionState { Idle, Walk, Run, Work }

        [Header("Motion")]
        [SerializeField] private MotionState state;
        [SerializeField, Min(0.1f)] private float walkCycleSpeed = 7.2f;
        [SerializeField, Min(0.1f)] private float runCycleSpeed = 10.5f;
        [SerializeField, Min(0f)] private float walkSwingDegrees = 25f;
        [SerializeField, Min(0f)] private float runSwingDegrees = 38f;
        [SerializeField, Min(0f)] private float idleBreathingAmount = 0.018f;
        [SerializeField, Min(0f)] private float movementBlendSpeed = 9f;
        [SerializeField] private bool useAutomaticMovementDetection = true;

        private CharacterVisualController visual;
        private Transform root, body, spine, chest, head;
        private Transform leftArm, leftForearm, rightArm, rightForearm;
        private Transform leftLeg, leftFoot, rightLeg, rightFoot;
        private Vector3 rootRestPosition;
        private Quaternion bodyRest, spineRest, chestRest, headRest;
        private Quaternion leftArmRest, leftForearmRest, rightArmRest, rightForearmRest;
        private Quaternion leftLegRest, leftFootRest, rightLegRest, rightFootRest;
        private Vector3 previousPosition;
        private float cycle, movementBlend, detectedSpeed;
        private bool ready;\n        private bool manualMotionOverride;\n\n        /// <summary>Set a deliberate animation state. Manual states are not overwritten by movement detection.</summary>\n        public void SetMotion(MotionState motion)\n        {\n            state = motion;\n            manualMotionOverride = true;\n        }\n\n        /// <summary>Return control to automatic idle/walk detection based on the Player transform.</summary>\n        public void UseAutomaticMovementDetection(bool enabled = true)\n        {\n            useAutomaticMovementDetection = enabled;\n            manualMotionOverride = false;\n        }

        public MotionState State { get => state; set => SetMotion(value); }
        public float MovementSpeed => detectedSpeed;

        private void Awake()
        {
            visual = GetComponent<CharacterVisualController>();
            CacheBones();
            previousPosition = transform.position;
        }

        private void Update()
        {
            Vector3 delta = transform.position - previousPosition;
            delta.y = 0f;
            detectedSpeed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            previousPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (!ready) return;

            MotionState motion = state;
            if (useAutomaticMovementDetection && !manualMotionOverride)
                motion = detectedSpeed > 0.08f ? MotionState.Walk : MotionState.Idle;

            // Work is an upper-body action; keep the legs planted.
            float targetBlend = motion == MotionState.Walk || motion == MotionState.Run ? 1f : 0f;
            movementBlend = Mathf.MoveTowards(movementBlend, targetBlend,
                movementBlendSpeed * Time.deltaTime);

            float frequency = motion == MotionState.Run ? runCycleSpeed : walkCycleSpeed;
            if (motion == MotionState.Work) frequency = walkCycleSpeed * 0.72f;
            if (movementBlend > 0.001f || motion == MotionState.Work) cycle += Time.deltaTime * frequency;

            float swing = motion == MotionState.Run ? runSwingDegrees : walkSwingDegrees;
            float wave = Mathf.Sin(cycle);
            float opposite = Mathf.Sin(cycle + Mathf.PI);
            float breath = Mathf.Sin(Time.time * 2.1f) * idleBreathingAmount;

            root.localPosition = rootRestPosition + Vector3.up *
                (Mathf.Abs(Mathf.Sin(cycle)) * 0.035f * movementBlend + breath * (1f - movementBlend));
            body.localRotation = bodyRest * Quaternion.Euler(0f, 0f,
                Mathf.Sin(cycle * 0.5f) * 2.5f * movementBlend);
            spine.localRotation = spineRest * Quaternion.Euler(0f, 0f, wave * 2f * movementBlend);
            chest.localRotation = chestRest * Quaternion.Euler(0f, 0f,
                Mathf.Sin(cycle + 0.4f) * 1.5f * movementBlend);
            head.localRotation = headRest * Quaternion.Euler(0f, 0f,
                Mathf.Sin(cycle * 0.5f + 0.5f) * 1.8f * movementBlend);

            leftArm.localRotation = leftArmRest * Quaternion.Euler(0f, 0f, -wave * swing * 0.82f * movementBlend);
            rightArm.localRotation = rightArmRest * Quaternion.Euler(0f, 0f, -opposite * swing * 0.82f * movementBlend);
            leftForearm.localRotation = leftForearmRest * Quaternion.Euler(0f, 0f,
                Mathf.Max(0f, wave) * 8f * movementBlend);
            rightForearm.localRotation = rightForearmRest * Quaternion.Euler(0f, 0f,
                Mathf.Max(0f, opposite) * 8f * movementBlend);
            leftLeg.localRotation = leftLegRest * Quaternion.Euler(0f, 0f, wave * swing * movementBlend);
            rightLeg.localRotation = rightLegRest * Quaternion.Euler(0f, 0f, opposite * swing * movementBlend);
            leftFoot.localRotation = leftFootRest * Quaternion.Euler(0f, 0f,
                -Mathf.Max(0f, -wave) * 12f * movementBlend);
            rightFoot.localRotation = rightFootRest * Quaternion.Euler(0f, 0f,
                -Mathf.Max(0f, -opposite) * 12f * movementBlend);

            if (motion == MotionState.Work)
            {
                float workWave = Mathf.Sin(cycle * 2f);
                rightArm.localRotation = rightArmRest * Quaternion.Euler(0f, 0f, -35f - workWave * 18f);
                rightForearm.localRotation = rightForearmRest * Quaternion.Euler(0f, 0f, -25f + workWave * 24f);
                leftArm.localRotation = leftArmRest * Quaternion.Euler(0f, 0f, 18f + workWave * 5f);
            }
        }

        private void CacheBones()
        {
            if (visual == null) return;
            root = visual.GetBone("Root");
            body = visual.GetBone("Body");
            spine = visual.GetBone("Spine");
            chest = visual.GetBone("Chest");
            head = visual.GetBone("Head");
            leftArm = visual.GetBone("LeftArm");
            leftForearm = visual.GetBone("LeftForearm");
            rightArm = visual.GetBone("RightArm");
            rightForearm = visual.GetBone("RightForearm");
            leftLeg = visual.GetBone("LeftLeg");
            leftFoot = visual.GetBone("LeftFoot");
            rightLeg = visual.GetBone("RightLeg");
            rightFoot = visual.GetBone("RightFoot");

            ready = root && body && spine && chest && head && leftArm && leftForearm &&
                    rightArm && rightForearm && leftLeg && leftFoot && rightLeg && rightFoot;
            if (!ready) return;

            rootRestPosition = root.localPosition;
            bodyRest = body.localRotation;
            spineRest = spine.localRotation;
            chestRest = chest.localRotation;
            headRest = head.localRotation;
            leftArmRest = leftArm.localRotation;
            leftForearmRest = leftForearm.localRotation;
            rightArmRest = rightArm.localRotation;
            rightForearmRest = rightForearm.localRotation;
            leftLegRest = leftLeg.localRotation;
            leftFootRest = leftFoot.localRotation;
            rightLegRest = rightLeg.localRotation;
            rightFootRest = rightFoot.localRotation;
        }

        private void OnDisable()
        {
            if (!ready) return;
            root.localPosition = rootRestPosition;
            body.localRotation = bodyRest;
            spine.localRotation = spineRest;
            chest.localRotation = chestRest;
            head.localRotation = headRest;
            leftArm.localRotation = leftArmRest;
            leftForearm.localRotation = leftForearmRest;
            rightArm.localRotation = rightArmRest;
            rightForearm.localRotation = rightForearmRest;
            leftLeg.localRotation = leftLegRest;
            leftFoot.localRotation = leftFootRest;
            rightLeg.localRotation = rightLegRest;
            rightFoot.localRotation = rightFootRest;
        }
    }
}