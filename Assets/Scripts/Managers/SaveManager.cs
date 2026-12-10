using System;
using System.IO;
using BioDoku.Core;
using BioDoku.Progression;
using UnityEngine;

namespace BioDoku.Managers
{
    /// <summary>
    /// Sauvegarde JSON dans persistentDataPath.
    /// Classe pure (pas de MonoBehaviour) : facilement testable.
    /// Persiste PlayerProgressData : progression, points, statistiques, chapitres.
    /// </summary>
    public class SaveManager
    {
        // Nom de fichier conserve "biodoku_save.json" volontairement :
        // le renommage du jeu (HELIX) ne doit PAS invalider les sauvegardes
        // existantes des joueurs. Ne pas changer sans migration.
        private static readonly string SavePath =
            Path.Combine(Application.persistentDataPath, "biodoku_save.json");

        public PlayerProgressData Data { get; private set; } = new PlayerProgressData();

        public static SaveManager Load()
        {
            var manager = new SaveManager();
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var data = JsonUtility.FromJson<PlayerProgressData>(json);
                    if (data != null)
                    {
                        manager.Data = data;
                        manager.Migrate();
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveManager] Impossible de charger la sauvegarde : {e.Message}");
            }
            return manager;
        }

        /// <summary>Migre l'ancien format completedLevels (liste) vers completedCount.</summary>
        private void Migrate()
        {
            if (Data.completedLevels == null || Data.completedLevels.Count == 0) return;

            int maxIndex = -1;
            foreach (int i in Data.completedLevels)
                if (i > maxIndex) maxIndex = i;

            // completedCount = nombre de niveaux termines = maxIndex + 1 (prefixe).
            if (maxIndex + 1 > Data.completedCount)
                Data.completedCount = maxIndex + 1;

            Data.completedLevels.Clear();
        }

        /// <summary>Efface la progression (debug "Reinitialiser").</summary>
        public void Reset()
        {
            Data = new PlayerProgressData();
            Save();
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(Data, prettyPrint: true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveManager] Impossible de sauvegarder : {e.Message}");
            }
        }

        /// <summary>Le niveau d'index 0-based est termine s'il est < completedCount.</summary>
        public bool IsCompleted(int levelIndex)
            => levelIndex >= 0 && levelIndex < Data.completedCount;

        /// <summary>Marque un niveau termine. La progression etant un prefixe, on avance le compteur.</summary>
        public void MarkCompleted(int levelIndex)
        {
            if (levelIndex + 1 > Data.completedCount)
                Data.completedCount = levelIndex + 1;
        }

        /// <summary>Serialise la progression : une chaine de symboles, '.' = vide, ligne par ligne.</summary>
        public static string SerializeGrid(GridModel model)
        {
            var chars = new char[model.Size * model.Size];
            int i = 0;
            for (int y = 0; y < model.Size; y++)
            for (int x = 0; x < model.Size; x++)
                chars[i++] = model.GetValue(x, y).ToSymbol();
            return new string(chars);
        }

        /// <summary>Applique une progression serialisee. Retourne false si incompatible.</summary>
        public static bool TryApplyProgress(GridModel model, string serialized)
        {
            if (string.IsNullOrEmpty(serialized) || serialized.Length != model.Size * model.Size)
                return false;

            int i = 0;
            for (int y = 0; y < model.Size; y++)
            for (int x = 0; x < model.Size; x++, i++)
            {
                if (model.IsGiven(x, y)) continue;
                model.TrySetValue(x, y, BioBaseExtensions.FromSymbol(serialized[i]));
            }
            return true;
        }
    }
}
