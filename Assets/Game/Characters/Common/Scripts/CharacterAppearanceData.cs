using System;
using UnityEngine;

namespace MyProject.Characters
{
    public enum CharacterBodyType { Male, Female }
    public enum CharacterDirection { South, West, East, North }
    public enum CharacterAppearanceSlot
    {
        Body, Face, Eyes, Eyebrows, Nose, Mouth, Hair, Beard,
        Shirt, Jacket, Pants, Dress, Shoes, Hat, Glasses, Accessory,
        SkinColor, EyeColor, HairColor, BeardColor, Tool
    }

    /// <summary>Persistent, language-independent description of a character's appearance.</summary>
    [Serializable]
    public sealed class CharacterAppearanceData
    {
        public int version = 1;
        public CharacterBodyType bodyType = CharacterBodyType.Male;
        public string skinId = "skin_default";
        public string faceId = "face_default";
        public string eyesId = "eyes_default";
        public string eyeColorId = "eyes_brown";
        public string eyebrowsId = "eyebrows_default";
        public string noseId = "nose_default";
        public string mouthId = "mouth_default";
        public string hairId = "hair_default";
        public string hairColorId = "hair_brown";
        public string beardId = "beard_none";
        public string beardColorId = "hair_brown";
        public string shirtId = "shirt_default";
        public string jacketId = "jacket_none";
        public string pantsId = "pants_default";
        public string dressId = "dress_none";
        public string shoesId = "shoes_default";
        public string hatId = "hat_none";
        public string glassesId = "glasses_none";
        public string accessoryId = "accessory_none";\n        public string toolId = "tool_none";

        public CharacterAppearanceData Clone()
        {
            return JsonUtility.FromJson<CharacterAppearanceData>(JsonUtility.ToJson(this));
        }

        public string GetId(CharacterAppearanceSlot slot)
        {
            switch (slot)
            {
                case CharacterAppearanceSlot.Body: return bodyType.ToString().ToLowerInvariant();
                case CharacterAppearanceSlot.SkinColor: return skinId;
                case CharacterAppearanceSlot.Face: return faceId;
                case CharacterAppearanceSlot.Eyes: return eyesId;
                case CharacterAppearanceSlot.EyeColor: return eyeColorId;
                case CharacterAppearanceSlot.Eyebrows: return eyebrowsId;
                case CharacterAppearanceSlot.Nose: return noseId;
                case CharacterAppearanceSlot.Mouth: return mouthId;
                case CharacterAppearanceSlot.Hair: return hairId;
                case CharacterAppearanceSlot.HairColor: return hairColorId;
                case CharacterAppearanceSlot.Beard: return beardId;
                case CharacterAppearanceSlot.BeardColor: return beardColorId;
                case CharacterAppearanceSlot.Shirt: return shirtId;
                case CharacterAppearanceSlot.Jacket: return jacketId;
                case CharacterAppearanceSlot.Pants: return pantsId;
                case CharacterAppearanceSlot.Dress: return dressId;
                case CharacterAppearanceSlot.Shoes: return shoesId;
                case CharacterAppearanceSlot.Hat: return hatId;
                case CharacterAppearanceSlot.Glasses: return glassesId;
                case CharacterAppearanceSlot.Accessory: return accessoryId;\n                case CharacterAppearanceSlot.Tool: return toolId;
                default: return string.Empty;
            }
        }

        public void SetId(CharacterAppearanceSlot slot, string id)
        {
            id = string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim();
            switch (slot)
            {
                case CharacterAppearanceSlot.SkinColor: skinId = id; break;
                case CharacterAppearanceSlot.Face: faceId = id; break;
                case CharacterAppearanceSlot.Eyes: eyesId = id; break;
                case CharacterAppearanceSlot.EyeColor: eyeColorId = id; break;
                case CharacterAppearanceSlot.Eyebrows: eyebrowsId = id; break;
                case CharacterAppearanceSlot.Nose: noseId = id; break;
                case CharacterAppearanceSlot.Mouth: mouthId = id; break;
                case CharacterAppearanceSlot.Hair: hairId = id; break;
                case CharacterAppearanceSlot.HairColor: hairColorId = id; break;
                case CharacterAppearanceSlot.Beard: beardId = id; break;
                case CharacterAppearanceSlot.BeardColor: beardColorId = id; break;
                case CharacterAppearanceSlot.Shirt: shirtId = id; break;
                case CharacterAppearanceSlot.Jacket: jacketId = id; break;
                case CharacterAppearanceSlot.Pants: pantsId = id; break;
                case CharacterAppearanceSlot.Dress: dressId = id; break;
                case CharacterAppearanceSlot.Shoes: shoesId = id; break;
                case CharacterAppearanceSlot.Hat: hatId = id; break;
                case CharacterAppearanceSlot.Glasses: glassesId = id; break;
                case CharacterAppearanceSlot.Accessory: accessoryId = id; break;\n                case CharacterAppearanceSlot.Tool: toolId = id; break;
            }
        }
    }
}
