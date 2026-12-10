using System;
using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Codex
{
    /// <summary>
    /// Fiche du Codex Scientifique (ScriptableObject) : toutes les donnees
    /// sont editables dans l'inspecteur — ajouter une fiche = creer un asset,
    /// aucune modification de code requise.
    /// </summary>
    public class CodexEntryData : ScriptableObject
    {
        /// <summary>Identifiant stable et unique (ex. "adn").</summary>
        public string id;

        /// <summary>Titre affiche de la fiche.</summary>
        public string title;

        /// <summary>Resume court (liste / apercu).</summary>
        [TextArea(2, 4)]
        public string shortDescription;

        /// <summary>Article complet affiche dans le panneau de detail.</summary>
        [TextArea(6, 14)]
        public string fullDescription;

        /// <summary>
        /// Niveau a completer pour debloquer (completedCount >= unlockLevel).
        /// 0 = debloque des le depart.
        /// </summary>
        public int unlockLevel;

        /// <summary>Image de la fiche (optionnel — placeholder si null).</summary>
        public Sprite image;

        /// <summary>
        /// Contenu "Approfondir" : sections de lecture longue
        /// (titre + texte + image optionnelle). Vide = bouton masque.
        /// </summary>
        public List<CodexDeepSection> deepSections = new List<CodexDeepSection>();
    }

    /// <summary>Section du mode Approfondir : titre, texte long, image future.</summary>
    [Serializable]
    public class CodexDeepSection
    {
        /// <summary>Titre de la section (sous-titre affiche en accent).</summary>
        public string title;

        /// <summary>Sous-titre / chapeau de la section (optionnel).</summary>
        public string subtitle;

        /// <summary>Paragraphe(s) — sauts de ligne doubles pour separer.</summary>
        [TextArea(4, 16)]
        public string body;

        /// <summary>Image optionnelle (schema ou illustration future).</summary>
        public Sprite image;
    }
}
