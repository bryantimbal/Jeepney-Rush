using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// The newer routes and the Signal #3 typhoon, at run time:
    /// <list type="bullet">
    /// <item>Intramuros / Vigan cobbles: the BATO-BATO meter (rushing shakes the riders, gentle driving earns tips).</item>
    /// <item>Vigan heritage zone: honking is rude (rating).</item>
    /// <item>Paoay sand: braking hard on drifted sand slides (longer stops, riders shaken).</item>
    /// <item>Bangui wind and typhoon gusts: change the SPEED only (the steering is never touched).</item>
    /// <item>Bicol lahar channel: don't stop inside it; Mayon ashfall: grey haze, longer braking.</item>
    /// <item>Quiapo crowds crossing: wait and they thank you; honk or push through and the rating drops.</item>
    /// <item>PABILI stalls: a rider asks you to stop for hopia / empanada / pili… a tip for stopping.</item>
    /// <item>Chinese New Year in Binondo: the dragon dance and ampaw.</item>
    /// <item>Typhoon: evacuees ride free (+BAYANI), wind gusts, debris on the road.</item>
    /// </list>
    /// </summary>
    public sealed partial class GameplaySession
    {
        private PabiliManager _pabili;
        private AshfallBanks _ash;
        private MayonBackdrop _mayon;
        private RouteSection _section;
        /// <summary>Speed factor from the wind (1 = none). Multiplies the target speed only.</summary>
        private float _routeSpeed = 1f;
        /// <summary>Brake strength factor (1 = normal): lower on ash or sand.</summary>
        private float _brakeGrip = 1f;
        private float _cobble, _cobbleGentle, _cobbleSayT, _sandT, _windShownT, _laharStillT, _crowdWaitT, _typhoonHudT, _ashSayT, _cnyT;
        private bool _inLahar, _laharFailed, _ashWarned, _typhoonWarned, _typhoonOn, _cnyShown;
        private int _evacuees, _bayaniCoins;
        private string _windLabel = "";

        private void SetupRoutes()
        {
            _section = RouteSection.None;
            _routeSpeed = _brakeGrip = 1f;
            _cobble = _cobbleGentle = _cobbleSayT = _sandT = _windShownT = _laharStillT = _crowdWaitT = _typhoonHudT = _ashSayT = _cnyT = 0f;
            _inLahar = _laharFailed = _ashWarned = _typhoonWarned = _typhoonOn = _cnyShown = false;
            _evacuees = _bayaniCoins = 0;
            _windLabel = "";
            _ash = AshfallBanks.Has(_env) ? new AshfallBanks(_seed, _env) : null;
            _weather.Ash = 0f;
            // the same road for everyone racing a ghost or playing a challenge: the calendar never changes it
            bool calendar = !Racing && !Challenge.HasValue;
            var today = PhilippineTime.Now;
            _director.CrowdScale = calendar ? RouteRules.CrowdScale(today.DayOfWeek) : 1f;
            _director.ChineseNewYear = calendar && ChineseNewYear.On(_env, today);
            if (_mayon == null && _env == EnvironmentKind.Bicol)
            {
                _mayon = new GameObject("Mayon").AddComponent<MayonBackdrop>();
                _mayon.transform.SetParent(transform, false);
            }
            if (_mayon != null) _mayon.Init(_camera.transform, _env == EnvironmentKind.Bicol);
        }

        private bool HasRiders => _passengers != null && _passengers.Route != null && _passengers.Route.Count > 0;

        private void TickRoutes(float dt, float wet)
        {
            _routeSpeed = 1f;
            _brakeGrip = 1f;
            if (_dying) { if (_mayon != null) _mayon.Tick(0f); return; }
            float w = _score.Distance, v = Mathf.Max(0f, _speed), baseV = Mathf.Max(1f, _difficulty.BaseSpeed * _jamCap);
            bool playing = Services.Game.State == GameState.Playing;

            // ---- typhoon (every route): gusts slow the jeepney, evacuees ride free
            _typhoonOn = TyphoonRules.On(wet);
            if (_typhoonOn)
            {
                float gust = TyphoonRules.Gust(w);
                _routeSpeed *= TyphoonRules.SpeedFactor(gust, Mathf.InverseLerp(TyphoonRules.Threshold, 1f, wet) * 0.5f + 0.5f);
                if (!_typhoonWarned && playing)
                {
                    _typhoonWarned = true;
                    Services.UI.Float("SIGNAL #3 · MAG-INGAT SA DAAN", UIManager.FloatKind.Big);
                    Services.UI.Float("LIBRE ANG SAKAY NG MGA LUMILIKAS · +BAYANI", UIManager.FloatKind.Info);
                }
                if ((_typhoonHudT -= dt) <= 0f) { _typhoonHudT = 0.5f; Services.UI.SetJam($"SIGNAL #3 · HANGIN {TyphoonRules.WindKmh(gust)} KM/H"); }
            }
            else if (_typhoonWarned)
            {
                _typhoonWarned = false;
                _typhoonHudT = 0f;
                Services.UI.SetJam("");
                if (_evacuees > 0) Services.UI.Float($"SALAMAT, BAYANI! {_evacuees} LUMIKAS NA LIGTAS", UIManager.FloatKind.Good);
            }

            if (_mayon != null) _mayon.Tick(_ash != null ? _ash.DensityAt(w) : 0f);
            if (!RouteSections.Has(_env)) return;

            // ---- section changes: a sign on the HUD
            var sec = RouteSections.At(_env, w);
            if (sec != _section)
            {
                _section = sec;
                if (playing && w > 5f)
                {
                    Services.UI.Float(RouteSections.Title(sec), UIManager.FloatKind.Big);
                    string hint = RouteSections.Hint(sec);
                    if (!string.IsNullOrEmpty(hint)) Services.UI.Float(hint, UIManager.FloatKind.Info);
                }
            }

            TickCobbles(dt, w, v, baseV);
            if (_sandT > 0f) { _sandT -= dt; _brakeGrip *= 1f - 0.5f * Mathf.Clamp01(_sandT); }

            // ---- Bangui: tailwind / headwind (speed and diesel only)
            float wind = RouteRules.WindAt(_env, w);
            if (wind != 0f)
            {
                _routeSpeed *= RouteRules.WindSpeedFactor(wind);
                string label = RouteRules.WindLabel(wind);
                if (label != _windLabel)
                {
                    _windLabel = label;
                    if (label.Length > 0 && (_windShownT -= dt) <= 0f) { _windShownT = 8f; Services.UI.Float(label, UIManager.FloatKind.Info); }
                }
            }
            else _windLabel = "";
            if (_windShownT > 0f) _windShownT -= dt;

            TickLahar(dt, w, v);
            TickAsh(dt, w);
            TickCrowds(dt, v);
            TickPabili(dt, v);
            if (_director.ChineseNewYear && !_cnyShown && _section == RouteSection.Binondo && playing)
            {
                _cnyShown = true;
                Services.UI.Float("KUNG HEI FAT CHOI! MASAYANG BAGONG TAON!", UIManager.FloatKind.Big);
            }
        }

        // ---------------------------------------------------------------- cobbles
        private void TickCobbles(float dt, float w, float v, float baseV)
        {
            if (!RouteRules.Cobbled(_env, w)) { _cobble = Mathf.MoveTowards(_cobble, 0f, dt * RouteRules.CobbleDrain); _cobbleGentle = 0f; return; }
            _cobble = RouteRules.CobbleMeter(_cobble, v, baseV, dt);
            if (v > 2f && RouteRules.CobbleGentle(v, baseV))
            {
                _cobbleGentle += v * dt;
                if (_cobbleGentle >= RouteRules.CobbleGentleTipEvery && HasRiders)
                {
                    _cobbleGentle = 0f;
                    _score.AddCoins(RouteRules.CobbleTipCoins);
                    Services.UI.Float($"DAHAN-DAHAN SA BATO · TIP +{RouteRules.CobbleTipCoins}", UIManager.FloatKind.Good);
                    Services.Audio.PlayCoin(1.05f);
                    Rate(RatingEvent.Smooth);
                }
            }
            else if (!RouteRules.CobbleGentle(v, baseV)) _cobbleGentle = Mathf.Max(0f, _cobbleGentle - v * dt);
            // a full BATO-BATO meter: everyone is rattled
            if (_cobble >= 0.999f && HasRiders && (_cobbleSayT -= dt) <= 0f)
            {
                _cobbleSayT = 9f;
                _cobble = 0.6f;
                _player.Bump(0.12f);
                _camera.AddShake(0.12f);
                Rate(RatingEvent.HumpFast);
                Services.UI.Float("BATO-BATO! DAHAN-DAHAN LANG", UIManager.FloatKind.Bad);
                Services.UI.Say(_rng.Chance(0.5) ? "ANG SAKIT SA PUWET, KUYA!" : "DAHAN-DAHAN, BATO 'TO!", _passengers.RiderHead(), true);
            }
            else if (_cobbleSayT > 0f && _cobble < 0.999f) _cobbleSayT -= dt;
        }

        // ---------------------------------------------------------------- lahar channel
        private void TickLahar(float dt, float w, float v)
        {
            bool inside = RouteSections.InChannel(_env, w);
            if (inside && !_inLahar) { _laharFailed = false; _laharStillT = 0f; }
            if (inside)
            {
                _laharStillT = v <= _cfg.stopSpeed + 0.2f ? _laharStillT + dt : 0f;
                if (!_laharFailed && RouteRules.LaharStopped(v, _laharStillT, _cfg))
                {
                    _laharFailed = true;
                    Rate(RatingEvent.HardStop);
                    _camera.AddShake(0.08f);
                    Services.UI.Float("BAWAL HUMINTO SA LAHAR CHANNEL!", UIManager.FloatKind.Bad);
                    if (HasRiders) Services.UI.Say(_rng.Chance(0.5) ? "KUYA, TULOY LANG! DELIKADO DITO!" : "ARANGKADA! BAKA BUMAHA!", _passengers.RiderHead(), true);
                }
            }
            else if (_inLahar && !_laharFailed)
            {
                _score.AddScore(RouteRules.LaharCleanScore);
                Services.UI.Float($"LIGTAS SA LAHAR CHANNEL +{RouteRules.LaharCleanScore}", UIManager.FloatKind.Good);
            }
            _inLahar = inside;
        }

        // ---------------------------------------------------------------- Mayon ashfall
        private void TickAsh(float dt, float w)
        {
            if (_ash == null) return;
            float d = _ash.DensityAt(w);
            _weather.Ash = d;
            _brakeGrip *= 1f - AshfallBanks.Slippery * 0.5f * d;
            if (d > 0.05f && !_ashWarned)
            {
                _ashWarned = true;
                Services.UI.Float("ASHFALL! MADULAS AT MALABO · DAHAN-DAHAN", UIManager.FloatKind.Big);
                if (HasRiders) Services.UI.Say("TAKPAN ANG ILONG! ABO NG MAYON!", _passengers.RiderHead());
            }
            else if (d <= 0.01f) _ashWarned = false;
            if (d > 0.5f && HasRiders && (_ashSayT -= dt) <= 0f) { _ashSayT = 30f; Services.UI.Say(_rng.Chance(0.5) ? "WALANG MAKITA, KUYA!" : "INGAT, MADULAS!", _passengers.RiderHead()); }
        }

        // ---------------------------------------------------------------- Quiapo crowds
        /// <summary>
        /// People crossing in your lane ahead: stop and wait a moment and they finish crossing (thanks,
        /// a small tip); roll up on them and they scramble out of the way (rating). Never a crash.
        /// </summary>
        private void TickCrowds(float dt, float v)
        {
            Hazard crowd = null;
            float px = _player.transform.localPosition.x, best = float.MaxValue;
            foreach (var o in _obstacles.Active)
            {
                if (o.Kind != HazardKind.Crowd || o.Hit) continue;
                float z = o.transform.localPosition.z;
                if (z < -2f || z > RouteRules.CrowdFar) continue;
                if (Mathf.Abs(o.transform.localPosition.x - px) > _cfg.laneSpacing * 0.5f + _cfg.playerHalfWidth) continue;
                if (z < best) { best = z; crowd = o; }
            }
            if (crowd == null) { _crowdWaitT = 0f; return; }
            float gap = best - crowd.Def.HalfLength - _cfg.playerHalfLength;
            if (v <= RouteRules.CrowdWaitSpeed && gap < RouteRules.CrowdFar)
            {
                _crowdWaitT += dt;
                if (_crowdWaitT >= RouteRules.CrowdWaitSeconds)
                {
                    _crowdWaitT = 0f;
                    ClearCrowd(crowd);
                    _score.AddScore(RouteRules.CrowdThanksScore);
                    Rate(RatingEvent.Smooth);
                    Services.UI.Float($"SALAMAT SA PAGHINTO! +{RouteRules.CrowdThanksScore}", UIManager.FloatKind.Good);
                    if (HasRiders) { _score.AddCoins(RouteRules.CrowdTipCoins); Services.Audio.PlayCoin(1f); }
                    var t = crowd.transform;
                    Services.UI.Say(_rng.Chance(0.5) ? "SALAMAT PO, MANONG!" : "DIYOS NA ANG BAHALA SA 'YO!", () => t.position + Vector3.up * 2.2f);
                }
                return;
            }
            _crowdWaitT = 0f;
            if (gap < RouteRules.CrowdNear)
            {
                // too fast: they scramble clear, everyone is upset
                ClearCrowd(crowd);
                _arcade.Break();
                Rate(RatingEvent.ScaredCrowd);
                _player.Bump(0.06f);
                Haptics.Pulse(20);
                Services.Audio.Play(Logic.Audio.Sfx.BrakeSqueal, 0.7f);
                Services.UI.Float("MUNTIK MAKASAGASA! HUMINTO SA TUMATAWID", UIManager.FloatKind.Bad);
                var t = crowd.transform;
                Services.UI.Say(_rng.Chance(0.5) ? "HOY! MAY TUMATAWID!" : "DAHAN-DAHAN NAMAN!", () => t.position + Vector3.up * 2.2f, true);
            }
        }

        private void ClearCrowd(Hazard crowd)
        {
            crowd.Hit = true;
            crowd.SteppedAside = true;
            var c = crowd.GetComponent<BoxCollider>();
            if (c != null) c.enabled = false;
        }

        // ---------------------------------------------------------------- PABILI
        private void TickPabili(float dt, float v)
        {
            var s = _pabili.Next();
            if (s == null) return;
            float z = s.transform.localPosition.z;
            if (!s.Asked && z < PabiliRules.AskAhead && z > 20f)
            {
                s.Asked = true;
                if (HasRiders)
                {
                    Services.UI.Say($"PABILI PO NG {s.Stop.Item}!", _passengers.RiderHead(), false, 2.4f);
                    Services.UI.Float($"PABILI: {s.Stop.Item} · HUMINTO SA PUWESTO", UIManager.FloatKind.Info);
                }
            }
            float laneX = _cfg.LaneX(s.Stop.Lane);
            bool inBox = StopRules.InZone(z, _player.transform.localPosition.x, laneX, _cfg, PabiliRules.ZoneLength);
            if (inBox && v <= _cfg.stopSpeed + 0.1f)
            {
                s.Dwell += dt;
                if (s.Dwell >= 0.6f)
                {
                    s.Stop.Served = true;
                    if (HasRiders)
                    {
                        _score.AddCoins(PabiliRules.TipCoins);
                        _score.AddScore(PabiliRules.ThanksScore);
                        Rate(RatingEvent.Served);
                        Services.Audio.Play(Logic.Audio.Sfx.CoinRush, 0.8f, 1.1f);
                        _fx.Confetti(_player.transform.position + new Vector3(0, 2.5f, -2f), 16);
                        Services.UI.Float($"NABILI ANG {s.Stop.Item}! TIP +{PabiliRules.TipCoins}", UIManager.FloatKind.Big);
                        Services.UI.Say(_rng.Chance(0.5) ? "SALAMAT, KUYA! ANG SARAP!" : "AYOS! PASALUBONG 'TO!", _passengers.RiderHead());
                    }
                    else Services.UI.Float($"{s.Stop.Item} · WALANG PASAHERONG BIBILI", UIManager.FloatKind.Info);
                }
            }
            else s.Dwell = 0f;
        }

        /// <summary>HUD banner line for the route (PABILI ahead, the lahar channel, people crossing).</summary>
        private bool RouteBanner(out string line)
        {
            line = null;
            if (_dying || !RouteSections.Has(_env)) return false;
            float w = _score.Distance;
            if (RouteSections.InChannel(_env, w)) { line = "LAHAR CHANNEL · BAWAL HUMINTO · TULOY LANG"; return true; }
            float lahar = RouteSections.NextLahar(w) - RouteSections.ChannelMargin - w;
            if (_env == EnvironmentKind.Bicol && lahar > 0f && lahar < 90f) { line = $"LAHAR CHANNEL {Mathf.CeilToInt(lahar)} m · HUWAG HIHINTO"; return true; }
            foreach (var o in _obstacles.Active)
                if (o.Kind == HazardKind.Crowd && !o.Hit && o.transform.localPosition.z > 0f && o.transform.localPosition.z < 45f)
                { line = "TUMATAWID! HINTO · HUWAG BUSINA"; return true; }
            var s = _pabili.Next();
            if (s != null && HasRiders)
            {
                float z = s.transform.localPosition.z;
                if (z > 0f && z < 90f) { line = $"PABILI: {s.Stop.Item} {Mathf.CeilToInt(z)} m · BRAKE TO STOP"; return true; }
            }
            return false;
        }

        /// <summary>Honked: is that rude here (Vigan heritage zone, people crossing ahead)? Returns true when it was.</summary>
        private bool RudeHorn()
        {
            if (_dying || !RouteSections.Has(_env)) return false;
            foreach (var o in _obstacles.Active)
                if (o.Kind == HazardKind.Crowd && !o.Hit && o.transform.localPosition.z > 0f && o.transform.localPosition.z < 40f)
                {
                    Rate(RatingEvent.RudeHorn);
                    var t = o.transform;
                    Services.UI.Float("HUWAG BUSINAHAN ANG TUMATAWID", UIManager.FloatKind.Bad);
                    Services.UI.Say(_rng.Chance(0.5) ? "ANO BA 'YAN, MANONG!" : "SANDALI LANG PO!", () => t.position + Vector3.up * 2.2f, true);
                    return true;
                }
            if (RouteRules.HornBanned(_env, _score.Distance))
            {
                Rate(RatingEvent.RudeHorn);
                Services.UI.Float("HERITAGE ZONE · BAWAL BUSINA!", UIManager.FloatKind.Bad);
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- soft hazards
        private bool RouteSoftHazard(Hazard h)
        {
            var pos = _player.transform.position;
            if (h.Kind == HazardKind.SandPatch)
            {
                float baseV = Mathf.Max(1f, _difficulty.BaseSpeed * _jamCap);
                _fx.Dust(pos + new Vector3(0, 0.1f, -1.5f));
                if (RouteRules.SandSlide(_player.Braking, _speed, baseV))
                {
                    // braking hard on sand: the tyres lose grip, the body slides (the lane does not change)
                    _sandT = 1.5f;
                    _player.Slide(_rng.Chance(0.5) ? 1 : -1);
                    _player.Bump(0.1f);
                    _camera.AddShake(0.15f);
                    Services.Audio.Play(Logic.Audio.Sfx.BrakeSqueal, 0.8f, 0.8f);
                    Services.UI.Float("DUMULAS SA BUHANGIN! HUWAG MAG-PRENO", UIManager.FloatKind.Bad);
                    if (HasRiders && _rng.Chance(0.6)) Services.UI.Say("WAAAH! DUMUDULAS!", _passengers.RiderHead(), true);
                }
                else
                {
                    _player.Bump(0.04f);
                    _score.AddScore(30);
                    Services.UI.Float("BUHANGIN · SMOOTH +30", UIManager.FloatKind.Good);
                }
                return true;
            }
            if (h.Kind == HazardKind.Yero)
            {
                // a loose roofing sheet: a loud scrape, no damage
                _player.Bump(0.14f);
                _camera.AddShake(0.14f);
                Haptics.Pulse(18);
                Services.Audio.Play(Logic.Audio.Sfx.Bump, 0.9f, 1.3f);
                _fx.Scrape(pos, _rng.Chance(0.5) ? 1 : -1);
                Services.UI.Float("YERO! KUMALANSING", UIManager.FloatKind.Bad);
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- typhoon evacuees
        /// <summary>HasRiders boarding in a typhoon are evacuees: they ride free; each earns BAYANI coins (capped per run).</summary>
        private void TyphoonBoarded(int boarded)
        {
            if (!_typhoonOn || boarded <= 0) return;
            int before = _evacuees;
            _evacuees = Mathf.Min(TyphoonRules.BayaniMaxEvacuees, _evacuees + boarded);
            int coins = TyphoonRules.BayaniCoins(_evacuees) - TyphoonRules.BayaniCoins(before);
            Rate(RatingEvent.Bayani);
            if (coins > 0) { _score.AddCoins(coins); _bayaniCoins += coins; }
            Services.UI.Float(coins > 0 ? $"+BAYANI · {boarded} LUMIKAS · +{coins} PISO" : "+BAYANI · LIBRE ANG SAKAY", UIManager.FloatKind.Big);
        }

        /// <summary>During Signal #3 the fares are waived (evacuees ride free).</summary>
        private float TyphoonFareFactor => _typhoonOn ? 0f : 1f;
    }
}
