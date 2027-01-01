// Desenho da laje na casa: só a pedra, cheia, do tamanho da casa. Sem rejunte entre elas (pedido do usuário).
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class StoneFloorVisual : MonoBehaviour
    {
        SpriteRenderer source, slab;
        Transform root;
        Square cell;

        public void Setup(SpriteRenderer renderer, Square boardCell, int remainingLayers, int level)
        {
            source = renderer; cell = boardCell;
            var art = StoneFloorArt.Instance;
            // a raiz desfaz o encaixe da grama: 1 unidade = 1 casa, com o meio na casa
            root = new GameObject("StoneFloor").transform;
            root.SetParent(transform, false);
            Vector3 own = transform.localScale, outer = cell.transform.localScale, at = transform.localPosition;
            float x = Mathf.Approximately(own.x, 0f) ? 1f : own.x, y = Mathf.Approximately(own.y, 0f) ? 1f : own.y;
            root.localPosition = new Vector3(-at.x / x, -at.y / y, 0f);
            root.localScale = new Vector3(cell.field.squareWidth / (outer.x * x), cell.field.squareHeight / (outer.y * y), 1f);
            slab = Part("Slab", -0.02f);
            slab.sprite = (remainingLayers >= 2 ? art.dark : art.light)[StoneFloorArt.Variant(level, cell.col, cell.row)];
            var size = slab.sprite.bounds.size;
            slab.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        }

        SpriteRenderer Part(string name, float z)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.gameObject.layer = gameObject.layer;
            part.transform.SetParent(root, false);
            part.transform.localPosition = new Vector3(0f, 0f, z);
            part.sharedMaterial = source.sharedMaterial;
            return part;
        }

        public void Show(bool visible)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            slab.sortingLayerID = source.sortingLayerID;
            slab.sortingOrder = source.sortingOrder;
            slab.color = source.color;
        }
    }
}
