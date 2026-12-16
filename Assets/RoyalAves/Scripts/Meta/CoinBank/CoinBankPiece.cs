// Marca dos prefabs do Coin Bank (modal, ícone e baú pequeno): guarda a versão da montagem do CoinBankBuilder,
// que remonta o prefab sozinho quando ela fica velha.
using UnityEngine;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    public sealed class CoinBankPiece : MonoBehaviour
    {
        [SerializeField, HideInInspector] int builderVersion;
        public int BuilderVersion => builderVersion;
    }
}
