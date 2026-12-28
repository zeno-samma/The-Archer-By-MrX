using System;
using UnityEngine;
using System.Collections.Generic;

namespace MrX.Save
{
    [Serializable]
    public class SaveDatabase
    {
        [SerializeField] public string versionId;

        [SerializeField] SaveCell[] saveCells;
        private List<SaveCell> saveCellsList;

        internal bool HasValidSnapshot()
        {
            if (saveCells == null) return false;

            var hashes = new HashSet<int>();
            foreach (var cell in saveCells)
                if (cell == null || !hashes.Add(cell.Hash) || !cell.HasValidPayload()) return false;

            return true;
        }

        public void Init()
        {
            if (saveCells == null) saveCells = new SaveCell[0];

            foreach(var cell in saveCells)
            {
                cell.IsReassembled = false;
            }

            saveCellsList = new List<SaveCell>(saveCells);
        }

        public void Flush()
        {
            saveCells = saveCellsList.ToArray();

            for (int i = 0; i < saveCellsList.Count; i++)
            {
                var save = saveCellsList[i];

                save.Flush();
            }
        }

        internal string CreatePreferencesSnapshot()
        {
            // Keep only device preferences. Future progression cells must start fresh too.
            var preferences = new HashSet<int>
            {
                "Audio".GetHashCode(), "Vibration".GetHashCode(), "Input".GetHashCode(),
                "Graphics Effects".GetHashCode(), "Language Settings".GetHashCode()
            };
            var fresh = new SaveDatabase
            {
                saveCellsList = saveCellsList.FindAll(cell => preferences.Contains(cell.Hash))
            };
            // Include unsaved toggles and preserve the JSON of settings not read this session.
            fresh.Flush();
            return JsonUtility.ToJson(fresh);
        }

        public T GetSave<T>(int hash) where T : ISave, new()
        {
            foreach(var cell in saveCellsList) 
            { 
                if(cell.Hash == hash)
                {
                    if (!cell.IsReassembled) cell.Reconstruct<T>();

                    var save = (T)cell.Save;

                    if(save == null)
                    {
                        save = new T();
                        cell.SetSave(save);
                    }
                    return save;
                }
            }

            var newCell = new SaveCell(hash, new T());
            saveCellsList.Add(newCell);

            return (T)newCell.Save;
        }

        public T GetSave<T>(string uniqueName) where T : ISave, new()
        {
            return GetSave<T>(uniqueName.GetHashCode());
        }
    }
}
