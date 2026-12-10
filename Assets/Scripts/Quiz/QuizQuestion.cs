using System;

namespace BioDoku.Quiz
{
    /// <summary>Niveaux de difficulte d'un quiz (facile -> expert).</summary>
    public enum QuizDifficulty
    {
        Facile = 0,
        Moyen = 1,
        Difficile = 2,
        Expert = 3
    }

    /// <summary>
    /// Question de quiz serialisable (imbriquee dans QuizData) :
    /// une question, 4 reponses possibles, 1 seule bonne.
    /// </summary>
    [Serializable]
    public class QuizQuestion
    {
        public string question;
        public string[] answers = new string[4];

        /// <summary>Index de la bonne reponse dans answers (0-3).</summary>
        public int correctIndex;

        /// <summary>Difficulte : le joueur choisit un niveau avant de jouer.</summary>
        public QuizDifficulty difficulty = QuizDifficulty.Facile;
    }
}
