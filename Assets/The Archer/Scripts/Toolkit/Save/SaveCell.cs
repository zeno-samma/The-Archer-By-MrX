using UnityEngine;

namespace MrX.Save
{
    [System.Serializable]
    public class SaveCell
    {
        [SerializeField] int hash;
        [SerializeField] string json;
        [System.NonSerialized] ISave save;

        public int Hash => hash;
        public bool IsReassembled { get; set; }
        public ISave Save => save;

        public SaveCell(int hash, ISave save)
        {
            this.hash = hash;
            this.save = save;
            IsReassembled = true;
        }

        public void SetSave(ISave save)
        {
            this.save = save;
        }

        internal bool HasValidPayload()
        {
            var payload = json?.Trim();
            return payload != null && payload.Length >= 2 && payload[0] == '{' &&
                payload[payload.Length - 1] == '}' && JsonUtility.FromJson<JsonObject>(payload) != null;
        }

        [System.Serializable]
        private sealed class JsonObject { }

        public void Flush()
        {
            // Managed save objects are unavailable after an Editor script reload.
            if (save == null) return;
            save.Flush();
            if (IsReassembled) json = JsonUtility.ToJson(save);
        }

        public void Reconstruct<T>() where T : ISave
        {
            save = JsonUtility.FromJson<T>(json);
            IsReassembled = true;
        }
    }
}
