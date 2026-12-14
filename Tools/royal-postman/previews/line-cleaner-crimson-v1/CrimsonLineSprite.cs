using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Preview
{
    // Independent preview renderer. Use on a fresh, unrotated sprite.
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class CrimsonLineSprite : MonoBehaviour
    {
        public enum Center { Nucleo, Liquido }
        public enum Direction { Horizontal, Vertical }
        public Center center = Center.Nucleo;
        public Direction direction;
        [Range(0f, 2f)] public float speed = 1f;

        const int Columns = 8, Count = 64;
        const float FramesPerSecond = 30f;
        const float CanvasUnits = 1.84f;
        sealed class Sheet
        {
            public readonly Sprite[] frames = new Sprite[Count];
            public int users;
        }

        static readonly Dictionary<int, Sheet> cache = new Dictionary<int, Sheet>();
        SpriteRenderer view;
        Sprite original;
        Sheet sheet;
        int current = -1;
        float position;

        void OnEnable()
        {
            view = GetComponent<SpriteRenderer>();
            original = view.sprite;
            position = 0;
            Draw();
        }

        void Update()
        {
            position = Mathf.Repeat(position + Time.deltaTime * FramesPerSecond * speed, Count);
            Draw();
        }

        void Draw()
        {
            int key = (int)center * 2 + (int)direction;
            if (key != current)
            {
                Release();
                string type = center == Center.Nucleo ? "nucleo" : "liquido";
                string axis = direction == Direction.Vertical ? "V" : "H";
                string path = "CrimsonLine/atlas-" + type + "-" + axis;
                if (!cache.TryGetValue(key, out sheet))
                {
                    Texture2D texture = Resources.Load<Texture2D>(path);
                    if (texture == null || texture.width != texture.height || texture.width % Columns != 0)
                    {
                        Debug.LogError("Invalid or missing Crimson atlas in Resources/" + path, this);
                        enabled = false;
                        return;
                    }
                    sheet = new Sheet();
                    int side = texture.width / Columns;
                    for (int i = 0; i < Count; i++)
                    {
                        var rect = new Rect((i % Columns) * side, (Columns - 1 - i / Columns) * side, side, side);
                        var sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f),
                            side / CanvasUnits, 0, SpriteMeshType.FullRect);
                        sprite.name = path + "-" + i;
                        sprite.hideFlags = HideFlags.DontSave;
                        sheet.frames[i] = sprite;
                    }
                    cache.Add(key, sheet);
                }
                current = key;
                sheet.users++;
            }
            view.sprite = sheet.frames[(int)position];
        }

        void Release()
        {
            if (sheet == null) return;
            if (view && System.Array.IndexOf(sheet.frames, view.sprite) >= 0)
                view.sprite = original;
            if (--sheet.users == 0)
            {
                cache.Remove(current);
                foreach (var frame in sheet.frames) Destroy(frame);
            }
            sheet = null;
            current = -1;
        }

        void OnDisable()
        {
            Release();
        }
    }
}
