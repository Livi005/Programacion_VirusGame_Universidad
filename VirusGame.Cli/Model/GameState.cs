// GameState.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace VirusGame.Cli.Model
{
    public sealed class Player
    {
        public string Name { get; }
        public List<Card> Hand { get; } = new();
        public List<OrganSlot> Body { get; } = new();

        // Base
        public int  TurnsToSkipDrawOnly { get; set; } = 0;

        // Evolution: Segunda Opinión / Traje
        public int  StartWithTwoNextTurn { get; set; } = 0;
        public bool StartNextTurnMinusOne { get; set; } = false;
        public bool DiscardLockedThisTurn { get; set; } = false;

        // Halloween: maldición Truco o Trato
        public bool TrickOrTreatCurse { get; set; } = false;

        public Player(string name) => Name = name;

        // Nota: HealthyOrgansCount cuenta órganos SANOS (libres de virus) sin distinguir color.
        // La regla de "no duplicar color" se valida al jugar/robar/intercambiar.
        public int HealthyOrgansCount => Body.Count(o => o.IsHealthy);
        public bool HasOrganColor(OrgColor c) => Body.Any(o => o.Color == c);
    }

    public enum RecyclePolicy { ShuffleAll = 0, FlipAll = 1, FlipKeepTop = 2 }

    public sealed class Deck
    {
        private readonly Stack<Card> _draw;
        private readonly Stack<Card> _discard = new();
        private readonly List<Card> _quarantine = new();
        private readonly RecyclePolicy _policy;

        public event Action<string>? Recycled;

        public int QuarantineCount => _quarantine.Count;
        public int DrawCount => _draw.Count;
        public int DiscardCount => _discard.Count;

        public Deck(IEnumerable<Card> cards, RecyclePolicy policy = RecyclePolicy.FlipAll)
        {
            _policy = policy;
            var rnd = new Random();
            _draw = new Stack<Card>(cards.OrderBy(_ => rnd.Next()));
        }

        public Card Draw()
        {
            if (_draw.Count == 0) RecycleDiscard();
            if (_draw.Count == 0) throw new InvalidOperationException("Mazo vacío.");
            return _draw.Pop();
        }

        public void Discard(Card c) => _discard.Push(c);
        public void RetireToQuarantine(Card c) => _quarantine.Add(c);

        // ======= Extensiones para Halloween (Aparición) =======
        public Card? PeekDiscardTop() => _discard.Count > 0 ? _discard.Peek() : null;
        public Card? PopDiscardTopOrNull() => _discard.Count > 0 ? _discard.Pop() : null;
        public void PushToDiscard(Card c) => _discard.Push(c);

        private void RecycleDiscard()
        {
            if (_discard.Count == 0) return;
            switch (_policy)
            {
                case RecyclePolicy.ShuffleAll:
                {
                    var rnd = new Random();
                    var reshuffled = _discard.OrderBy(_ => rnd.Next()).ToList();
                    _discard.Clear();
                    foreach (var c in reshuffled) _draw.Push(c);
                    Recycled?.Invoke("🔄 Reciclado: barajar descarte y formar mazo.");
                    break;
                }
                case RecyclePolicy.FlipAll:
                default:
                {
                    var arr = _discard.ToArray();
                    _discard.Clear();
                    for (int i = arr.Length - 1; i >= 0; i--) _draw.Push(arr[i]);
                    Recycled?.Invoke("🔄 Reciclado: se volteó la pila de descartes.");
                    break;
                }
                case RecyclePolicy.FlipKeepTop:
                {
                    Card? top = _discard.Count > 0 ? _discard.Pop() : null;
                    var arr = _discard.ToArray();
                    _discard.Clear();
                    for (int i = arr.Length - 1; i >= 0; i--) _draw.Push(arr[i]);
                    if (top is not null) _discard.Push(top);
                    Recycled?.Invoke("🔄 Reciclado: se volteó el descarte y se mantuvo la carta superior.");
                    break;
                }
            }
        }

        // Utilidades opcionales
        public void PurgeDiscardToQuarantine()
        {
            while (_discard.Count > 0) _quarantine.Add(_discard.Pop());
            Recycled?.Invoke("🧼 Purgado: todo el descarte a cuarentena.");
        }
        public void RetireManyToQuarantine(IEnumerable<Card> cards)
        {
            _quarantine.AddRange(cards);
            Recycled?.Invoke($"🧼 Se retiraron {cards.Count()} cartas a cuarentena.");
        }
    }
}
