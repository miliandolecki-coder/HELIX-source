using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Codex
{
    /// <summary>
    /// Base de donnees du Codex : liste des fiches. Une seule asset
    /// Resources/Codex/CodexDatabase.asset a maintenir.
    /// </summary>
    public class CodexDatabase : ScriptableObject
    {
        public List<CodexEntryData> entries = new List<CodexEntryData>();
    }
}
