using System;
using UnityEngine;
using UnityEngine.UI;

namespace ClassroomQuiz.UI
{
    /// <summary>
    /// Shared lookup and UI binding helper for ClassroomQuiz character sprites (2 boys, 2 girls)
    /// and matching avatar sprites (Teacher/Host and Students A, B, C, D).
    /// </summary>
    public static class ClassroomQuizAvatarCatalog
    {
        private const string SpriteFolder = "ClassroomQuiz/Sprites";
        public const string TeacherSpriteName = "TeacherAvatar";

        public static string NormalizeStudentKey(string avatarKey)
        {
            var key = (avatarKey ?? string.Empty).Trim().ToUpperInvariant();
            return key switch
            {
                "A" or "B" or "C" or "D" => key,
                _ => "A"
            };
        }

        public static string DisplayNameForKey(string avatarKey)
        {
            return NormalizeStudentKey(avatarKey) switch
            {
                "A" => "Minh • Nam 1 (A)",
                "B" => "Lan • Nữ 1 (B)",
                "C" => "Khang • Nam 2 (C)",
                "D" => "Vy • Nữ 2 (D)",
                _ => "Minh • Nam 1 (A)"
            };
        }

        public static string ShortLabelForKey(string avatarKey)
        {
            return NormalizeStudentKey(avatarKey) switch
            {
                "A" => "Nam 1 (A)",
                "B" => "Nữ 1 (B)",
                "C" => "Nam 2 (C)",
                "D" => "Nữ 2 (D)",
                _ => "Nam 1 (A)"
            };
        }

        public static string StudentSpriteName(string avatarKey)
        {
            return $"StudentAvatar{NormalizeStudentKey(avatarKey)}";
        }

        public static string StudentCharacterSpriteName(string avatarKey)
        {
            return $"StudentChar{NormalizeStudentKey(avatarKey)}";
        }

        public static Sprite GetTeacherSprite()
        {
            return Resources.Load<Sprite>($"{SpriteFolder}/{TeacherSpriteName}");
        }

        public static Sprite GetStudentSprite(string avatarKey)
        {
            var name = StudentSpriteName(avatarKey);
            return Resources.Load<Sprite>($"{SpriteFolder}/{name}")
                   ?? Resources.Load<Sprite>($"{SpriteFolder}/StudentAvatar");
        }

        public static Sprite GetStudentCharacterSprite(string avatarKey)
        {
            var name = StudentCharacterSpriteName(avatarKey);
            return Resources.Load<Sprite>($"{SpriteFolder}/{name}")
                   ?? GetStudentSprite(avatarKey);
        }

        public static Sprite GetSprite(string role, string avatarKey)
        {
            return string.Equals(role, "Teacher", StringComparison.OrdinalIgnoreCase)
                ? GetTeacherSprite()
                : GetStudentSprite(avatarKey);
        }

        /// <summary>
        /// Ensures an overlay child Image exists on the given parent transform and binds the sprite cleanly.
        /// </summary>
        public static Image EnsureChildImage(Transform parent, string objectName, Vector2 size, Vector2 position)
        {
            if (parent == null) return null;
            var existing = parent.Find(objectName);
            RectTransform rect;
            Image image;
            if (existing != null)
            {
                rect = existing.GetComponent<RectTransform>();
                image = existing.GetComponent<Image>();
                if (image == null) image = existing.gameObject.AddComponent<Image>();
            }
            else
            {
                rect = RuntimeUiFactory.Rect(parent, objectName, size, position);
                image = rect.gameObject.AddComponent<Image>();
            }

            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = size;
                rect.anchoredPosition = position;
            }
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
