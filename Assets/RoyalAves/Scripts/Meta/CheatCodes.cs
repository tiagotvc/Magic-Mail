// Códigos de trapaça (estilo GameShark) para teste: o mesmo texto digitado no celular (console escondido da tela de
// configurações, ver CheatConsole) ou no editor (menu Royal Magic/Códigos de trapaça) muda moedas, fase, vidas e
// estrelas. Funciona com o jogo rodando (mexe no InitScript/LobbyController e atualiza a tela) ou parado (só nos
// PlayerPrefs). Formato: COMANDO VALOR. "MOEDAS 5000" soma; "MOEDAS = 5000" fixa; "FASE 120" vai para a fase 120.
using System;
using System.Globalization;
using System.Text;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.MapScripts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoyalAves.Meta
{
    public static class CheatCodes
    {
        /// Desligue para o console do celular ignorar qualquer código (o editor continua funcionando).
        public const bool EnabledOnDevice = true;

        /// SHA-256 (hex) da senha pedida no aparelho depois dos 7 toques. A senha em si não fica no código: para trocar,
        /// gere o hash novo na janela Royal Magic/Códigos de trapaça... e cole aqui.
        public const string PasswordHash = "961e3a022e18a1e1c0565ef84e28680bdb7c39443a5504e4b402d83078af67e4";

        public static bool CheckPassword(string typed) => !string.IsNullOrEmpty(typed) && string.Equals(Hash(typed.Trim()), PasswordHash, StringComparison.OrdinalIgnoreCase);

        public static string Hash(string text)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        public static string Help(bool pt) => pt
            ? "MOEDAS 5000  (soma)\nMOEDAS = 5000  (fixa)\nFASE 120\nVIDAS 5\nESTRELAS 10"
            : "COINS 5000  (adds)\nCOINS = 5000  (sets)\nLEVEL 120\nLIVES 5\nSTARS 10";

        /// Aplica um código e devolve a mensagem para mostrar. Nunca lança.
        public static string Apply(string raw)
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            try
            {
                var text = Normalize(raw);
                if (string.IsNullOrEmpty(text)) return pt ? "Digite um código." : "Type a code.";
                var set = text.Contains("=");
                var parts = text.Replace("=", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var command = parts[0];
                if (command == "AJUDA" || command == "HELP" || command == "?") return Help(pt);
                if (parts.Length < 2 || !int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
                    return pt ? "Código sem número. Ex.: MOEDAS 5000" : "Code without a number. E.g.: COINS 5000";

                switch (command)
                {
                    case "MOEDAS": case "MOEDA": case "COINS": case "COIN": case "GOLD": case "OURO":
                        return Coins(value, set, pt);
                    case "FASE": case "NIVEL": case "LEVEL": case "LVL":
                        return Level(value, pt);
                    case "VIDAS": case "VIDA": case "LIVES": case "LIFE": case "LIFES":
                        return Lives(value, set, pt);
                    case "ESTRELAS": case "ESTRELA": case "STARS": case "STAR":
                        return Stars(value, set, pt);
                }
                return (pt ? "Código desconhecido. Códigos:\n" : "Unknown code. Codes:\n") + Help(pt);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return (pt ? "Erro ao aplicar: " : "Error applying: ") + e.Message;
            }
        }

        // ---------------------------------------------------------------------------------------------

        static string Coins(int value, bool set, bool pt)
        {
            var running = Application.isPlaying && InitScript.Instance != null;
            var current = running ? InitScript.Gems : PlayerPrefs.GetInt("Gems");
            var target = Mathf.Max(0, set ? value : current + value);
            if (running)
            {
                InitScript.Instance.AddGems(target - current);
                if (LobbyController.Instance != null) LobbyController.Instance.RefreshNow();
            }
            else
            {
                MarkLaunched();
                PlayerPrefs.SetInt("Gems", target);
                PlayerPrefs.Save();
            }
            return (pt ? "Moedas: " : "Coins: ") + current + " → " + target;
        }

        static string Lives(int value, bool set, bool pt)
        {
            var running = Application.isPlaying && InitScript.Instance != null;
            var cap = running ? InitScript.Instance.CapOfLife : 5;
            var current = running ? InitScript.lifes : PlayerPrefs.GetInt("Lifes");
            var target = Mathf.Clamp(set ? value : current + value, 0, cap);
            if (running) InitScript.lifes = target; else MarkLaunched();
            PlayerPrefs.SetInt("Lifes", target);
            PlayerPrefs.Save();
            if (running && LobbyController.Instance != null) LobbyController.Instance.RefreshNow();
            return (pt ? "Vidas: " : "Lives: ") + current + " → " + target + (target == cap ? (pt ? " (máximo)" : " (max)") : "");
        }

        static string Stars(int value, bool set, bool pt)
        {
            var current = MetaProgress.Stars;
            var target = Mathf.Max(0, set ? value : current + value);
            MetaProgress.AddStars(target - current);
            if (Application.isPlaying && LobbyController.Instance != null) LobbyController.Instance.RefreshNow();
            return (pt ? "Estrelas: " : "Stars: ") + current + " → " + target;
        }

        /// Vai para a fase: marca 1..n-1 como vencidas (progresso da agência e mapa do Sweet Sugar), limpa n em
        /// diante e, com o jogo rodando, recarrega a cena para o mapa e o botão de jogar refletirem.
        static string Level(int level, bool pt)
        {
            int total;
            try { total = Mathf.Max(1, LoadingManager.GetLastLevelNum()); } catch (Exception) { total = 999; }
            level = Mathf.Clamp(level, 1, total);

            MetaProgress.SetNextLevel(level);
            var map = LevelsMap._mapProgressManager ?? new PlayerPrefsMapProgressManager();
            for (var i = 1; i < level; i++)
                if (map.LoadLevelStarsCount(i) <= 0) map.SaveLevelStarsCount(i, 1);
            for (var i = level; i <= total; i++)
                if (map.LoadLevelStarsCount(i) > 0) map.ClearLevelProgress(i);
            PlayerPrefs.SetInt("OpenLevel", level);
            MarkLaunched();
            PlayerPrefs.Save();

            if (Application.isPlaying)
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.IsValid()) SceneManager.LoadScene(scene.name);
            }
            return (pt ? "Fase atual: " : "Current level: ") + level + (pt ? " (1 a " : " (1 to ") + total + ")";
        }

        /// O primeiro arranque do Sweet Sugar zera moedas e vidas; marca como já feito, com o que ele definiria.
        static void MarkLaunched()
        {
            if (PlayerPrefs.GetInt("Lauched") != 0) return;
            PlayerPrefs.SetInt("Lifes", 5);
            PlayerPrefs.SetInt("Music", 1);
            PlayerPrefs.SetInt("Sound", 1);
            PlayerPrefs.SetInt("Lauched", 1);
        }

        /// Maiúsculas, sem acento; ":", "," e "_" viram espaço; "MOEDAS-5000" (hífen colado, estilo GameShark) vale
        /// como "MOEDAS 5000", mas "MOEDAS -500" (com espaço) subtrai. "=" fica para marcar "fixar".
        static string Normalize(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var decomposed = raw.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c == ':' || c == ',' || c == '_' ? ' ' : c);
            }
            return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"(?<=[A-Z])-(?=\d)", " ");
        }
    }
}
