using System;
using System.Collections.Generic;
using BioDoku.Audio;
using UnityEngine;

namespace BioDoku.UI
{
    /// <summary>
    /// File d'attente des popups : une seule popup visible a la fois.
    /// Les popup "modales" (victoire) passent devant via ShowFront ;
    /// les notifications (succes) s'enfilent derriere.
    /// Chaque popup DOIT appeler Closed() quand elle se ferme.
    /// </summary>
    public sealed class PopupManager : MonoBehaviour
    {
        private readonly Queue<Action> _queue = new Queue<Action>();
        private bool _active;

        /// <summary>Enfile une popup a la suite (FIFO).</summary>
        public void Show(Action popup)
        {
            if (popup == null) return;
            _queue.Enqueue(popup);
            Pump();
        }

        /// <summary>Affiche une popup en priorite : elle passe devant la file.</summary>
        public void ShowFront(Action popup)
        {
            if (popup == null) return;
            var rest = new Queue<Action>(_queue);
            _queue.Clear();
            _queue.Enqueue(popup);
            while (rest.Count > 0) _queue.Enqueue(rest.Dequeue());
            Pump();
        }

        /// <summary>A appeler par la popup courante quand elle se ferme.</summary>
        public void Closed()
        {
            _active = false;
            AudioManager.Instance.Play(SfxId.WindowClose);
            Pump();
        }

        /// <summary>Vide la file sans rien afficher (ex. changement d'ecran complet).</summary>
        public void Clear() => _queue.Clear();

        private void Pump()
        {
            if (_active || _queue.Count == 0) return;
            _active = true;
            AudioManager.Instance.Play(SfxId.WindowOpen);
            _queue.Dequeue()();
        }
    }
}
