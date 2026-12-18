// Servidor de save: Unity Cloud Save + Unity Authentication. Só compila com o pacote
// com.unity.services.cloudsave instalado (o símbolo ROYAL_CLOUDSAVE é ligado sozinho pelo PostImporting).
// O login (Play Games / Game Center / anônimo) fica em UgsSession, compartilhado com o ranking online.
#if ROYAL_CLOUDSAVE
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;

namespace RoyalAves.Save
{
    public sealed class UgsCloudProvider : ICloudSaveProvider
    {
        const string DataKey = "royal_save";

        public string Name => "Unity Cloud Save";
        public bool IsSignedIn => UgsSession.IsSignedIn;
        public string AccountLabel => UgsSession.AccountLabel;

        public Task<bool> SignInAsync() => UgsSession.EnsureSignedInAsync();

        public async Task<string> LoadAsync()
        {
            var data = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { DataKey });
            return data.TryGetValue(DataKey, out var item) ? item.Value.GetAsString() : null;
        }

        public Task SaveAsync(string json)
            => CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { DataKey, json } });
    }
}
#endif
