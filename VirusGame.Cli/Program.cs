using System;
using System.Collections.Generic;
using System.Linq;
using VirusGame.Cli.Model;
using VirusGame.Cli.View;

namespace VirusGame.Cli
{
    internal static class Program
    {
        private enum GameMode { Base, Evolution, Halloween }

        public static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            // ====== Modo de juego ======
            Ui.H1("Juguemos a VIRUS!");

            GameMode mode = PromptOption("Elige modo [b = Base | e = Evolution | h = Halloween]: ",
                                         new[] { "b", "e", "h" }) switch
            {
                "e" => GameMode.Evolution,
                "h" => GameMode.Halloween,
                _   => GameMode.Base
            };

            bool useExpansionEvolution = mode == GameMode.Evolution;
            bool useHalloween          = mode == GameMode.Halloween;

            bool modeEpidemic = false, modeDuel = false;
            if (useExpansionEvolution)
            {
                modeEpidemic = PromptOption("¿Activar modo EPIDEMIA (6 jugadores recomendado)? [s/n]: ", new[] { "s", "n" }) == "s";
                modeDuel     = PromptOption("¿Activar modo DUELO (2 jugadores, 5 órganos)? [s/n]: ", new[] { "s", "n" }) == "s";
            }

            // Política de reciclado
            var recyclePolicy = RecyclePolicy.FlipAll;

            // Crear mazo según modo
            var players = SetupPlayers();
            IEnumerable<Card> deckCards =
                mode switch
                {
                    GameMode.Evolution => DeckFactory.CreateDeck_Evolution(),
                    GameMode.Halloween => DeckFactory.CreateDeck_Halloween(),
                    _                  => DeckFactory.CreateBasicDeck()
                };

            var deck = new Deck(deckCards, recyclePolicy);
            deck.Recycled += msg => Ui.Warn(msg);

            // Reparto inicial
            foreach (var p in players) while (p.Hand.Count < 3) p.Hand.Add(deck.Draw());

            int current = 0;
            while (true)
            {
                var p = players[current];

                // Penalizaciones de inicio de turno
                if (p.TurnsToSkipDrawOnly > 0)
                {
                    Ui.H1($"Turno de {p.Name} (pierde el turno por 🧤 Guante de Látex)");
                    while (p.Hand.Count < 3) p.Hand.Add(deck.Draw());
                    p.TurnsToSkipDrawOnly--;
                    p.DiscardLockedThisTurn = false;
                    Ui.Info($"{p.Name} roba hasta 3 y pierde este turno.");
                    current = (current + 1) % players.Count;
                    continue;
                }

                // Traje de protección: empieza con una menos (Evolution)
                int drawCap = p.StartNextTurnMinusOne ? 2 : 3;
                while (p.Hand.Count < drawCap) p.Hand.Add(deck.Draw());
                if (p.StartNextTurnMinusOne)
                {
                    Ui.Warn($"{p.Name} empieza con una carta menos por 🧥 Traje de protección.");
                    p.StartNextTurnMinusOne = false;
                }

                // Segunda opinión: forzar empezar con 2 (Evolution)
                if (p.StartWithTwoNextTurn > 0)
                {
                    Ui.H1($"Turno de {p.Name} (empieza con 2 cartas por 🧠 Second Opinion)");
                    while (p.Hand.Count > 2)
                    {
                        Ui.Action("Debes quedarte con 2 cartas. Elige índice a DESCARTAR (o 'b' para descartar la última):");
                        for (int i = 0; i < p.Hand.Count; i++) Console.WriteLine($"  [{i}] {Ui.CardLabel(p.Hand[i])}");
                        var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
                        int idx = (s == "b") ? p.Hand.Count - 1 : (int.TryParse(s, out var k) ? k : -1);
                        if (idx < 0 || idx >= p.Hand.Count) { Ui.Err("Índice inválido."); continue; }
                        deck.Discard(p.Hand[idx]); p.Hand.RemoveAt(idx);
                    }
                    p.StartWithTwoNextTurn--;
                }
                else
                {
                    Ui.H1($"Turno de {p.Name}{(p.TrickOrTreatCurse ? " 🎃 (¡Bajo Truco o Trato!)" : "")}");
                }

                ShowTable(players, current, deck.QuarantineCount, mode, modeDuel);
                Ui.Legend();

                // Acción principal
                p.DiscardLockedThisTurn = false;
                bool playedSecondOpinionExtra = false;

                while (true)
                {
                    var action = PromptOption("Elige acción  [j = Jugar | d = Descartar | q = Salir]: ", new[] { "j", "d", "q" });
                    if (action == "q")
                    {
                        Ui.Info("Saliendo de la partida… ¡Gracias por jugar! 👋");
                        Environment.Exit(0);
                    }

                    bool done = action == "j"
                        ? PlayOneCard(current, players, deck, mode, modeEpidemic, ref playedSecondOpinionExtra)
                        : DiscardAny(players[current], deck);

                    if (done) break;
                    Ui.Err("La acción no se realizó. Puedes volver a elegir.");
                }

                // Victoria (bloqueada por Truco o Trato)
                int required = modeDuel ? 5 : 4;
                if (players[current].HealthyOrgansCount >= required && !players[current].TrickOrTreatCurse)
                {
                    Ui.H1("¡FIN DE LA PARTIDA!");
                    Ui.Ok($"🎉 {players[current].Name} ha completado su cuerpo y gana la partida.");
                    break;
                }
                if (players[current].HealthyOrgansCount >= required && players[current].TrickOrTreatCurse)
                {
                    Ui.Warn("🎃 Cumples los órganos sanos, pero no puedes ganar por TRUCO O TRATO.");
                }

                // Reponer hasta 3
                while (players[current].Hand.Count < 3) players[current].Hand.Add(deck.Draw());

                // Fin de turno
                players[current].DiscardLockedThisTurn = false;

                current = (current + 1) % players.Count;
            }
        }

        // ================= Funciones de UI/entrada =================

        private static List<Player> SetupPlayers()
        {
            var n = PromptIntInRange("¿Cuántos jugadores? [2-6]: ", 2, 6);
            var list = new List<Player>();
            for (int i = 1; i <= n; i++) list.Add(new Player($"J{i}"));
            Ui.Ok($"Se crearón {n} jugadores.");
            return list;
        }

        private static void ShowTable(List<Player> players, int pIndex, int quarantine, GameMode mode, bool duel)
        {
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                var head = i == pIndex ? Ui.B($"\n>> {p.Name} (TÚ)") : $"\n   {p.Name}";
                Console.WriteLine(p.TrickOrTreatCurse ? head + "  🎃" : head);
                Ui.ListHand(p);
                Ui.ListBody(p);
                Console.WriteLine($"  Órganos sanos: {p.HealthyOrgansCount}/{(duel ? 5 : 4)}\n");
            }
            if (mode == GameMode.Evolution)
                Ui.Info($"🧰 Evolution activa | 🧼 Cuarentena: {quarantine} carta(s)");
            else if (mode == GameMode.Halloween)
                Ui.Info($"🎃 Halloween activo");
        }

        private static string PromptOption(string msg, IEnumerable<string> valid)
        {
            var set = new HashSet<string>(valid.Select(v => v.Trim().ToLowerInvariant()));
            while (true)
            {
                Console.Write(msg);
                var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
                if (set.Contains(s)) return s;
                Ui.Err($"Entrada no válida. Opciones: {string.Join("/", set)}");
            }
        }

        private static int PromptInt(string msg)
        {
            while (true)
            {
                Console.Write(msg);
                var s = Console.ReadLine();
                if (int.TryParse(s, out var n)) return n;
                Ui.Err("Por favor, escribe un número entero.");
            }
        }

        private static int PromptIntInRange(string msg, int min, int max)
        {
            while (true)
            {
                var n = PromptInt(msg);
                if (n >= min && n <= max) return n;
                Ui.Err($"El número debe estar entre {min} y {max}.");
            }
        }

        private static int? PromptIndexFromSetOrBack(string msg, IEnumerable<int> validIndices)
        {
            var set = new HashSet<int>(validIndices);
            while (true)
            {
                Console.Write($"{msg} (b = Volver): ");
                var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
                if (s == "b") return null;
                if (int.TryParse(s, out var n) && set.Contains(n)) return n;
                Ui.Err($"Índice no válido. Válidos: {string.Join(", ", set.OrderBy(x => x))} o 'b' para volver.");
            }
        }

        // ==================== Acciones ====================

        private static bool PlayOneCard(int currentIndex, List<Player> players, Deck deck, GameMode mode, bool modeEpidemic, ref bool playedSecondOpinionExtra)
        {
            var p = players[currentIndex];
            if (p.Hand.Count == 0) { Ui.Warn("No tienes cartas."); return false; }

            while (true)
            {
                Ui.Action("Elige la carta a jugar (por índice) o vuelve con [b]:");
                for (int i = 0; i < p.Hand.Count; i++) Console.WriteLine($"  [{i}] {Ui.CardLabel(p.Hand[i])}");
                var idx = PromptIndexFromSetOrBack("Índice", Enumerable.Range(0, p.Hand.Count));
                if (idx is null) return false;

                var card = p.Hand[idx.Value];

                switch (card.Kind)
                {
                    case CardKind.Organ:
                    case CardKind.OrganBionic:
                        if (!PlayOrgan(p, card)) { continue; }
                        deck.Discard(card);
                        p.Hand.RemoveAt(idx.Value);
                        return true;

                    case CardKind.OrganMutant:
                        if (!PlayOrganMutant(p, deck)) { continue; }
                        deck.Discard(card);
                        p.Hand.RemoveAt(idx.Value);
                        return true;

                    case CardKind.Virus:
                    case CardKind.VirusEvolved:
                        if (!PlayVirus(currentIndex, players, deck, card, mode == GameMode.Evolution)) { continue; }
                        p.Hand.RemoveAt(idx.Value);
                        return true;

                    case CardKind.Medicine:
                    case CardKind.MedicineExperimental:
                        if (!PlayMedicine(currentIndex, players, deck, card, mode == GameMode.Evolution, modeEpidemic)) { continue; }
                        p.Hand.RemoveAt(idx.Value);
                        return true;

                    case CardKind.Treatment:
                        // Evolution: Segunda Opinión se maneja con jugada adicional
                        if (card.Effect == TreatmentKind.SecondOpinion && mode == GameMode.Evolution && !playedSecondOpinionExtra)
                        {
                            if (!TreatSecondOpinion(currentIndex, players, deck, true, modeEpidemic, out bool willPlayOneNow)) { continue; }
                            deck.Discard(card);
                            p.Hand.RemoveAt(idx.Value);
                            if (willPlayOneNow)
                            {
                                players[currentIndex].DiscardLockedThisTurn = true;
                                playedSecondOpinionExtra = true;
                                var ok = PlayOneCard(currentIndex, players, deck, mode, modeEpidemic, ref playedSecondOpinionExtra);
                                return ok || true;
                            }
                            return true;
                        }
                        else
                        {
                            if (!PlayTreatment(currentIndex, players, deck, card, mode, modeEpidemic)) { continue; }
                            deck.Discard(card);
                            p.Hand.RemoveAt(idx.Value);
                            return true;
                        }
                }
            }
        }

        private static bool PlayOrgan(Player p, Card organCard)
        {
            if (organCard.Kind == CardKind.OrganBionic)
            {
                p.Body.Add(new OrganSlot(OrgColor.BionicGray));
                Ui.Ok("Has jugado un ÓRGANO BIÓNICO 🤖 (inmune a virus; no admite medicinas).");
                return true;
            }

            if (organCard.Color != OrgColor.Multicolor && p.HasOrganColor(organCard.Color))
            {
                Ui.Err("Carta no válida: ya tienes ese color de órgano. No se puede duplicar color (excepto multicolor).");
                return false;
            }
            p.Body.Add(new OrganSlot(organCard.Color));
            Ui.Ok($"Has jugado un órgano {Ui.Colorize(Ui.ColorName(organCard.Color), Ui.ColorOf(organCard.Color))}.");
            return true;
        }

        private static bool PlayOrganMutant(Player p, Deck deck)
        {
            if (p.Body.Count == 0)
            {
                Ui.Err("Para jugar el ÓRGANO MUTANTE debes reemplazar uno tuyo (no tienes órganos).");
                return false;
            }
            Ui.Action("Elige el órgano que DESCARTAS para reemplazar por el MUTANTE:");
            for (int i = 0; i < p.Body.Count; i++)
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(p.Body[i].Color), Ui.ColorOf(p.Body[i].Color))}  {Ui.OrganStatus(p.Body[i])}");
            var idx = PromptIndexFromSetOrBack("Índice", Enumerable.Range(0, p.Body.Count));
            if (idx is null) return false;

            var outOrg = p.Body[idx.Value];
            var virus = outOrg.DetachVirus();
            if (virus is not null) deck.Discard(virus);
            p.Body.RemoveAt(idx.Value);

            p.Body.Add(new OrganSlot(OrgColor.Orange));
            Ui.Ok("🟠 Reemplazaste por el ÓRGANO MUTANTE (cuenta como órgano extra; lo afectan multicolor y tratamientos).");
            return true;
        }

        private static bool DiscardAny(Player p, Deck deck)
        {
            if (p.DiscardLockedThisTurn)
            {
                Ui.Err("No puedes descartar este turno (regla de 🧠 Second Opinion).");
                return false;
            }

            if (p.Hand.Count == 0) { Ui.Warn("No tienes cartas para descartar."); return false; }

            Ui.Action("Escribe índices separados por espacio (vacío o 'b' para volver).");
            for (int i = 0; i < p.Hand.Count; i++) Console.WriteLine($"  [{i}] {Ui.CardLabel(p.Hand[i])}");

            while (true)
            {
                var line = (Console.ReadLine() ?? "").Trim();
                if (string.IsNullOrEmpty(line) || line.ToLowerInvariant() == "b")
                {
                    Ui.Info("Descartar cancelado.");
                    return false;
                }

                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.All(s => int.TryParse(s, out var k) && k >= 0 && k < p.Hand.Count))
                {
                    foreach (var i in parts.Select(int.Parse).Distinct().OrderByDescending(x => x))
                    {
                        deck.Discard(p.Hand[i]); p.Hand.RemoveAt(i);
                    }
                    Ui.Ok("Cartas descartadas.");
                    return true;
                }
                Ui.Err("Entrada inválida. Escribe índices válidos separados por espacio, o 'b' para volver.");
            }
        }

        // ---------- Helpers Traje (Evolution) ----------
        private static bool MaybeProtectionSuitCancelsTarget(ref int? targetIndex, List<Player> players, int currentIndex, Card actingCard, ref bool suitAlreadyUsed)
        {
            var target = targetIndex is null ? null : players[targetIndex.Value];
            if (targetIndex is null) return false;
            if (suitAlreadyUsed) return false;

            int suitIdx = target!.Hand.FindIndex(c => c.Kind == CardKind.Treatment && c.Effect == TreatmentKind.ProtectionSuit);
            if (suitIdx < 0) return false;

            Ui.Action($"{target.Name}, tienes 🧥 Traje de protección. ¿Usarlo para anular el objetivo sobre ti? [s/n]");
            if ((Console.ReadLine() ?? "").Trim().ToLowerInvariant() != "s") return false;

            var suit = target.Hand[suitIdx];
            target.Hand.RemoveAt(suitIdx);
            target.StartNextTurnMinusOne = true;
            suitAlreadyUsed = true;

            Ui.Ok($"{target.Name} usa 🧥 Traje de protección: anula el objetivo sobre sí. Empezará su próximo turno con una carta menos.");
            return true;
        }

        private static bool MaybeUseProtectionAgainstGlobal(Player pl)
        {
            int suitIdx = pl.Hand.FindIndex(c => c.Kind == CardKind.Treatment && c.Effect == TreatmentKind.ProtectionSuit);
            if (suitIdx < 0) return false;

            Ui.Action($"{pl.Name}, puedes usar 🧥 Traje de protección para EXCEPTUARTE de este efecto global. ¿Usarlo? [s/n]");
            if ((Console.ReadLine() ?? "").Trim().ToLowerInvariant() != "s") return false;

            pl.StartNextTurnMinusOne = true;
            pl.Hand.RemoveAt(suitIdx);
            Ui.Ok($"{pl.Name} usa 🧥 Traje de protección y queda exceptuado. Empezará su próximo turno con 1 carta menos.");
            return true;
        }

        // ---------- Virus ----------
        private static bool PlayVirus(int currentIndex, List<Player> players, Deck deck, Card virusCard, bool evolutionActive)
        {
            bool isEvolved = (virusCard.Kind == CardKind.VirusEvolved);

            Ui.Action($"🦠 {(isEvolved ? "VIRUS EVOLUCIONADO" : "VIRUS")}: elige jugador objetivo (o 'b' para volver).");
            var targetIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador objetivo");
            if (targetIndex is null) return false;

            bool suitAlreadyUsed = false;
            if (evolutionActive && MaybeProtectionSuitCancelsTarget(ref targetIndex, players, currentIndex, virusCard, ref suitAlreadyUsed))
            {
                targetIndex = SelectPlayerTargetOrBack(players, currentIndex, "Nuevo jugador objetivo (o 'b' para cancelar)");
                if (targetIndex is null) { deck.Discard(virusCard); Ui.Info("La carta se descarta al no existir objetivo válido."); return true; }
                if (targetIndex.Value == currentIndex) suitAlreadyUsed = true;
            }

            var target = players[targetIndex.Value];
            var validOrgans = Enumerable.Range(0, target.Body.Count)
                                        .Where(i => target.Body[i].Matches(virusCard.Color))
                                        .ToList();
            if (validOrgans.Count == 0)
            {
                Ui.Err("No válido: ese jugador no tiene órganos compatibles con el color del virus.");
                deck.Discard(virusCard);
                return true;
            }

            Ui.Action("Órganos compatibles en el objetivo:");
            foreach (var i in validOrgans)
            {
                var o = target.Body[i];
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(o.Color), Ui.ColorOf(o.Color))}  {Ui.OrganStatus(o)}");
            }

            var organIdx = PromptIndexFromSetOrBack("Índice de órgano a infectar", validOrgans);
            if (organIdx is null) return false;

            var organ = target.Body[organIdx.Value];

            // Segundo virus → extirpa
            if (organ.VirusCount > 0)
            {
                var prevVirus = organ.PopAttachedVirusForExtirpate();
                target.Body.RemoveAt(organIdx.Value);
                if (prevVirus is not null) deck.Discard(prevVirus);
                deck.Discard(virusCard);
                Ui.Warn("💥 Segundo virus: el órgano se destruye y ambas cartas de virus van al descarte.");
                return true;
            }

            // Evolved destruye vacuna (si Evolution activa)
            if (isEvolved && organ.TryDestroyVaccineWithEvolved())
            {
                Ui.Info("🧨 Virus EVOLUCIONADO destruye la vacuna del órgano.");
                deck.Discard(virusCard);
                return true;
            }
            
            // Si el órgano tiene una vacuna básica, el virus del mismo color la destruye:
            // ambas cartas se van al descarte y el órgano queda sano.
            if (organ.Shield == OrganShield.Vaccinated1)
            {
                organ.DestroyVaccineIfAny();       // quita la vacuna
                deck.Discard(virusCard);           // el virus usado va al descarte
                Ui.Ok("🧪 La vacuna y el virus se ANULAN. El órgano queda sano (sin vacuna).");
                return true;                       // no se llega a infectar
            }

            organ.AttachVirus(virusCard, isEvolved);
            Ui.Info(isEvolved
                ? "🦠 El órgano queda infectado por ⚡ virus EVOLUCIONADO."
                : "🦠 El órgano queda infectado (1 virus).");
            return true;
        }

        // ---------- Medicina ----------
        private static bool PlayMedicine(int currentIndex, List<Player> players, Deck deck, Card medCard, bool evolutionActive, bool modeEpidemic)
        {
            bool isExperimental = medCard.Kind == CardKind.MedicineExperimental;

            Ui.Action($"{(isExperimental ? "💊 MEDICINA EXP." : "💊 MEDICINA")}: elige a qué jugador aplicar (o 'b' para volver).");
            var targetIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador objetivo");
            if (targetIndex is null) return false;

            var target = players[targetIndex.Value];
            var validOrgans = Enumerable.Range(0, target.Body.Count)
                                        .Where(i => target.Body[i].Matches(medCard.Color) || medCard.Color == OrgColor.Multicolor)
                                        .ToList();
            if (validOrgans.Count == 0)
            {
                Ui.Err("No válido: el jugador objetivo no tiene órganos compatibles para esta medicina.");
                return false;
            }

            Ui.Action("Órganos compatibles en el objetivo:");
            foreach (var i in validOrgans)
            {
                var o = target.Body[i];
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(o.Color), Ui.ColorOf(o.Color))}  {Ui.OrganStatus(o)}");
            }

            var organIdx = PromptIndexFromSetOrBack("Índice de órgano a tratar", validOrgans);
            if (organIdx is null) return false;

            var organ = target.Body[organIdx.Value];

            if (!isExperimental)
            {
                // Guardamos estado previo para detectar VACUNAR/INMUNIZAR
                var shieldBefore = organ.Shield;

                var result = organ.ApplyBasicMedicine(out bool cured);
                Ui.Info(result);

                // Si curó, ya estaba OK:
                if (cured)
                {
                    //var v = organ.DetachVirus();
                    //if (v is not null) deck.Discard(v);
                    // Truco o Trato: CURAR a otro jugador -> pasa la carta
                    if (targetIndex.Value != currentIndex)
                        MaybePassTrickOrTreat(players[currentIndex], players[targetIndex.Value], "curar");
                }
                else
                {
                    // No curó: puede haber VACUNA nueva o pasar a INMUNE con la 2ª vacuna
                    var shieldAfter = organ.Shield;
                    bool vaccinatedNow = (shieldBefore == OrganShield.None && shieldAfter == OrganShield.Vaccinated1);
                    bool immuneNow     = (shieldBefore != OrganShield.Immune && shieldAfter == OrganShield.Immune);

                    if (targetIndex.Value != currentIndex && (vaccinatedNow || immuneNow))
                    {
                        string motivo = immuneNow ? "inmunizar" : "vacunar";
                        MaybePassTrickOrTreat(players[currentIndex], players[targetIndex.Value], motivo);
                    }
                }

                deck.Discard(medCard);
                return true;

            }

            // Experimental
            if (!organ.IsHealthy)
            {
                var v = organ.DetachVirus();
                Ui.Ok("💊 Experimental cura la infección.");
                if (evolutionActive && modeEpidemic && v is not null)
                    deck.RetireToQuarantine(v);
                else if (v is not null)
                    deck.Discard(v);

                deck.Discard(medCard);
                MaybePassTrickOrTreat(players[currentIndex], players[targetIndex.Value], "curar");
                return true;
            }
            else if (organ.CanImmunizeWithExperimental())
            {
                organ.SetImmuneDirect();
                Ui.Ok("🛡️ Experimental sobre órgano vacunado → INMUNE.");
                deck.Discard(medCard);
                MaybePassTrickOrTreat(players[currentIndex], players[targetIndex.Value], "inmunizar");
                return true;
            }
            else if (organ.CanSuperImmunize())
            {
                organ.SetImmuneDirect();
                Ui.Ok("🛡️ Experimental (superinmuniza) → INMUNE directamente.");
                deck.Discard(medCard);
                MaybePassTrickOrTreat(players[currentIndex], players[targetIndex.Value], "inmunizar");
                return true;
            }
            else
            {
                Ui.Err("Esta medicina experimental no puede aplicarse aquí (biónico o ya inmune).");
                return false;
            }
        }

        // ---------- Tratamientos ----------
        private static bool PlayTreatment(int currentIndex, List<Player> players, Deck deck, Card tCard, GameMode mode, bool modeEpidemic)
        {
            Ui.Action($"🧪 {Ui.B("TRATAMIENTO")}: {tCard.Effect}");

            bool executed = tCard.Effect switch
            {
                // Base
                TreatmentKind.Transplant   => TreatTransplant(currentIndex, players),
                TreatmentKind.OrganThief   => TreatOrganThief(currentIndex, players),
                TreatmentKind.Contagion    => TreatContagion(currentIndex, players),
                TreatmentKind.LatexGlove   => TreatLatexGlove(currentIndex, players, deck, mode == GameMode.Evolution),
                TreatmentKind.MedicalError => TreatMedicalError(currentIndex, players),

                // Evolution
                TreatmentKind.HoursExtra     => TreatHoursExtra(currentIndex, players, deck, mode == GameMode.Evolution, modeEpidemic),
                TreatmentKind.SecondOpinion  => false, // se maneja en PlayOneCard
                TreatmentKind.ProtectionSuit => false, // se juega como interrupción
                TreatmentKind.Quarantine     => TreatQuarantine(currentIndex, players, deck),

                // Halloween
                TreatmentKind.ColorThiefRed    => TreatColorThief(currentIndex, players, OrgColor.Red),
                TreatmentKind.ColorThiefBlue   => TreatColorThief(currentIndex, players, OrgColor.Blue),
                TreatmentKind.ColorThiefGreen  => TreatColorThief(currentIndex, players, OrgColor.Green),
                TreatmentKind.ColorThiefYellow => TreatColorThief(currentIndex, players, OrgColor.Yellow),

                TreatmentKind.AlienTransplant  => TreatAlienTransplant(currentIndex, players),
                TreatmentKind.AlienTransplant2 => TreatAlienTransplant(currentIndex, players),

                TreatmentKind.Apparition       => TreatApparition(currentIndex, players, deck),

                TreatmentKind.FailedExperiment  => TreatFailedExperiment(currentIndex, players, deck),
                TreatmentKind.FailedExperiment2 => TreatFailedExperiment(currentIndex, players, deck),

                TreatmentKind.TrickOrTreat     => TreatTrickOrTreat(currentIndex, players),
                TreatmentKind.BodySwap         => TreatBodySwap(currentIndex, players),

                _ => false
            };

            return executed;
        }

        // TRANSPLANTE (Base, restringe inmune/biónico)
        private static bool TreatTransplant(int currentIndex, List<Player> players)
        {
            Ui.Info("🔁 TRANSPLANTE (base): intercambia 2 órganos (no INMUNES/BIÓNICOS; sin duplicar colores).");

            var aIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador A");
            if (aIndex is null) return false;
            if (players[aIndex.Value].Body.Count == 0) { Ui.Err("No válido: Jugador A no tiene órganos."); return false; }

            var bIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador B");
            if (bIndex is null) return false;
            if (players[bIndex.Value].Body.Count == 0) { Ui.Err("No válido: Jugador B no tiene órganos."); return false; }

            Ui.Info("Elige órgano de A (b = Volver):");
            var aOrgIdx = PromptIndexFromSetOrBack("Org(A)", Enumerable.Range(0, players[aIndex.Value].Body.Count));
            if (aOrgIdx is null) return false;

            Ui.Info("Elige órgano de B (b = Volver):");
            var bOrgIdx = PromptIndexFromSetOrBack("Org(B)", Enumerable.Range(0, players[bIndex.Value].Body.Count));
            if (bOrgIdx is null) return false;

            var aOrg = players[aIndex.Value].Body[aOrgIdx.Value];
            var bOrg = players[bIndex.Value].Body[bOrgIdx.Value];

            if (aOrg.IsImmune || bOrg.IsImmune) { Ui.Err("No válido: no puedes intercambiar órganos INMUNES."); return false; }
            if (aOrg.IsBionic || bOrg.IsBionic) { Ui.Err("No válido: no puedes intercambiar el órgano BIÓNICO."); return false; }

            bool aDup = aOrg.Color != OrgColor.Multicolor && players[bIndex.Value].Body.Any(o => o != bOrg && o.Color == aOrg.Color);
            bool bDup = bOrg.Color != OrgColor.Multicolor && players[aIndex.Value].Body.Any(o => o != aOrg && o.Color == bOrg.Color);
            if (aDup || bDup) { Ui.Err("No se puede intercambiar: produciría colores duplicados."); return false; }

            players[aIndex.Value].Body[aOrgIdx.Value] = bOrg;
            players[bIndex.Value].Body[bOrgIdx.Value] = aOrg;

            Ui.Ok($"Transplante realizado: {players[aIndex.Value].Name} ⇄ {players[bIndex.Value].Name}.");
            return true;
        }

        // LADRÓN (Base)
        private static bool TreatOrganThief(int currentIndex, List<Player> players)
        {
            Ui.Info("🫰 LADRÓN DE ÓRGANOS: roba un órgano ajeno (no INMUNE/BIÓNICO y sin duplicar color en ti).");

            var victimIndex = SelectPlayerTargetOrBack(players, currentIndex, "Víctima");
            if (victimIndex is null) return false;
            var victim = players[victimIndex.Value];

            var thief = players[currentIndex];
            var valid = Enumerable.Range(0, victim.Body.Count)
                                  .Where(i => !victim.Body[i].IsImmune &&
                                              !victim.Body[i].IsBionic &&
                                              (victim.Body[i].Color == OrgColor.Multicolor ||
                                               !thief.HasOrganColor(victim.Body[i].Color)))
                                  .ToList();
            if (valid.Count == 0) { Ui.Err("No válido: ningún órgano puede ser robado (duplicaría color, o es inmune/biónico)."); return false; }

            foreach (var i in valid)
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(victim.Body[i].Color), Ui.ColorOf(victim.Body[i].Color))}  {Ui.OrganStatus(victim.Body[i])}");

            var orgIdx = PromptIndexFromSetOrBack("Índice de órgano a robar", valid);
            if (orgIdx is null) return false;

            var organ = victim.Body[orgIdx.Value];
            victim.Body.RemoveAt(orgIdx.Value);
            thief.Body.Add(organ);
            Ui.Ok($"Has robado un órgano {Ui.Colorize(Ui.ColorName(organ.Color), Ui.ColorOf(organ.Color))} a {victim.Name}.");
            return true;
        }

        // CONTAGIO (Base)
        private static bool TreatContagion(int currentIndex, List<Player> players)
        {
            Ui.Info("🦠 CONTAGIO: mueve virus desde TUS órganos infectados hacia órganos LIBRES de otros jugadores.");

            var me = players[currentIndex];
            var myInfectedIdx = Enumerable.Range(0, me.Body.Count).Where(i => me.Body[i].IsHealthy == false).ToList();
            if (myInfectedIdx.Count == 0) { Ui.Err("No válido: no tienes órganos infectados para contagiar."); return false; }

            var dests = players.SelectMany((pl, pi) =>
                            pi == currentIndex ? Enumerable.Empty<(int pi, int oi, OrganSlot o)>() :
                            pl.Body.Select((o, oi) => (pi, oi, o)))
                        .Where(t => t.o.IsHealthy && t.o.Shield == OrganShield.None)
                        .ToList();
            if (dests.Count == 0) { Ui.Err("No válido: no hay órganos libres en otros jugadores."); return false; }

            while (true)
            {
                myInfectedIdx = Enumerable.Range(0, me.Body.Count).Where(i => me.Body[i].IsHealthy == false).ToList();
                if (myInfectedIdx.Count == 0) break;

                Ui.Action("Tus órganos infectados:");
                foreach (var i in myInfectedIdx)
                    Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(me.Body[i].Color), Ui.ColorOf(me.Body[i].Color))}  {Ui.OrganStatus(me.Body[i])}");

                var srcIdx = PromptIndexFromSetOrBack("Elige órgano fuente para contagiar", myInfectedIdx);
                if (srcIdx is null) break;
                var srcOrg = me.Body[srcIdx.Value];

                var compatibles = dests.Where(d => d.o.Matches(srcOrg.Color)).ToList();
                if (compatibles.Count == 0) { Ui.Warn("No hay destinos libres compatibles para ese color."); continue; }

                Ui.Action("Destinos libres compatibles (pi:oi):");
                foreach (var (pi, oi, o) in compatibles)
                    Console.WriteLine($"  [{pi}:{oi}] {players[pi].Name} {Ui.Colorize(Ui.ColorName(o.Color), Ui.ColorOf(o.Color))}");

                var dstPi = PromptIntInRange("Jugador destino (pi): ", 0, players.Count - 1);
                if (dstPi == currentIndex) { Ui.Err("El destino debe ser de otro jugador."); continue; }
                var dstValidOi = Enumerable.Range(0, players[dstPi].Body.Count)
                                           .Where(oi => players[dstPi].Body[oi].IsHealthy &&
                                                        players[dstPi].Body[oi].Shield == OrganShield.None &&
                                                        players[dstPi].Body[oi].Matches(srcOrg.Color));
                var dstOi = PromptIndexFromSetOrBack("Órgano destino (oi)", dstValidOi);
                if (dstOi is null) continue;

                var movedVirusWasEvolved = me.Body[srcIdx.Value].EvolvedInfection;
                me.Body[srcIdx.Value].RemoveOneVirusIfAny();
                players[dstPi].Body[dstOi.Value].SetOneVirus(movedVirusWasEvolved ? VirusKind.Evolved : VirusKind.Basic, null);
                Ui.Info("Contagio aplicado: la infección se trasladó al destino.");

                dests = players.SelectMany((pl, pi) =>
                                pi == currentIndex ? Enumerable.Empty<(int pi, int oi, OrganSlot o)>() :
                                pl.Body.Select((o, oi) => (pi, oi, o)))
                            .Where(t => t.o.IsHealthy && t.o.Shield == OrganShield.None)
                            .ToList();

                if (myInfectedIdx.Count == 0 || dests.Count == 0) break;
            }

            return true;
        }

        // GUANTE (Base + Traje Evolution)
        private static bool TreatLatexGlove(int currentIndex, List<Player> players, Deck deck, bool evolutionActive)
        {
            Ui.Info("🧤 GUANTE DE LÁTEX: todos los demás descartan su mano y perderán su siguiente turno.");
            for (int i = 0; i < players.Count; i++)
            {
                if (i == currentIndex) continue;
                var pl = players[i];

                if (evolutionActive && MaybeUseProtectionAgainstGlobal(pl))
                {
                    continue;
                }

                foreach (var c in pl.Hand) deck.Discard(c);
                pl.Hand.Clear();
                pl.TurnsToSkipDrawOnly++;
                Ui.Warn($"{pl.Name} descarta su mano y perderá su próximo turno.");
            }

            return true;
        }

        // ERROR MÉDICO (Base)
        private static bool TreatMedicalError(int currentIndex, List<Player> players)
        {
            Ui.Info("💥 ERROR MÉDICO: intercambia TODO tu cuerpo por el de otro jugador (incluye virus, vacunas e inmunes).");

            var otherIdx = SelectPlayerTargetOrBack(players, currentIndex, "Jugador con quien intercambiar");
            if (otherIdx is null) return false;

            var me = players[currentIndex];
            var other = players[otherIdx.Value];

            var tmp = me.Body.ToList();
            me.Body.Clear();   me.Body.AddRange(other.Body);
            other.Body.Clear(); other.Body.AddRange(tmp);

            Ui.Ok($"Intercambiaste el cuerpo completo con {other.Name}.");
            return true;
        }

        // HORAS EXTRA (Evolution)
        private static bool TreatHoursExtra(int currentIndex, List<Player> players, Deck deck, bool evolutionActive, bool modeEpidemic)
        {
            var me = players[currentIndex];
            Ui.Info("⏱️ HORAS EXTRA: debes jugar las OTRAS DOS cartas de tu mano ahora mismo (si puedes).");

            int plays = 0;
            bool dummy = false;
            while (me.Hand.Count > 0 && plays < 2)
            {
                bool done = PlayOneCard(currentIndex, players, deck, evolutionActive ? GameMode.Evolution : GameMode.Base, modeEpidemic, ref dummy);
                plays++;
                if (!done) break;
            }
            Ui.Info("Terminan las HORAS EXTRA. Robas hasta 3 al final de tu turno como siempre.");
            return true;
        }

        // SEGUNDA OPINIÓN (Evolution)
        private static bool TreatSecondOpinion(int currentIndex, List<Player> players, Deck deck, bool evolutionActive, bool modeEpidemic, out bool willPlayOneNow)
        {
            willPlayOneNow = false;
            var me = players[currentIndex];
            Ui.Info("🧠 SECOND OPINION: intercambia tu mano con otro jugador; puedes jugar 1 de las cartas recibidas (no puedes descartar este turno).");

            var otherIdx = SelectPlayerTargetOrBack(players, currentIndex, "Jugador para intercambiar mano");
            if (otherIdx is null) return false;
            var other = players[otherIdx.Value];

            var tmp = me.Hand.ToList(); me.Hand.Clear(); me.Hand.AddRange(other.Hand);
            other.Hand.Clear(); other.Hand.AddRange(tmp);

            Ui.Ok($"Intercambiaste tu mano con {other.Name}. Puedes jugar UNA de las cartas recibidas ahora.");
            other.StartWithTwoNextTurn++;

            me.DiscardLockedThisTurn = true;

            if (me.Hand.Count == 0) { Ui.Warn("No tienes cartas tras el intercambio."); return true; }

            Ui.Action("Selecciona UNA carta para jugar ahora (o 'b' para omitir).");
            for (int i = 0; i < me.Hand.Count; i++) Console.WriteLine($"  [{i}] {Ui.CardLabel(me.Hand[i])}");
            var idx = PromptIndexFromSetOrBack("Índice", Enumerable.Range(0, me.Hand.Count));
            if (idx is null) return true;

            willPlayOneNow = true;
            return true;
        }

        // CUARENTENA (Evolution)
        private static bool TreatQuarantine(int currentIndex, List<Player> players, Deck deck)
        {
            Ui.Info("🧼 CUARENTENA: cura un virus (básico o evolucionado) y retíralo del juego.");
            var victimIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador a tratar");
            if (victimIndex is null) return false;
            var victim = players[victimIndex.Value];

            var infected = Enumerable.Range(0, victim.Body.Count).Where(i => victim.Body[i].IsHealthy == false).ToList();
            if (infected.Count == 0) { Ui.Err("Ese jugador no tiene órganos infectados."); return false; }

            Ui.Action("Elige órgano infectado:");
            foreach (var i in infected)
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(victim.Body[i].Color), Ui.ColorOf(victim.Body[i].Color))}  {Ui.OrganStatus(victim.Body[i])}");
            var idx = PromptIndexFromSetOrBack("Índice", infected);
            if (idx is null) return false;

            var v = victim.Body[idx.Value].DetachVirus();
            if (v is not null) deck.RetireToQuarantine(v);
            Ui.Ok("El virus ha sido curado y enviado a CUARENTENA (fuera de la partida).");
            return true;
        }

        // ---------- Halloween ----------

        // LADRÓN DE COLORES (puede robar INMUNES y MULTICOLOR)
        private static bool TreatColorThief(int currentIndex, List<Player> players, OrgColor color)
        {
            Ui.Info($"🫰 LADRÓN DE COLORES ({Ui.ColorName(color)}): roba un órgano del color indicado (sano, vacunado, infectado o incluso INMUNIZADO).");

            var victimIndex = SelectPlayerTargetOrBack(players, currentIndex, "Víctima");
            if (victimIndex is null) return false;
            var victim = players[victimIndex.Value];

            var thief = players[currentIndex];

            var valid = Enumerable.Range(0, victim.Body.Count)
                                  .Where(i =>
                                         (victim.Body[i].Color == color || victim.Body[i].Color == OrgColor.Multicolor)
                                         && (victim.Body[i].Color == OrgColor.Multicolor || !thief.HasOrganColor(victim.Body[i].Color)))
                                  .ToList();

            if (valid.Count == 0) { Ui.Err("No hay órganos de ese color que puedas robar sin duplicar en tu cuerpo."); return false; }

            foreach (var i in valid)
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(victim.Body[i].Color), Ui.ColorOf(victim.Body[i].Color))}  {Ui.OrganStatus(victim.Body[i])}");

            var orgIdx = PromptIndexFromSetOrBack("Índice de órgano a robar", valid);
            if (orgIdx is null) return false;

            var organ = victim.Body[orgIdx.Value];
            victim.Body.RemoveAt(orgIdx.Value);
            thief.Body.Add(organ);
            Ui.Ok($"Robaste un órgano {Ui.Colorize(Ui.ColorName(organ.Color), Ui.ColorOf(organ.Color))} a {victim.Name}.");
            return true;
        }

        // TRASPLANTE ALIENÍGENA (permite INMUNES)
        private static bool TreatAlienTransplant(int currentIndex, List<Player> players)
        {
            Ui.Info("👽 TRASPLANTE ALIENÍGENA: intercambia 2 órganos (pueden estar INMUNIZADOS; sin duplicar colores).");

            var aIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador A");
            if (aIndex is null) return false;
            if (players[aIndex.Value].Body.Count == 0) { Ui.Err("No válido: Jugador A no tiene órganos."); return false; }

            var bIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador B");
            if (bIndex is null) return false;
            if (players[bIndex.Value].Body.Count == 0) { Ui.Err("No válido: Jugador B no tiene órganos."); return false; }

            Ui.Info("Elige órgano de A (b = Volver):");
            var aOrgIdx = PromptIndexFromSetOrBack("Org(A)", Enumerable.Range(0, players[aIndex.Value].Body.Count));
            if (aOrgIdx is null) return false;

            Ui.Info("Elige órgano de B (b = Volver):");
            var bOrgIdx = PromptIndexFromSetOrBack("Org(B)", Enumerable.Range(0, players[bIndex.Value].Body.Count));
            if (bOrgIdx is null) return false;

            var aOrg = players[aIndex.Value].Body[aOrgIdx.Value];
            var bOrg = players[bIndex.Value].Body[bOrgIdx.Value];

            // Se permiten inmunes, pero NO duplicar color
            bool aDup = aOrg.Color != OrgColor.Multicolor && players[bIndex.Value].Body.Any(o => o != bOrg && o.Color == aOrg.Color);
            bool bDup = bOrg.Color != OrgColor.Multicolor && players[aIndex.Value].Body.Any(o => o != aOrg && o.Color == bOrg.Color);
            if (aDup || bDup) { Ui.Err("No se puede intercambiar: produciría colores duplicados."); return false; }

            players[aIndex.Value].Body[aOrgIdx.Value] = bOrg;
            players[bIndex.Value].Body[bOrgIdx.Value] = aOrg;

            Ui.Ok($"Trasplante alienígena realizado: {players[aIndex.Value].Name} ⇄ {players[bIndex.Value].Name}.");
            return true;
        }

        // APARICIÓN
        private static bool TreatApparition(int currentIndex, List<Player> players, Deck deck)
        {
            if (deck.DiscardCount == 0)
            {
                Ui.Err("No puedes usar APARICIÓN: no hay cartas en el descarte.");
                return false;
            }

            var top = deck.PopDiscardTopOrNull();
            if (top is null) { Ui.Err("No hay carta válida en el descarte."); return false; }

            // Aparición va al descarte ocupando su lugar
            deck.PushToDiscard(Card.Treatment(TreatmentKind.Apparition));

            Ui.Ok($"👻 APARICIÓN tomó la carta superior del descarte: {Ui.CardLabel(top)}");
            var me = players[currentIndex];

            // Decidir: jugar ya, o añadir a mano
            var playNow = PromptOption("¿Quieres JUGARLA ahora? [s/n]: ", new[] { "s", "n" }) == "s";
            if (!playNow)
            {
                me.Hand.Add(top);
                Ui.Info("La guardas en tu mano.");
                return true;
            }

            // Jugar inmediatamente
            me.Hand.Add(top);
            bool dummy = false;
            var okPlay = PlayOneCard(currentIndex, players, deck, GameMode.Halloween, false, ref dummy);
            return okPlay || true;
        }

        // EXPERIMENTO FALLIDO
        private static bool TreatFailedExperiment(int currentIndex, List<Player> players, Deck deck)
        {
            Ui.Info("🧪 EXPERIMENTO FALLIDO: solo sobre órgano INFECTADO o VACUNADO. Elige: [curar / eliminar medicina / extirpar órgano / inmunizar órgano].");

            var targetIndex = SelectPlayerTargetOrBack(players, currentIndex, "Jugador objetivo");
            if (targetIndex is null) return false;

            var target = players[targetIndex.Value];
            var valid = Enumerable.Range(0, target.Body.Count)
                                  .Where(i => !target.Body[i].IsBionic && !target.Body[i].IsMutant &&
                                              (!target.Body[i].IsHealthy || target.Body[i].Shield == OrganShield.Vaccinated1))
                                  .ToList();
            if (valid.Count == 0) { Ui.Err("No hay órgano infectado o vacunado para aplicar el experimento."); return false; }

            foreach (var i in valid)
                Console.WriteLine($"  Org[{i}] {Ui.Colorize(Ui.ColorName(target.Body[i].Color), Ui.ColorOf(target.Body[i].Color))}  {Ui.OrganStatus(target.Body[i])}");

            var oi = PromptIndexFromSetOrBack("Índice de órgano objetivo", valid);
            if (oi is null) return false;

            var choice = PromptOption("Elige efecto [c = curar | e = eliminar medicina | x = extirpar | i = inmunizar]: ",
                                      new[] { "c", "e", "x", "i" });

            var organ = target.Body[oi.Value];

            switch (choice)
            {
                case "c":
                {
                    if (organ.VirusCount == 0) { Ui.Err("Ese órgano no está infectado."); return false; }
                    var v = organ.DetachVirus();
                    if (v is not null) deck.Discard(v);
                    Ui.Ok("Curaste el virus.");
                    if (targetIndex.Value != currentIndex) MaybePassTrickOrTreat(players[currentIndex], target, "curar");
                    break;
                }
                case "e":
                {
                    if (organ.Shield != OrganShield.Vaccinated1) { Ui.Err("Ese órgano no tiene una vacuna básica."); return false; }
                    organ.DestroyVaccineIfAny();
                    Ui.Ok("Eliminaste la medicina (vacuna).");
                    break;
                }
                case "x":
                {
                    var v = organ.PopAttachedVirusForExtirpate();
                    if (v is not null) deck.Discard(v);
                    target.Body.RemoveAt(oi.Value);
                    Ui.Ok("💥 Órgano EXTIRPADO.");
                    break;
                }
                case "i":
                {
                    organ.SetImmuneDirect();
                    Ui.Ok("🛡️ Órgano INMUNIZADO.");
                    if (targetIndex.Value != currentIndex) MaybePassTrickOrTreat(players[currentIndex], target, "inmunizar");
                    break;
                }
            }

            return true;
        }

        // TRUCO O TRATO
        private static bool TreatTrickOrTreat(int currentIndex, List<Player> players)
        {
            Ui.Info("🎃 TRUCO O TRATO: juega sobre el cuerpo de otro jugador. Mientras la tenga, NO puede ganar.");
            var idx = SelectPlayerTargetOrBack(players, currentIndex, "Jugador objetivo");
            if (idx is null) return false;
            if (idx.Value == currentIndex) { Ui.Err("No puedes jugar Truco o Trato sobre ti mismo."); return false; }

            players[idx.Value].TrickOrTreatCurse = true;
            Ui.Ok($"{players[idx.Value].Name} queda MALDITO con Truco o Trato.");
            return true;
        }

        // CAMBIO DE CUERPOS
        private static bool TreatBodySwap(int currentIndex, List<Player> players)
        {
            Ui.Info("🔀 CAMBIO DE CUERPOS: elige sentido (h = horario | a = antihorario).");
            var sense = PromptOption("Sentido [h/a]: ", new[] { "h", "a" });

            // Snapshot
            var bodies = players.Select(p => p.Body.ToList()).ToList();
            int n = players.Count;

            for (int i = 0; i < n; i++)
            {
                int from = sense == "h" ? (i + n - 1) % n : (i + 1) % n;
                players[i].Body.Clear();
                players[i].Body.AddRange(bodies[from]);
            }

            Ui.Ok("¡Todos los cuerpos han rotado!");
            return true;
        }

        // Transferencia automática de Truco o Trato
        private static void MaybePassTrickOrTreat(Player actor, Player other, string motivo)
        {
            if (!actor.TrickOrTreatCurse) return;

            actor.TrickOrTreatCurse = false;
            other.TrickOrTreatCurse = true;
            Ui.Warn($"🎃 Truco o Trato pasa de {actor.Name} a {other.Name} por {motivo} un órgano del otro jugador.");
        }

        // ---------- Selección de jugador ----------
        private static int? SelectPlayerTargetOrBack(List<Player> players, int currentIndex, string label)
        {
            Ui.Action("Jugadores:");
            for (int i = 0; i < players.Count; i++)
                Console.WriteLine(i == currentIndex
                    ? $"  [{i}] {players[i].Name} (Tú)"
                    : $"  [{i}] {players[i].Name}");

            while (true)
            {
                Console.Write($"{label} (índice, b = Volver): ");
                var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
                if (s == "b") return null;
                if (int.TryParse(s, out var idx) && idx >= 0 && idx < players.Count)
                    return idx;

                Ui.Err($"Entrada no válida. Escribe un índice entre 0 y {players.Count - 1} o 'b' para volver.");
            }
        }
    }
}
