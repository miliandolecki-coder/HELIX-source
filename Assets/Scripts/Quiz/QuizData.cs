using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Quiz
{
    /// <summary>
    /// ScriptableObject d'un quiz : rattache a une fiche du Codex via
    /// entryId (ex. "adn"). Ajouter un quiz = creer un asset + l'ajouter
    /// a QuizDatabase — aucune modification de code.
    /// </summary>
    public class QuizData : ScriptableObject
    {
        /// <summary>Id de la fiche Codex associee (CodexEntryData.id).</summary>
        public string entryId;

        /// <summary>Titre affiche (ex. "Quiz ADN").</summary>
        public string title;

        public List<QuizQuestion> questions = new List<QuizQuestion>();
    }
}
