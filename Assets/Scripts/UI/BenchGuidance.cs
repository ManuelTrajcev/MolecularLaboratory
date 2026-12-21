using MolecularLab.Interaction;
using MolecularLab.Managers;
using UnityEngine;

namespace MolecularLab.UI
{
    // Count active play since the last correct choice or transfer. Browsing and wrong
    // samples neither reset the clock nor prevent the hint from following the player.
    internal sealed class BenchGuidance
    {
        private const float Delay = 30f;
        private readonly BenchHud _hud;
        private readonly PeriodicTablePanel _table;
        private readonly BenchChemistry _bench;
        private readonly GuidanceBorder _action, _destination;
        private readonly RectTransform _sample, _chamber;
        private float _elapsed;
        private bool _running;

        private bool Prompting => _running && _elapsed >= Delay;

        internal BenchGuidance(BenchHud hud, PeriodicTablePanel table, BenchChemistry bench)
        {
            _hud = hud;
            _table = table;
            _bench = bench;
            // Frame the visible objects inside the larger hit areas on the reference illustration.
            _sample = BenchHud.Box(hud.Transfer.transform, "Prepared sample", 0, -23, 440, 224);
            _chamber = BenchHud.Box(hud.Surface, "Reaction Chamber guide", 547, 128, 502, 178);
            _action = GuidanceBorder.Create(hud.Surface);
            _destination = GuidanceBorder.Create(hud.Surface);
        }

        internal void Reset()
        {
            _elapsed = 0;
            Suspend();
        }

        internal void Suspend()
        {
            _running = false;
            _action.Hide();
            _destination.Hide();
        }

        internal void Tick(bool moving, bool paused)
        {
            if (paused || !Application.isFocused || Time.timeScale == 0 || SceneFadeManager.IsTransitioning ||
                _hud.Modal || _bench.Busy || _bench.Completed)
            {
                Suspend();
                return;
            }

            // Skip the first frame after resuming so background time never counts.
            if (_running) _elapsed += Time.unscaledDeltaTime;
            _running = true;
            if (!Prompting) return;

            if (_table.Visible)
            {
                _destination.Hide();
                _action.Show(_table.HintTarget);
            }
            else if (_hud.Make.isActiveAndEnabled)
            {
                _destination.Hide();
                _action.Show((RectTransform)_hud.Make.transform);
            }
            else if (_bench.Ready)
            {
                _destination.Show(_chamber);
                if (moving) _action.Hide();
                else
                {
                    bool single = _bench.Placed.Count == 1;
                    _sample.sizeDelta = single ? new Vector2(186, 186) : new Vector2(440, 224);
                    _sample.anchoredPosition = new Vector2(0, single ? -9 : 23);
                    _action.Show(_sample);
                }
            }
            else
            {
                _destination.Hide();
                _action.Show((RectTransform)_hud.Table.transform);
            }
        }
    }
}
