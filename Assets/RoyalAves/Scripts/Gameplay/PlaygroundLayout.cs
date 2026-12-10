// Playground (Royal Aves > Playground): o tabuleiro montado à mão na janela do playground. É jogado na cena de jogo de
// verdade, pelo mesmo caminho de carregamento das fases (LoadingManager.LoadForPlay), então tudo renderiza igual ao jogo.
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public sealed class PlaygroundLayout : ScriptableObject
    {
        [Tooltip("Fase da campanha de onde vieram as configurações (cores, metas de estrela, fundo).")]
        public int baseLevel = 1;
        [Tooltip("Jogadas no começo da partida.")]
        [Min(1)] public int moves = 99;
        [Tooltip("Sem vitória nem derrota: a partida continua mesmo com as metas cumpridas ou as jogadas no fim.")]
        public bool noEnd = true;
        [Tooltip("Usa os objetivos da própria fase da campanha (baseLevel) em vez de montar um por bloqueador presente.")]
        public bool useLevelTargets;
        public LevelData levelData;
    }
}
