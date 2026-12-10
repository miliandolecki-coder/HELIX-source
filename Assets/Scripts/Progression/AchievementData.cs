using System;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>Type de condition declenchant un succes.</summary>
    public enum AchievementCondition
    {
        /// <summary>completedCount >= threshold (niveaux termines).</summary>
        TotalLevelsCompleted,

        /// <summary>currentWinStreak >= threshold (victoires consecutives).</summary>
        WinStreak,

        /// <summary>expertLevelsCompleted >= threshold (niveaux Expert gagnes).</summary>
        ExpertLevelsCompleted,

        /// <summary>condition booleenne : seuil ignore (threshold = 0).</summary>
        AllChaptersUnlocked,

        /// <summary>Quiz du Codex termines (toutes fiches) >= threshold.</summary>
        QuizCompleted,

        /// <summary>Runs de quiz a 100 % >= threshold.</summary>
        QuizPerfectRuns,

        /// <summary>RP gagnes via les quiz >= threshold.</summary>
        QuizRpEarned,

        /// <summary>Fiches du Codex avec un meilleur score a 100 % >= threshold.</summary>
        CodexMastered,

        /// <summary>Energie recuperee via les quiz >= threshold.</summary>
        EnergyQuizRecovered,

        /// <summary>Energie recuperee au total (regen + quiz + boutique) >= threshold.</summary>
        EnergyRecoveredTotal,

        /// <summary>Energie consommee (defaites) >= threshold.</summary>
        EnergyConsumedTotal,

        /// <summary>Puzzles du chapitre ARN termines >= threshold.</summary>
        RnaLevelsCompleted
    }

    /// <summary>Definition d'un succes (donnée pure).</summary>
    [Serializable]
    public class AchievementDefinition
    {
        public string id = "ACH-00";
        public string displayName = "Succès";
        [TextArea(1, 2)] public string description = string.Empty;
        public string icon = "★";
        public AchievementCondition condition = AchievementCondition.TotalLevelsCompleted;
        public int threshold = 1;

        /// <summary>Succes cache : prepare pour le futur, affiche quand meme pour l'instant.</summary>
        public bool hidden = false;
    }

    /// <summary>Etat persistant d'un succes pour un joueur.</summary>
    [Serializable]
    public class AchievementRecord
    {
        public string id;
        public bool unlocked;
        /// <summary>Date de deblocage au format ISO 8601 (vide si verrouille).</summary>
        public string unlockDate;
    }

    /// <summary>
    /// Base de donnees des succes — ScriptableObject.
    /// Asset : Resources/Progression/AchievementDatabase.asset
    /// Ajouter un succes = ajouter une entree, aucun code.
    /// </summary>
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "HELIX/Achievement Database", order = 3)]
    public class AchievementDatabase : ScriptableObject
    {
        public AchievementDefinition[] achievements = DefaultSet();

        /// <summary>Les 8 succes initiaux — aussi utilises en fallback si l'asset est absent.</summary>
        public static AchievementDefinition[] DefaultSet() => new[]
        {
            new AchievementDefinition { id="ACH-01", displayName="Débutant ADN",        icon="★", description="Terminer 1 niveau",                          condition=AchievementCondition.TotalLevelsCompleted,   threshold=1  },
            new AchievementDefinition { id="ACH-02", displayName="Chercheur Junior",   icon="◆", description="Terminer 10 niveaux",                        condition=AchievementCondition.TotalLevelsCompleted,   threshold=10 },
            new AchievementDefinition { id="ACH-03", displayName="Chercheur Confirmé", icon="◆", description="Terminer 50 niveaux",                        condition=AchievementCondition.TotalLevelsCompleted,   threshold=50 },
            new AchievementDefinition { id="ACH-04", displayName="Expert ADN",          icon="★", description="Terminer 100 niveaux",                       condition=AchievementCondition.TotalLevelsCompleted,   threshold=100},
            new AchievementDefinition { id="ACH-05", displayName="Persévérant",        icon="●", description="Finir 10 niveaux d'affilée sans échec",     condition=AchievementCondition.WinStreak,               threshold=10 },
            new AchievementDefinition { id="ACH-06", displayName="Maître ADN",         icon="●", description="Finir 50 niveaux d'affilée sans échec",     condition=AchievementCondition.WinStreak,               threshold=50 },
            new AchievementDefinition { id="ACH-07", displayName="Premier Niveau Expert",icon="▲",description="Réussir un niveau Expert",                    condition=AchievementCondition.ExpertLevelsCompleted,   threshold=1  },
            new AchievementDefinition { id="ACH-08", displayName="Collectionneur",     icon="■", description="Débloquer tous les chapitres disponibles",    condition=AchievementCondition.AllChaptersUnlocked,     threshold=0  },
            new AchievementDefinition { id="ACH-09", displayName="Premier Quiz",       icon="?", description="Terminer un quiz du Codex",                   condition=AchievementCondition.QuizCompleted,          threshold=1  },
            new AchievementDefinition { id="ACH-10", displayName="Premier 100 %",      icon="★", description="Obtenir 100 % à un quiz",                    condition=AchievementCondition.QuizPerfectRuns,        threshold=1  },
            new AchievementDefinition { id="ACH-11", displayName="Scientifique Junior",icon="◆", description="Terminer 10 quiz du Codex",                    condition=AchievementCondition.QuizCompleted,          threshold=10 },
            new AchievementDefinition { id="ACH-12", displayName="Scientifique Confirmé",icon="◆",description="Obtenir 5 scores parfaits aux quiz",            condition=AchievementCondition.QuizPerfectRuns,        threshold=5  },
            new AchievementDefinition { id="ACH-13", displayName="Expert Génétique",   icon="▲", description="Gagner 300 RP grâce aux quiz",                 condition=AchievementCondition.QuizRpEarned,           threshold=300},
            new AchievementDefinition { id="ACH-14", displayName="Maître du Codex",    icon="●", description="Atteindre 100 % sur chaque fiche du Codex",     condition=AchievementCondition.CodexMastered,           threshold=8  },
            new AchievementDefinition { id="ACH-15", displayName="Premier Laboratoire",icon="⚗", description="Récupérer de l'énergie via un quiz",           condition=AchievementCondition.EnergyQuizRecovered,   threshold=1  },
            new AchievementDefinition { id="ACH-16", displayName="Scientifique Persévérant",icon="♥",description="Récupérer 10 points d'énergie",              condition=AchievementCondition.EnergyRecoveredTotal,  threshold=10 },
            new AchievementDefinition { id="ACH-17", displayName="Maître de l'Énergie",icon="⚡",description="Consommer 30 points d'énergie",                  condition=AchievementCondition.EnergyConsumedTotal,   threshold=30 },
            new AchievementDefinition { id="ACH-18", displayName="Premier ARN",       icon="?", description="Terminer un puzzle en mode ARN",               condition=AchievementCondition.RnaLevelsCompleted,    threshold=1  },
            new AchievementDefinition { id="ACH-19", displayName="Expert ARN",        icon="◆", description="Terminer 10 puzzles ARN",                       condition=AchievementCondition.RnaLevelsCompleted,    threshold=10 },
            new AchievementDefinition { id="ACH-20", displayName="Maître ARN",        icon="●", description="Terminer les 20 puzzles du chapitre ARN",       condition=AchievementCondition.RnaLevelsCompleted,    threshold=20 },
        };
    }
}
