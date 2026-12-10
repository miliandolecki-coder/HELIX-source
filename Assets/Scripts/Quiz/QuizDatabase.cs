using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Quiz
{
    /// <summary>
    /// Catalogue de tous les quiz (Resources/Quizzes/QuizDatabase.asset).
    /// </summary>
    public class QuizDatabase : ScriptableObject
    {
        public List<QuizData> quizzes = new List<QuizData>();
    }
}
