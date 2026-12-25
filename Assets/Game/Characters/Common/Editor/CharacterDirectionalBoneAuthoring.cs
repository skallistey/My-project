#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Creates a pixel-space starter skeleton fitted proportionally to each SpriteRect.
    /// Positions are authored as normalized landmarks, then converted to parent-local
    /// SpriteBone coordinates using the slice dimensions. Root is relative to the slice origin.
    /// </summary>
    public static class CharacterDirectionalBoneAuthoring
    {
        private const string MenuPath = "My Project/Characters/Create Starter Bones For Directional Sheet";

        private struct Landmark
        {
            public string name;
            public int parent;
            public Vector2 normalized;
            public float length;

            public Landmark(string name, int parent, float x, float y, float length)
            {
                this.name = name;
                this.parent = parent;
                normalized = new Vector2(x, y);
                this.length = length;
            }
        }

        // Coordinates are normalized to the slice rectangle, origin at bottom-left.
        // They are target joint locations, not parent-relative offsets.
        private static readonly Landmark[] Front =
        {
            new Landmark("Root", -1, .50f, .055f, 0f),
            new Landmark("Body", 0, .50f, .405f, 0f),
            new Landmark("Spine", 1, .50f, .535f, 0f),
            new Landmark("Chest", 2, .50f, .635f, 0f),
            new Landmark("Neck", 3, .50f, .715f, 0f),
            new Landmark("Head", 4, .50f, .825f, 0f),
            new Landmark("LeftArm", 3, .365f, .625f, 0f),
            new Landmark("LeftForearm", 6, .325f, .465f, 0f),
            new Landmark("LeftHand", 7, .305f, .365f, 0f),
            new Landmark("RightArm", 3, .635f, .625f, 0f),
            new Landmark("RightForearm", 9, .675f, .465f, 0f),
            new Landmark("RightHand", 10, .695f, .365f, 0f),
            new Landmark("LeftLeg", 1, .445f, .245f, 0f),
            new Landmark("LeftFoot", 12, .425f, .075f, 0f),
            new Landmark("RightLeg", 1, .555f, .245f, 0f),
            new Landmark("RightFoot", 14, .575f, .075f, 0f),
            new Landmark("RightHandSocket", 11, .695f, .365f, 0f),
            new Landmark("LeftHandSocket", 8, .305f, .365f, 0f),
            new Landmark("BackSocket", 3, .50f, .605f, 0f),
            new Landmark("HeadSocket", 5, .50f, .825f, 0f)
        };

        private static readonly string[] RequiredNames =
        {
            "body_male_south", "body_male_west", "body_male_east", "body_male_north"
        };

        [MenuItem(MenuPath)]
        private static void CreateStarterBones()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null) return;

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Selected asset is not a texture importer.", "OK");
                return;
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Sprite Editor data provider is unavailable. Check the 2D Animation package.", "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            ISpriteBoneDataProvider boneProvider = dataProvider.GetDataProvider<ISpriteBoneDataProvider>();
            if (boneProvider == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Unity did not provide Sprite bone data access.", "OK");
                return;
            }

            SpriteRect[] rects = dataProvider.GetSpriteRects();
            SpriteRect[] selectedRects = new SpriteRect[RequiredNames.Length];
            bool hasExistingBones = false;
            for (int i = 0; i < RequiredNames.Length; i++)
            {
                int rectIndex = Array.FindIndex(rects, item => item.name == RequiredNames[i]);
                if (rectIndex < 0)
                {
                    EditorUtility.DisplayDialog("Character Rig", "Missing Sprite slice: " + RequiredNames[i] + ". Run Slice Selected 2x2 Directional Sheet first.", "OK");
                    return;
                }

                selectedRects[i] = rects[rectIndex];
                List<SpriteBone> existing = boneProvider.GetBones(selectedRects[i].spriteID);
                hasExistingBones |= existing != null && existing.Count > 0;
            }

            string confirmation = hasExistingBones
                ? "Existing bones on these four slices will be replaced with the new proportional 20-bone template. This cannot be undone by the generator. Mesh geometry and weights are not generated."
                : "Creates 20 bones on all four directions. Joint landmarks are scaled to each slice's pixel dimensions and measured from the slice origin. The template is proportion-based and still needs visual adjustment. No mesh or skin weights are generated.";

            if (!EditorUtility.DisplayDialog(
                    "Create fitted starter bone hierarchy",
                    confirmation,
                    "Create / Replace Bones",
                    "Cancel"))
                return;

            for (int i = 0; i < selectedRects.Length; i++)
            {
                SpriteRect rect = selectedRects[i];
                Landmark[] landmarks = GetLandmarks(rect.name);
                List<SpriteBone> bones = BuildBones(landmarks, rect);
                boneProvider.SetBones(rect.spriteID, bones);
            }

            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Character Rig",
                "Proportion-based starter bones were added to all four directions. Open Skinning Editor and inspect the joints. If the artwork does not match these landmarks, adjust them before generating geometry and weights.",
                "OK");
        }

        private static Landmark[] GetLandmarks(string spriteName)
        {
            Landmark[] result = (Landmark[])Front.Clone();
            // Profile views have a narrower silhouette and slightly offset near/far limbs.
            if (spriteName == "body_male_west")
            {
                SetX(result, 6, .43f); SetX(result, 7, .40f); SetX(result, 8, .38f);
                SetX(result, 9, .57f); SetX(result, 10, .60f); SetX(result, 11, .62f);
                SetX(result, 12, .47f); SetX(result, 14, .53f);
            }
            else if (spriteName == "body_male_east")
            {
                SetX(result, 6, .57f); SetX(result, 7, .60f); SetX(result, 8, .62f);
                SetX(result, 9, .43f); SetX(result, 10, .40f); SetX(result, 11, .38f);
                SetX(result, 12, .53f); SetX(result, 14, .47f);
            }
            else if (spriteName == "body_male_north")
            {
                // Back view uses the same anatomical landmark layout as the front.
                // The far-side limbs remain slightly tucked inward.
                SetX(result, 6, .39f); SetX(result, 9, .61f);
                SetX(result, 12, .46f); SetX(result, 14, .54f);
            }
            return result;
        }

        private static void SetX(Landmark[] landmarks, int index, float x)
        {
            Landmark item = landmarks[index];
            item.normalized.x = x;
            landmarks[index] = item;
        }

        private static List<SpriteBone> BuildBones(Landmark[] landmarks, SpriteRect rect)
        {
            Vector2 size = rect.rect.size;
            Vector2[] targetPixels = new Vector2[landmarks.Length];

            for (int i = 0; i < landmarks.Length; i++)
            {
                targetPixels[i] = Vector2.Scale(landmarks[i].normalized, size);
                targetPixels[i] += CharacterBoneOffsetSettings.GetOffset(i);
            }

            var bones = new List<SpriteBone>(landmarks.Length);
            for (int i = 0; i < landmarks.Length; i++)
            {
                Landmark landmark = landmarks[i];
                Vector2 parentPosition = landmark.parent < 0
                    ? Vector2.zero
                    : targetPixels[landmark.parent];

                Vector2 localPosition = targetPixels[i] - parentPosition;
                bones.Add(new SpriteBone
                {
                    name = landmark.name,
                    parentId = landmark.parent,
                    position = localPosition,
                    rotation = Quaternion.identity,
                    length = landmark.length
                });
            }

            return bones;
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is Texture2D;
        }
    }

    /// <summary>
    /// Pixel-space calibration offsets for anatomical bone groups.
    /// Root is intentionally fixed; offsets move target joints before parent-local conversion.
    /// </summary>
    internal static class CharacterBoneOffsetSettings
    {
        private const string Prefix = "MyProject.CharacterRig.Offset.";
        private static readonly Vector2 Zero = Vector2.zero;

        public static Vector2 GetOffset(int boneIndex)
        {
            if ((boneIndex >= 1 && boneIndex <= 5) || boneIndex == 18 || boneIndex == 19)
                return Read("Torso");
            if ((boneIndex >= 6 && boneIndex <= 11) || boneIndex == 16 || boneIndex == 17)
                return Read("Arms");
            if (boneIndex >= 12 && boneIndex <= 15)
                return Read("Legs");
            return Zero;
        }

        public static Vector2 Read(string group)
        {
            return new Vector2(
                EditorPrefs.GetFloat(Prefix + group + ".X", 0f),
                EditorPrefs.GetFloat(Prefix + group + ".Y", 0f));
        }

        public static void Write(string group, Vector2 value)
        {
            EditorPrefs.SetFloat(Prefix + group + ".X", value.x);
            EditorPrefs.SetFloat(Prefix + group + ".Y", value.y);
        }

        public static void Reset()
        {
            foreach (string group in new[] { "Torso", "Arms", "Legs" })
                Write(group, Zero);
        }
    }

    /// <summary>Small editor window for calibrating groups without editing source code.</summary>
    internal sealed class CharacterBoneOffsetWindow : EditorWindow
    {
        private Vector2 torso;
        private Vector2 arms;
        private Vector2 legs;

        [MenuItem("My Project/Characters/Configure Starter Bone Offsets")]
        private static void Open()
        {
            GetWindow<CharacterBoneOffsetWindow>("Bone Offsets");
        }

        private void OnEnable()
        {
            torso = CharacterBoneOffsetSettings.Read("Torso");
            arms = CharacterBoneOffsetSettings.Read("Arms");
            legs = CharacterBoneOffsetSettings.Read("Legs");
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Offsets are in sprite pixels and are applied to target joint positions before parent-local conversion. Root never moves. Positive X = right; positive Y = up. Values start at zero so no unverified correction is applied.",
                MessageType.Info);

            DrawGroup("Torso (Body, Spine, Chest, Neck, Head, sockets)", ref torso);
            DrawGroup("Arms (upper arms, forearms, hands)", ref arms);
            DrawGroup("Legs (thighs and feet)", ref legs);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save Offsets"))
                {
                    CharacterBoneOffsetSettings.Write("Torso", torso);
                    CharacterBoneOffsetSettings.Write("Arms", arms);
                    CharacterBoneOffsetSettings.Write("Legs", legs);
                    EditorUtility.DisplayDialog("Character Rig", "Bone offsets saved. Regenerate the starter bones to apply them.", "OK");
                }

                if (GUILayout.Button("Reset"))
                {
                    torso = arms = legs = Vector2.zero;
                    CharacterBoneOffsetSettings.Reset();
                }
            }

            EditorGUILayout.HelpBox(
                "After changing offsets, select the source 2x2 texture and run Create Starter Bones For Directional Sheet. Confirm replacement. Offsets are shared by all four directions.",
                MessageType.Warning);
        }

        private static void DrawGroup(string label, ref Vector2 value)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            value.x = EditorGUILayout.FloatField("Horizontal X (px)", value.x);
            value.y = EditorGUILayout.FloatField("Vertical Y (px)", value.y);
            EditorGUILayout.Space(4f);
        }
    }

}
#endif
