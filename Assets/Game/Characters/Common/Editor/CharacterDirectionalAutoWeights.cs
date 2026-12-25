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
    /// Creates provisional four-influence weights for the existing canonical directional
    /// sprite meshes. Existing non-zero weights are never overwritten.
    /// </summary>
    public static class CharacterDirectionalAutoWeights
    {
        private static readonly string[] RequiredNames =
        {
            "body_male_south",
            "body_male_west",
            "body_male_east",
            "body_male_north"
        };

        private static readonly string[] CanonicalBoneNames =
        {
            "Root", "Body", "Spine", "Chest", "Neck", "Head",
            "LeftArm", "LeftForearm", "LeftHand",
            "RightArm", "RightForearm", "RightHand",
            "LeftLeg", "LeftFoot", "RightLeg", "RightFoot",
            "RightHandSocket", "LeftHandSocket", "BackSocket", "HeadSocket"
        };

        private static readonly int[] CanonicalParents =
        {
            -1, 0, 1, 2, 3, 4,
            3, 6, 7,
            3, 9, 10,
            1, 12, 1, 14,
            11, 8, 3, 5
        };

        private sealed class BoneSegment
        {
            public int Index;
            public Vector2 Start;
            public Vector2 End;
            public float Sigma;
        }

        [MenuItem("My Project/Characters/Generate Provisional Weights For Male Directions")]
        private static void Generate()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Character Weights",
                    "Select the male 2x2 directional sheet texture in the Project window.", "OK");
                return;
            }

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Character Weights", "Selected asset is not a texture importer.", "OK");
                return;
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                EditorUtility.DisplayDialog("Character Weights",
                    "Sprite Editor data provider is unavailable. Check the 2D Animation package.", "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            ISpriteBoneDataProvider boneProvider = dataProvider.GetDataProvider<ISpriteBoneDataProvider>();
            ISpriteMeshDataProvider meshProvider = dataProvider.GetDataProvider<ISpriteMeshDataProvider>();
            if (boneProvider == null || meshProvider == null)
            {
                EditorUtility.DisplayDialog("Character Weights",
                    "Unity did not provide Sprite bone and mesh data access.", "OK");
                return;
            }

            SpriteRect[] rects = dataProvider.GetSpriteRects();

            // Sprite assets created by scripted/custom slicing can retain IDs that differ
            // from the SpriteRect IDs stored by the importer. SpriteMeshDataTransfer.Apply
            // resolves mesh data through those IDs and can throw when the IDs do not match.
            // Synchronize the imported Sprite sub-assets by name before changing mesh data.
            UnityEngine.Object[] importedAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            var importedSprites = new Dictionary<string, Sprite>();
            for (int assetIndex = 0; assetIndex < importedAssets.Length; assetIndex++)
            {
                Sprite importedSprite = importedAssets[assetIndex] as Sprite;
                if (importedSprite != null)
                    importedSprites[importedSprite.name] = importedSprite;
            }

            for (int rectIndex = 0; rectIndex < rects.Length; rectIndex++)
            {
                SpriteRect rect = rects[rectIndex];
                Sprite importedSprite;
                if (!importedSprites.TryGetValue(rect.name, out importedSprite))
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        "Could not find the imported Sprite sub-asset for '" + rect.name +
                        "'. No changes were made.", "OK");
                    return;
                }

                importedSprite.SetSpriteID(rect.spriteID);
                if (importedSprite.GetSpriteID().ToString() != rect.spriteID.ToString())
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        "Could not synchronize the Sprite ID for '" + rect.name +
                        "'. No changes were made.", "OK");
                    return;
                }
            }

            var targets = new SpriteRect[RequiredNames.Length];
            var verticesByDirection = new Vertex2DMetaData[RequiredNames.Length][];
            var segmentsByDirection = new List<BoneSegment>[RequiredNames.Length];

            for (int i = 0; i < RequiredNames.Length; i++)
            {
                int rectIndex = Array.FindIndex(rects, item => item.name == RequiredNames[i]);
                if (rectIndex < 0)
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        "Missing slice: " + RequiredNames[i] + ". No changes were made.", "OK");
                    return;
                }

                targets[i] = rects[rectIndex];
                List<SpriteBone> bones = boneProvider.GetBones(targets[i].spriteID);
                string validationError;
                if (!ValidateCanonicalBones(bones, out validationError))
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        RequiredNames[i] + ": " + validationError + "\nNo changes were made.", "OK");
                    return;
                }

                verticesByDirection[i] = meshProvider.GetVertices(targets[i].spriteID);
                int[] indices = meshProvider.GetIndices(targets[i].spriteID);
                if (verticesByDirection[i] == null || verticesByDirection[i].Length == 0 ||
                    indices == null || indices.Length < 3)
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        RequiredNames[i] + " has no usable mesh geometry. No changes were made.", "OK");
                    return;
                }

                if (HasExistingWeights(verticesByDirection[i]))
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        RequiredNames[i] + " already contains non-zero weights. To protect manual work, " +
                        "the generator will not overwrite this sheet. No changes were made.", "OK");
                    return;
                }

                segmentsByDirection[i] = BuildSegments(bones);
                if (segmentsByDirection[i].Count < 4)
                {
                    EditorUtility.DisplayDialog("Character Weights",
                        RequiredNames[i] + " has too few usable bone segments. No changes were made.", "OK");
                    return;
                }
            }

            if (!EditorUtility.DisplayDialog(
                    "Generate provisional skin weights",
                    "This will assign up to four normalized bone influences to every existing mesh vertex " +
                    "on all four male directions. Existing bones and mesh geometry are preserved. " +
                    "The result is a distance-based starting point and must be inspected in Skinning Editor " +
                    "before production use. The operation is allowed only because all current weights are zero.",
                    "Generate Weights",
                    "Cancel"))
                return;

            int totalVertices = 0;
            try
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Character Weights",
                        "Weighting " + RequiredNames[i], (float)i / targets.Length);

                    Vertex2DMetaData[] vertices = verticesByDirection[i];
                    for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                    {
                        Vertex2DMetaData vertex = vertices[vertexIndex];
                        vertex.boneWeight = CalculateWeight(vertex.position, segmentsByDirection[i]);
                        vertices[vertexIndex] = vertex;
                    }

                    meshProvider.SetVertices(targets[i].spriteID, vertices);
                    totalVertices += vertices.Length;
                }

                dataProvider.Apply();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                AssetDatabase.SaveAssets();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, texture);
                EditorUtility.DisplayDialog("Character Weights",
                    "Weight generation stopped because Unity reported an error. Check the Console.", "OK");
                return;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorUtility.DisplayDialog("Character Weights",
                "Provisional weights assigned.\nDirections: 4\nVertices: " + totalVertices +
                "\n\nNext: open Sprite Editor > Skinning Editor, inspect the Weight view, " +
                "test the Preview Pose on elbows, knees, shoulders and hips, then run the Sprite Skin audits.",
                "OK");
        }

        private static bool ValidateCanonicalBones(List<SpriteBone> bones, out string error)
        {
            if (bones == null || bones.Count != CanonicalBoneNames.Length)
            {
                error = "Expected exactly 20 canonical bones.";
                return false;
            }

            for (int i = 0; i < bones.Count; i++)
            {
                if (bones[i].name != CanonicalBoneNames[i] || bones[i].parentId != CanonicalParents[i])
                {
                    error = "Bone " + i + " must be " + CanonicalBoneNames[i] +
                            " with parent index " + CanonicalParents[i] + ".";
                    return false;
                }
            }

            error = null;
            return true;
        }

        private static bool HasExistingWeights(Vertex2DMetaData[] vertices)
        {
            for (int i = 0; i < vertices.Length; i++)
            {
                BoneWeight weight = vertices[i].boneWeight;
                if (weight.weight0 > 0.0001f || weight.weight1 > 0.0001f ||
                    weight.weight2 > 0.0001f || weight.weight3 > 0.0001f)
                    return true;
            }

            return false;
        }

        private static List<BoneSegment> BuildSegments(List<SpriteBone> bones)
        {
            var worldPositions = new Vector2[bones.Count];
            var segments = new List<BoneSegment>(bones.Count);

            for (int i = 0; i < bones.Count; i++)
            {
                SpriteBone bone = bones[i];
                worldPositions[i] = bone.parentId < 0
                    ? (Vector2)bone.position
                    : worldPositions[bone.parentId] + (Vector2)bone.position;

                if (bone.parentId < 0 || IsSocket(bone.name))
                    continue;

                Vector2 start = worldPositions[bone.parentId];
                Vector2 end = worldPositions[i];
                float length = Vector2.Distance(start, end);
                if (length < 0.01f)
                    continue;

                segments.Add(new BoneSegment
                {
                    Index = i,
                    Start = start,
                    End = end,
                    Sigma = Mathf.Max(18f, length * 0.58f)
                });
            }

            return segments;
        }

        private static bool IsSocket(string name)
        {
            return name.EndsWith("Socket", StringComparison.Ordinal);
        }

        private static BoneWeight CalculateWeight(Vector2 point, List<BoneSegment> segments)
        {
            int[] bestIndices = { 0, 0, 0, 0 };
            float[] bestScores = { -1f, -1f, -1f, -1f };

            for (int i = 0; i < segments.Count; i++)
            {
                BoneSegment segment = segments[i];
                Vector2 delta = segment.End - segment.Start;
                float lengthSquared = delta.sqrMagnitude;
                float t = lengthSquared > 0.0001f
                    ? Mathf.Clamp01(Vector2.Dot(point - segment.Start, delta) / lengthSquared)
                    : 0f;
                float distance = Vector2.Distance(point, segment.Start + delta * t);
                float normalizedDistance = distance / segment.Sigma;
                float score = Mathf.Exp(-0.5f * normalizedDistance * normalizedDistance);

                for (int slot = 0; slot < bestScores.Length; slot++)
                {
                    if (score <= bestScores[slot])
                        continue;

                    for (int shift = bestScores.Length - 1; shift > slot; shift--)
                    {
                        bestScores[shift] = bestScores[shift - 1];
                        bestIndices[shift] = bestIndices[shift - 1];
                    }

                    bestScores[slot] = score;
                    bestIndices[slot] = segment.Index;
                    break;
                }
            }

            float sum = 0f;
            for (int i = 0; i < bestScores.Length; i++)
                sum += Mathf.Max(0f, bestScores[i]);

            if (sum <= 0.000001f)
            {
                return new BoneWeight
                {
                    boneIndex0 = segments[0].Index,
                    weight0 = 1f
                };
            }

            return new BoneWeight
            {
                boneIndex0 = bestIndices[0],
                boneIndex1 = bestIndices[1],
                boneIndex2 = bestIndices[2],
                boneIndex3 = bestIndices[3],
                weight0 = Mathf.Max(0f, bestScores[0]) / sum,
                weight1 = Mathf.Max(0f, bestScores[1]) / sum,
                weight2 = Mathf.Max(0f, bestScores[2]) / sum,
                weight3 = Mathf.Max(0f, bestScores[3]) / sum
            };
        }

        [MenuItem("My Project/Characters/Generate Provisional Weights For Male Directions", true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is Texture2D;
        }
    }
}
#endif
