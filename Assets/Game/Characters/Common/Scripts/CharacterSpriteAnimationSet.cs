using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject.Characters
{
    public enum CharacterSpriteMotion
    {
        Idle,
        Walk,
        Run,
        Work
    }

    [Serializable]
    public sealed class CharacterSpriteFrameSequence
    {
        public Sprite[] frames = new Sprite[0];
        [Min(0.1f)] public float framesPerSecond = 8f;
        public bool loop = true;
    }

    [Serializable]
    public sealed class CharacterDirectionalAnimation
    {
        public CharacterDirection direction;
        public CharacterSpriteFrameSequence idle = new CharacterSpriteFrameSequence();
        public CharacterSpriteFrameSequence walk = new CharacterSpriteFrameSequence();
        public CharacterSpriteFrameSequence run = new CharacterSpriteFrameSequence();
        public CharacterSpriteFrameSequence work = new CharacterSpriteFrameSequence();

        public CharacterSpriteFrameSequence GetSequence(CharacterSpriteMotion motion)
        {
            switch (motion)
            {
                case CharacterSpriteMotion.Idle: return idle;
                case CharacterSpriteMotion.Walk: return walk;
                case CharacterSpriteMotion.Run: return run;
                case CharacterSpriteMotion.Work: return work;
                default: return idle;
            }
        }
    }

    /// <summary>Frame-based animation data. Each direction owns independent frame sequences.</summary>
    [CreateAssetMenu(menuName = "My Project/Characters/Sprite Animation Set", fileName = "CharacterSpriteAnimationSet")]
    public sealed class CharacterSpriteAnimationSet : ScriptableObject
    {
        [SerializeField] private List<CharacterDirectionalAnimation> directions =
            new List<CharacterDirectionalAnimation>
            {
                new CharacterDirectionalAnimation { direction = CharacterDirection.South },
                new CharacterDirectionalAnimation { direction = CharacterDirection.West },
                new CharacterDirectionalAnimation { direction = CharacterDirection.East },
                new CharacterDirectionalAnimation { direction = CharacterDirection.North }
            };

        public CharacterSpriteFrameSequence GetSequence(CharacterDirection direction, CharacterSpriteMotion motion)
        {
            for (int i = 0; i < directions.Count; i++)
            {
                CharacterDirectionalAnimation entry = directions[i];
                if (entry != null && entry.direction == direction)
                    return entry.GetSequence(motion);
            }

            return null;
        }
    }
}