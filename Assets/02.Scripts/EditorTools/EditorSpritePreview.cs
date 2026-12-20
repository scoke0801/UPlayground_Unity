using UnityEngine;

namespace UPlayGround.EditorTools
{
    /// <summary>아이템 아이콘이 시트의 일부일 때도 선택한 영역과 원래 비율을 지킨다.</summary>
    public static class EditorSpritePreview
    {
        public static void Draw(Rect bounds, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            var texture = sprite.texture;
            Rect source = sprite.rect;
            float scale = Mathf.Min(bounds.width / source.width, bounds.height / source.height);
            var size = source.size * scale;
            var target = new Rect(bounds.center - size * .5f, size);
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(target, texture, uv, true);
        }
    }
}
