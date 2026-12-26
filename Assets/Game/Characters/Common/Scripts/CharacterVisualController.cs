using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyProject.Characters
{
    /// <summary>
    /// Visual-only adapter for the existing Player. It creates a separate CharacterVisualRoot
    /// and never reads input, moves the Player, or changes its CharacterController.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterVisualController : MonoBehaviour
    {
        private const string VisualRootName = "CharacterVisualRoot";
        [Header("Appearance")]
        [SerializeField] private CharacterAppearanceCatalog catalog;
        [SerializeField] private CharacterAppearanceData appearance = new CharacterAppearanceData();
        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private Camera directionCamera;
        [SerializeField, Min(0.01f)] private float movementThreshold = 0.02f;

        private Transform visualRoot;
        private Transform skeletonRoot;
        private SortingGroup sortingGroup;
        private CharacterDirection currentDirection = CharacterDirection.South;
        private Vector3 previousPosition;
        private bool initialized;

        public CharacterAppearanceData Appearance => appearance.Clone();
        public CharacterDirection CurrentDirection => currentDirection;
        public Transform VisualRoot => visualRoot;
        public event Action AppearanceChanged;

        private void Awake()
        {
            EnsureVisualHierarchy();
            previousPosition = transform.position;
            if (directionCamera == null) directionCamera = Camera.main;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            Vector3 delta = transform.position - previousPosition;
            delta.y = 0f;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (speed > movementThreshold && directionCamera != null)
                currentDirection = ResolveDirection(delta, directionCamera.transform);

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                SetFloatIfPresent("MoveSpeed", speed);
                SetIntegerIfPresent("Direction", (int)currentDirection);
                SetBoolIfPresent("IsMoving", speed > movementThreshold);
            }
            previousPosition = transform.position;
        }

        public void ApplyAppearance(CharacterAppearanceData data)
        {
            if (data == null) return;
            EnsureVisualHierarchy();
            appearance = data.Clone();
            RefreshAppearance();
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

        public Transform GetBone(string boneName)
        {
            EnsureVisualHierarchy();
            Transform[] children = skeletonRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
                if (children[i].name == boneName) return children[i];
            return null;
        }

        private void EnsureVisualHierarchy()
        {
            if (initialized) return;
            Transform existing = transform.Find(VisualRootName);
            visualRoot = existing != null ? existing : new GameObject(VisualRootName).transform;
            if (existing == null) visualRoot.SetParent(transform, false);

            sortingGroup = visualRoot.GetComponent<SortingGroup>();
            if (sortingGroup == null) sortingGroup = visualRoot.gameObject.AddComponent<SortingGroup>();

            Transform skeleton = visualRoot.Find("Skeleton");
            skeletonRoot = skeleton != null ? skeleton : new GameObject("Skeleton").transform;
            if (skeleton == null) skeletonRoot.SetParent(visualRoot, false);

            CreateBone("Root", skeletonRoot, Vector3.zero);
            CreateBone("Body", GetBoneInternal("Root"), Vector3.zero);
            CreateBone("Spine", GetBoneInternal("Body"), new Vector3(0f, 0.35f, 0f));
            CreateBone("Chest", GetBoneInternal("Spine"), new Vector3(0f, 0.25f, 0f));
            CreateBone("Neck", GetBoneInternal("Chest"), new Vector3(0f, 0.25f, 0f));
            CreateBone("Head", GetBoneInternal("Neck"), new Vector3(0f, 0.15f, 0f));
            CreateBone("LeftArm", GetBoneInternal("Chest"), new Vector3(-0.2f, 0.12f, 0f));
            CreateBone("LeftForearm", GetBoneInternal("LeftArm"), new Vector3(-0.2f, -0.12f, 0f));
            CreateBone("LeftHand", GetBoneInternal("LeftForearm"), new Vector3(-0.18f, -0.08f, 0f));
            CreateBone("RightArm", GetBoneInternal("Chest"), new Vector3(0.2f, 0.12f, 0f));
            CreateBone("RightForearm", GetBoneInternal("RightArm"), new Vector3(0.2f, -0.12f, 0f));
            CreateBone("RightHand", GetBoneInternal("RightForearm"), new Vector3(0.18f, -0.08f, 0f));
            CreateBone("LeftLeg", GetBoneInternal("Body"), new Vector3(-0.1f, -0.15f, 0f));
            CreateBone("LeftFoot", GetBoneInternal("LeftLeg"), new Vector3(0f, -0.3f, 0f));
            CreateBone("RightLeg", GetBoneInternal("Body"), new Vector3(0.1f, -0.15f, 0f));
            CreateBone("RightFoot", GetBoneInternal("RightLeg"), new Vector3(0f, -0.3f, 0f));
            CreateBone("RightHandSocket", GetBoneInternal("RightHand"), Vector3.zero);
            CreateBone("LeftHandSocket", GetBoneInternal("LeftHand"), Vector3.zero);
            CreateBone("BackSocket", GetBoneInternal("Chest"), new Vector3(0f, 0.05f, -0.12f));
            CreateBone("HeadSocket", GetBoneInternal("Head"), Vector3.zero);

            animator = animator != null ? animator : visualRoot.GetComponent<Animator>();
            if (animator == null) animator = visualRoot.gameObject.AddComponent<Animator>();
            initialized = true;
            RefreshAppearance();
        }

        private Transform GetBoneInternal(string name)
        {
            Transform[] all = skeletonRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++) if (all[i].name == name) return all[i];
            return null;
        }

        private static Transform CreateBone(string name, Transform parent, Vector3 localPosition)
        {
            Transform bone = parent.Find(name);
            if (bone == null)
            {
                bone = new GameObject(name).transform;
                bone.SetParent(parent, false);
            }
            bone.localPosition = localPosition;
            return bone;
        }

        private void RefreshAppearance()
        {
            foreach (CharacterAppearanceSlot slot in Enum.GetValues(typeof(CharacterAppearanceSlot)))
            {
                CharacterAppearanceOption option = catalog != null
                    ? catalog.Find(slot, appearance.GetId(slot), appearance.bodyType)
                    : null;

                if (slot == CharacterAppearanceSlot.SkinColor ||
                    slot == CharacterAppearanceSlot.EyeColor ||
                    slot == CharacterAppearanceSlot.HairColor ||
                    slot == CharacterAppearanceSlot.BeardColor)
                    continue;

                if (option == null && slot != CharacterAppearanceSlot.Body)
                    continue;

                Color tint = option != null ? option.tint : Color.white;
                CharacterAppearanceSlot colorSlot;
                if (TryGetColorSlot(slot, out colorSlot))
                {
                    CharacterAppearanceOption colorOption = catalog != null
                        ? catalog.Find(colorSlot, appearance.GetId(colorSlot), appearance.bodyType)
                        : null;
                    if (colorOption != null) tint *= colorOption.tint;
                }

                if (slot == CharacterAppearanceSlot.Shoes)
                {
                    RefreshSlotRenderer(GetBoneInternal("LeftFoot"), "Appearance_Shoes_Left", option, tint, GetSortingOrder(slot));
                    RefreshSlotRenderer(GetBoneInternal("RightFoot"), "Appearance_Shoes_Right", option, tint, GetSortingOrder(slot));
                    continue;
                }

                Transform parent = GetSlotParent(slot);
                if (parent != null)
                    RefreshSlotRenderer(parent, "Appearance_" + slot, option, tint, GetSortingOrder(slot));
            }
        }

        private static void RefreshSlotRenderer(
            Transform parent,
            string objectName,
            CharacterAppearanceOption option,
            Color tint,
            int sortingOrder)
        {
            if (parent == null) return;

            Transform slotTransform = parent.Find(objectName);
            if (slotTransform == null)
            {
                slotTransform = new GameObject(objectName).transform;
                slotTransform.SetParent(parent, false);
            }

            SpriteRenderer renderer = slotTransform.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = slotTransform.gameObject.AddComponent<SpriteRenderer>();

            renderer.sprite = option != null ? option.sprite : null;
            renderer.color = tint;
            renderer.enabled = renderer.sprite != null;
            renderer.sortingOrder = sortingOrder;
        }

        private static bool TryGetColorSlot(CharacterAppearanceSlot slot, out CharacterAppearanceSlot colorSlot)
        {
            switch (slot)
            {
                case CharacterAppearanceSlot.Body: colorSlot = CharacterAppearanceSlot.SkinColor; return true;
                case CharacterAppearanceSlot.Eyes: colorSlot = CharacterAppearanceSlot.EyeColor; return true;
                case CharacterAppearanceSlot.Hair: colorSlot = CharacterAppearanceSlot.HairColor; return true;
                case CharacterAppearanceSlot.Beard: colorSlot = CharacterAppearanceSlot.BeardColor; return true;
                default: colorSlot = CharacterAppearanceSlot.Body; return false;
            }
        }

        private Transform GetSlotParent(CharacterAppearanceSlot slot)
        {
            switch (slot)
            {
                case CharacterAppearanceSlot.Body:
                case CharacterAppearanceSlot.SkinColor: return GetBoneInternal("Body");
                case CharacterAppearanceSlot.Face:
                case CharacterAppearanceSlot.Eyes:
                case CharacterAppearanceSlot.EyeColor:
                case CharacterAppearanceSlot.Eyebrows:
                case CharacterAppearanceSlot.Nose:
                case CharacterAppearanceSlot.Mouth:
                case CharacterAppearanceSlot.Hair:
                case CharacterAppearanceSlot.HairColor:
                case CharacterAppearanceSlot.Beard:
                case CharacterAppearanceSlot.BeardColor:
                case CharacterAppearanceSlot.Hat:
                case CharacterAppearanceSlot.Glasses: return GetBoneInternal("Head");
                case CharacterAppearanceSlot.Shirt:
                case CharacterAppearanceSlot.Jacket:
                case CharacterAppearanceSlot.Accessory: return GetBoneInternal("Chest");
                case CharacterAppearanceSlot.Tool: return GetBoneInternal("RightHandSocket");
                case CharacterAppearanceSlot.Pants:
                case CharacterAppearanceSlot.Dress: return GetBoneInternal("Body");
                default: return skeletonRoot;
            }
        }

        private static int GetSortingOrder(CharacterAppearanceSlot slot)
        {
            switch (slot)
            {
                case CharacterAppearanceSlot.Body: return 0;
                case CharacterAppearanceSlot.Pants:
                case CharacterAppearanceSlot.Dress: return 10;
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
                case CharacterAppearanceSlot.Tool: return 80;\n                case CharacterAppearanceSlot.Tool: return 80;
                case CharacterAppearanceSlot.Shoes: return 15;
                default: return 25;
            }
        }

        private bool HasParameter(string parameterName, AnimatorControllerParameterType type)
        {
            if (animator == null) return false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.name == parameterName && parameter.type == type) return true;
            return false;
        }

        private void SetFloatIfPresent(string parameterName, float value)
        {
            if (HasParameter(parameterName, AnimatorControllerParameterType.Float))
                animator.SetFloat(parameterName, value);
        }

        private void SetIntegerIfPresent(string parameterName, int value)
        {
            if (HasParameter(parameterName, AnimatorControllerParameterType.Int))
                animator.SetInteger(parameterName, value);
        }

        private void SetBoolIfPresent(string parameterName, bool value)
        {
            if (HasParameter(parameterName, AnimatorControllerParameterType.Bool))
                animator.SetBool(parameterName, value);
        }

        private static CharacterDirection ResolveDirection(Vector3 movement, Transform cameraTransform)
        {
            Vector3 right = cameraTransform.right;
            Vector3 forward = cameraTransform.forward;
            right.y = 0f;
            forward.y = 0f;
            right.Normalize();
            forward.Normalize();
            float horizontal = Vector3.Dot(movement.normalized, right);
            float vertical = Vector3.Dot(movement.normalized, forward);
            if (Mathf.Abs(horizontal) >= Mathf.Abs(vertical))
                return horizontal < 0f ? CharacterDirection.West : CharacterDirection.East;
            return vertical < 0f ? CharacterDirection.South : CharacterDirection.North;
        }
    }
}