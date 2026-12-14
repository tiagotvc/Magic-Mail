using System;
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Toca as sprite sheets do busto do gerente (pasta "sprites") em um Image de UI ou em um SpriteRenderer.
///
/// Como usar:
/// 1. Copie para o projeto as folhas PNG e o gerente.json (pasta "sprites") e este script.
/// 2. Em cada PNG: Texture Type = Sprite (2D and UI), Sprite Mode = Single, Max Size = 4096,
///    Generate Mip Maps desligado. Não é preciso fatiar: o script corta os quadros pelo JSON.
/// 3. Coloque este componente no objeto do busto, arraste o gerente.json em "Metadados",
///    todas as folhas em "Folhas" e o Image (ou SpriteRenderer) de destino.
/// 4. No código do jogo chame OlharPara, Feliz, Sorrir e AtualizarMovimentos.
/// </summary>
public class GerenteBusto : MonoBehaviour
{
    [Header("Arquivos gerados")]
    public TextAsset metadados;
    public Texture2D[] folhas;

    [Header("Destino (preencha um dos dois)")]
    public Image imagemUI;
    [SerializeField] Image cabecaSobreposta;
    public SpriteRenderer spriteRenderer;
    public float pixelsPorUnidade = 100f;

    [Header("Comportamento")]
    [Tooltip("Em repouso, sorri ou olha para o tabuleiro de vez em quando.")]
    public bool variarRepouso = true;
    [Range(0f, 1f)] public float chanceSorrir = 0.3f;
    [Range(0f, 1f)] public float chanceOlhar = 0.3f;

    [SerializeField] bool reagirAoTabuleiro;

    [Serializable] class Clipe { public string name; public string file; public int frames; public bool loop; }
    [Serializable] class Meta { public int fps; public int frameWidth; public int frameHeight; public int columns; public Clipe[] clips; }

    const float FracaoCabeca = 210f / 396f;

    readonly Dictionary<string, Sprite[]> cabecas = new Dictionary<string, Sprite[]>();
    readonly Dictionary<string, Sprite[]> quadros = new Dictionary<string, Sprite[]>();
    readonly Queue<string> fila = new Queue<string>();
    string clipeAtual = "idle";
    int quadroAtual;
    float tempo;
    float passo = 0.05f;
    bool preocupado;
    int ultimoMovimento;
    int ultimoTurnoResolvido;
    int movimentoComCombo = -1;
    int objetivosRestantes = -1;
    bool venceu;

    public string ClipeAtual { get { return clipeAtual; } }
    public bool Preocupado { get { return preocupado; } }

    void Awake()
    {
        if (imagemUI == null) imagemUI = GetComponent<Image>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (metadados == null || folhas == null)
        {
            Debug.LogWarning("GerenteBusto: configure os metadados e as folhas de anima??o.", this);
            enabled = false;
            return;
        }

        Meta meta = JsonUtility.FromJson<Meta>(metadados.text);
        passo = 1f / Mathf.Max(1, meta.fps);
        foreach (Clipe c in meta.clips)
        {
            Texture2D tex = AcharFolha(c.file);
            if (tex == null) { Debug.LogWarning("GerenteBusto: folha não encontrada para " + c.file, this); continue; }
            // Se o Unity reduziu a textura na importação, os quadros são cortados na mesma proporção.
            int rows = Mathf.CeilToInt(c.frames / (float)meta.columns);
            float lw = tex.width / (float)meta.columns;
            float lh = tex.height / (float)rows;
            float escala = lw / meta.frameWidth;
            Sprite[] lista = new Sprite[c.frames];
            Sprite[] camadaSuperior = cabecaSobreposta != null ? new Sprite[c.frames] : null;
            for (int i = 0; i < c.frames; i++)
            {
                int col = i % meta.columns, lin = i / meta.columns;
                Rect r = new Rect(col * lw, tex.height - (lin + 1) * lh, lw, lh);
                float ppu = pixelsPorUnidade * escala;
                if (camadaSuperior != null)
                {
                    float alturaCabeca = Mathf.Round(r.height * FracaoCabeca);
                    r.height -= alturaCabeca;
                    Rect superior = new Rect(r.x, r.yMax, r.width, alturaCabeca);
                    camadaSuperior[i] = Sprite.Create(tex, superior, new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
                }
                lista[i] = Sprite.Create(tex, r, new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
            }
            quadros[c.name] = lista;
            if (camadaSuperior != null) cabecas[c.name] = camadaSuperior;
        }
        if (!quadros.ContainsKey("idle"))
        {
            enabled = false;
            return;
        }

        Mostrar();
        Revelar(imagemUI);
        Revelar(cabecaSobreposta);
    }

    static void Revelar(Image imagem)
    {
        if (imagem == null) return;
        Color cor = imagem.color;
        cor.a = 1f;
        imagem.color = cor;
    }

    void OnEnable()
    {
        if (!reagirAoTabuleiro) return;
        LevelManager.OnLevelLoaded += ReiniciarPartida;
        LevelManager.OnTurnEnd += ReagirAoFimDoTurno;
        LevelManager.OnCombo += RegistrarCombo;
        ReiniciarPartida();
    }

    void OnDisable()
    {
        if (!reagirAoTabuleiro) return;
        LevelManager.OnLevelLoaded -= ReiniciarPartida;
        LevelManager.OnTurnEnd -= ReagirAoFimDoTurno;
        LevelManager.OnCombo -= RegistrarCombo;
    }

    void OnDestroy()
    {
        foreach (Sprite[] lista in quadros.Values)
            foreach (Sprite sprite in lista)
                Destroy(sprite);
        foreach (Sprite[] lista in cabecas.Values)
            foreach (Sprite sprite in lista)
                Destroy(sprite);
    }

    void ReiniciarPartida()
    {
        ultimoMovimento = LevelManager.THIS != null ? LevelManager.THIS.moveID : 0;
        ultimoTurnoResolvido = ultimoMovimento;
        movimentoComCombo = -1;
        objetivosRestantes = -1;
        venceu = false;
        preocupado = false;
        fila.Clear();
        Tocar("idle");
    }

    void RegistrarCombo()
    {
        var jogo = LevelManager.THIS;
        if (jogo != null && jogo.moveID > ultimoTurnoResolvido)
            movimentoComCombo = jogo.moveID;
    }

    void ReagirAoFimDoTurno()
    {
        var jogo = LevelManager.THIS;
        if (jogo == null || jogo.levelData == null || jogo.moveID <= ultimoTurnoResolvido) return;
        ultimoTurnoResolvido = jogo.moveID;
        AtualizarPartida();

        int total = ContarObjetivos(jogo);
        bool avancou = objetivosRestantes >= 0 && total < objetivosRestantes;
        objetivosRestantes = total;
        if (preocupado) return;

        if (movimentoComCombo == jogo.moveID)
        {
            fila.Clear();
            Feliz();
        }
        else if (avancou && clipeAtual != "sorrir" && !fila.Contains("sorrir"))
        {
            Enfileirar("sorrir");
        }
    }

    static int ContarObjetivos(LevelManager jogo)
    {
        var contadores = jogo.levelData.TargetCounters;
        if (contadores == null) return 0;
        int total = 0;
        foreach (var contador in contadores)
            if (contador != null && contador.targetLevel != null && !contador.IsTargetStars())
                total += Mathf.Max(0, contador.count);
        return total;
    }

    void AtualizarPartida()
    {
        var jogo = LevelManager.THIS;
        if (jogo == null || jogo.levelData == null) return;

        switch (jogo.gameStatus)
        {
            case GameState.PreWinAnimations:
            case GameState.Win:
                if (!venceu)
                {
                    venceu = true;
                    fila.Clear();
                    preocupado = false;
                    Feliz();
                }
                return;
            case GameState.PreFailed:
            case GameState.BombFailed:
            case GameState.GameOver:
                DefinirPreocupado(true);
                return;
            case GameState.Playing:
                break;
            default:
                return;
        }

        if (objetivosRestantes < 0)
            objetivosRestantes = ContarObjetivos(jogo);

        if (jogo.levelData.limitType == LIMIT.MOVES)
            AtualizarMovimentos(jogo.levelData.limit);

        if (jogo.moveID <= ultimoMovimento) return;
        ultimoMovimento = jogo.moveID;
        var item = jogo.lastDraggedItem;
        if (item != null && item.square != null)
            OlharPara(item.square.col / (float)Mathf.Max(1, jogo.levelData.maxCols - 1));
    }

    Texture2D AcharFolha(string arquivo)
    {
        string nome = System.IO.Path.GetFileNameWithoutExtension(arquivo);
        foreach (Texture2D t in folhas) if (t != null && t.name == nome) return t;
        return null;
    }

    void Update()
    {
        if (reagirAoTabuleiro) AtualizarPartida();
        tempo += Time.unscaledDeltaTime;
        if (tempo > 0.5f) tempo = passo;
        while (tempo >= passo) { tempo -= passo; Avancar(); }
    }

    void Avancar()
    {
        Sprite[] lista;
        if (!quadros.TryGetValue(clipeAtual, out lista)) return;
        quadroAtual++;
        if (quadroAtual >= lista.Length)
        {
            string proximo = Proximo();
            if (proximo == "sorrir")
            {
                Sorrir();
                return;
            }

            clipeAtual = proximo;
            quadroAtual = 0;
        }
        Mostrar();
    }

    string Proximo()
    {
        if (preocupado)
            return (clipeAtual == "preocupado" || clipeAtual == "preocupado_entra") ? "preocupado" : "preocupado_entra";
        if (fila.Count > 0) return fila.Dequeue();
        if (variarRepouso && !reagirAoTabuleiro && clipeAtual == "idle")
        {
            float r = UnityEngine.Random.value;
            if (r < chanceSorrir) return "sorrir";
            if (r < chanceSorrir + chanceOlhar)
            {
                int i = UnityEngine.Random.Range(0, 3);
                return i == 0 ? "olhar_esquerda" : (i == 1 ? "olhar_baixo" : "olhar_direita");
            }
        }
        return "idle";
    }

    void Mostrar()
    {
        Sprite[] lista;
        if (!quadros.TryGetValue(clipeAtual, out lista) || lista.Length == 0) return;
        int indice = Mathf.Clamp(quadroAtual, 0, lista.Length - 1);
        Sprite s = lista[indice];
        if (cabecaSobreposta != null && cabecas.TryGetValue(clipeAtual, out var cabeceira))
            cabecaSobreposta.sprite = cabeceira[indice];
        if (imagemUI != null) imagemUI.sprite = s;
        if (spriteRenderer != null) spriteRenderer.sprite = s;
    }

    /// <summary>Troca imediatamente para um clipe ("idle", "sorrir", "feliz", "olhar_esquerda"...).</summary>
    public void Tocar(string nome)
    {
        if (!quadros.ContainsKey(nome)) { Debug.LogWarning("GerenteBusto: clipe inexistente: " + nome, this); return; }
        clipeAtual = nome; quadroAtual = 0; tempo = 0f;
        Mostrar();
    }

    /// <summary>Toca o clipe depois que o atual terminar.</summary>
    public void Enfileirar(string nome) { if (quadros.ContainsKey(nome)) fila.Enqueue(nome); }

    /// <summary>Olha para uma coluna do tabuleiro. x01: 0 = borda esquerda, 1 = borda direita.</summary>
    public void OlharPara(float x01)
    {
        if (preocupado || clipeAtual == "feliz" || clipeAtual == "preocupado_sai") return;                    // o laço preocupado já olha para os lados
        Tocar(x01 < 0.34f ? "olhar_esquerda" : (x01 > 0.66f ? "olhar_direita" : "olhar_baixo"));
    }

    public void Feliz() { Tocar("feliz"); }

    public void Sorrir() { if (!preocupado) Tocar("sorrir"); }

    public void DefinirPreocupado(bool valor)
    {
        if (valor == preocupado) return;
        preocupado = valor;
        fila.Clear();
        Tocar(valor ? "preocupado_entra" : "preocupado_sai");
    }

    /// <summary>Chame a cada jogada: fica preocupado quando restam "limite" movimentos ou menos.</summary>
    public void AtualizarMovimentos(int restantes, int limite = 5) { DefinirPreocupado(restantes <= limite); }
}
