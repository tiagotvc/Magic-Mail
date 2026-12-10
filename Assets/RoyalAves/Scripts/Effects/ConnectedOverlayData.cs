// Aparência de uma cobertura conectada (ver ConnectedOverlay.cs). Um asset por tipo de cobertura: musgo hoje,
// e qualquer outro obstáculo que precise parecer uma massa só no futuro.
using UnityEngine;

namespace RoyalAves.Effects
{
    [CreateAssetMenu(fileName = "ConnectedOverlayData", menuName = "Royal Aves/Cobertura conectada (aparência)")]
    public class ConnectedOverlayData : ScriptableObject
    {
        [Header("Interior")]
        [Tooltip("Textura do interior, sem recorte. Ela segue a posição no tabuleiro e repete espelhada.")]
        public Texture2D texture;
        public Color tint = Color.white;
        [Tooltip("Quantas casas a textura cobre antes de repetir. Maior = desenho maior.")]
        [Min(0.1f)] public float cellsPerTile = 2f;

        [Header("Contorno (medidas em casas: 0,1 = um décimo da casa)")]
        [Tooltip("Quanto a borda de fora recua da linha da casa.")]
        [Range(0f, 0.2f)] public float inset = 0.03f;
        [Tooltip("Raio dos cantos de fora.")]
        [Range(0.01f, 0.5f)] public float cornerRadius = 0.24f;
        [Tooltip("Ondulação da borda de fora. 0 = borda reta.")]
        [Range(0f, 0.1f)] public float wobble = 0.025f;
        [Tooltip("Quantas ondas por casa.")]
        [Min(0.1f)] public float wobbleScale = 3f;
        [Tooltip("Cor que multiplica a beirada, para dar volume. Branco = sem efeito.")]
        public Color rimColor = new Color(0.62f, 0.78f, 0.5f, 1f);
        [Tooltip("Largura da beirada mais escura.")]
        [Range(0f, 0.4f)] public float rimWidth = 0.14f;

        [Header("Ordem de desenho")]
        public string sortingLayer = "Default";
        [Tooltip("Tem que ficar acima das peças e dos outros blocos da casa.")]
        public int sortingOrder = 8;

        [Header("Ao nascer uma casa (crescimento)")]
        [Tooltip("Segundos para a casa nova aparecer.")]
        [Min(0.01f)] public float growSeconds = 0.3f;

        [Header("Ao remover uma casa")]
        [Tooltip("Segundos para a casa removida sumir.")]
        [Min(0.01f)] public float dissolveSeconds = 0.22f;
        [Tooltip("Pedaços que voam. Vazio = sem pedaços.")]
        public Sprite[] debris;
        [Min(0)] public int debrisMin = 5;
        [Min(0)] public int debrisMax = 8;
        [Tooltip("Segundos que cada pedaço dura.")]
        [Min(0.05f)] public float debrisSeconds = 0.35f;
        [Tooltip("Largura de um pedaço, em casas.")]
        [Min(0.01f)] public float debrisSize = 0.34f;
    }
}
