// Sombra leve embaixo das peças comuns do tabuleiro, um pouco para baixo. A versão antiga pesava no celular: procurava
// todas as peças da cena duas vezes por segundo e usava uma textura por sombra. Esta lê as peças direto das casas do
// tabuleiro e todas as sombras dividem uma textura só (o motor desenha juntas), sem criar nada durante a partida.
// As sombras não são filhas das peças: o jogo clona, pinta e liga tudo o que está dentro da peça.
// Cada sombra usa a mesma máscara da peça (some acima do tabuleiro e nos portais) e fica sempre atrás de TODAS as peças:
// a peça em movimento sobe uma ordem, e a sombra dela não pode subir junto, senão escurece as vizinhas.
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    [DefaultExecutionOrder(500)]
    public sealed class PieceShadowBoard : MonoBehaviour
    {
        const int Cell = 128, Columns = 4, Rows = 4;      // atlas de 512 x 512: cabem 16 artes de peça
        /// Ordem mais alta da sombra: a da peça parada e da pedra escura do chão (2). Entre elas quem decide é a distância.
        const int TopOrder = 2;

        readonly Dictionary<Sprite, Sprite> shadows = new Dictionary<Sprite, Sprite>();
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        Texture2D atlas;
        int used, shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var holder = new GameObject("Sombra das peças") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            holder.AddComponent<PieceShadowBoard>();
        }

        void Awake()
        {
            atlas = new Texture2D(Cell * Columns, Cell * Rows, TextureFormat.RGBA32, false)
                { name = "Sombras das peças", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            atlas.SetPixels32(new Color32[atlas.width * atlas.height]);
            atlas.Apply(false, false);
        }

        void OnDestroy()
        {
            foreach (var sprite in shadows.Values) if (sprite != null) Destroy(sprite);
            if (atlas != null) Destroy(atlas);
        }

        // A sombra da arte, copiada para o atlas na primeira vez que a peça aparece.
        Sprite ShadowOf(Sprite art)
        {
            if (shadows.TryGetValue(art, out var made)) return made;
            var index = shadows.Count;
            var source = index < Columns * Rows ? PieceShadow.ShadowOf(art) : null;
            if (source == null || source.texture.width > Cell || source.texture.height > Cell) { shadows[art] = null; return null; }
            int w = source.texture.width, h = source.texture.height, x = index % Columns * Cell, y = index / Columns * Cell;
            atlas.SetPixels32(x, y, w, h, source.texture.GetPixels32());
            atlas.Apply(false, false);
            made = Sprite.Create(atlas, new Rect(x, y, w, h), new Vector2(source.pivot.x / w, source.pivot.y / h), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            made.name = source.name; made.hideFlags = HideFlags.HideAndDontSave;
            shadows[art] = made;
            return made;
        }

        void LateUpdate()
        {
            used = 0;
            var game = LevelManager.THIS;
            var field = game != null ? game.field : null;
            if (field != null && field.squaresArray != null && field.gameObject.activeInHierarchy && PieceShadow.Opacity > 0f)
                foreach (var square in field.squaresArray)
                {
                    var item = square != null ? square.Item : null;
                    if (item == null || item.currentType != ItemsTypes.NONE || !item.isActiveAndEnabled) continue;
                    Draw(item.GetSpriteRenderer());
                }
            for (var i = used; i < shown; i++) if (pool[i] != null) pool[i].enabled = false;
            shown = used;
        }

        void Draw(SpriteRenderer main)
        {
            if (main == null || !main.enabled || !main.gameObject.activeInHierarchy || main.sprite == null || main.color.a <= 0.01f) return;
            var art = ShadowOf(main.sprite);
            if (art == null) return;
            if (used == pool.Count)
            {
                var child = new GameObject("Sombra");
                child.transform.SetParent(transform, false);
                pool.Add(child.AddComponent<SpriteRenderer>());
            }
            var shadow = pool[used++];
            shadow.enabled = true;
            shadow.gameObject.layer = main.gameObject.layer;
            shadow.sprite = art;
            shadow.sortingLayerID = main.sortingLayerID;
            shadow.sortingOrder = Mathf.Min(main.sortingOrder, TopOrder);
            shadow.maskInteraction = main.maskInteraction;
            shadow.color = new Color(0f, 0f, 0f, PieceShadow.Opacity * main.color.a);
            var body = main.transform;
            var height = main.sprite.bounds.size.y;
            var at = body.TransformPoint(new Vector3(PieceShadow.Offset.x * height, PieceShadow.Offset.y * height, 0f));
            at.z = body.position.z + 0.1f;      // atrás de todas as peças e na frente do chão
            shadow.transform.SetPositionAndRotation(at, body.rotation);
            shadow.transform.localScale = body.lossyScale * PieceShadow.Scale;
        }
    }
}
