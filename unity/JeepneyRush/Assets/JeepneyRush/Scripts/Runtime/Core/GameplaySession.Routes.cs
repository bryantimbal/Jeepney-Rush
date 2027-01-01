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
        private MayonBackdrop _mayon, _apo; // Mayon on the Bicol horizon, Mount Apo above Davao City
        private RouteSection _section;
        /// <summary>Speed factor from the wind (1 = none). Multiplies the target speed only.</summary>
        private float _routeSpeed = 1f;
        /// <summary>Brake strength factor (1 = normal): lower on ash or sand.</summary>
        private float _brakeGrip = 1f;
        private float _cobble, _cobbleGentle, _cobbleSayT, _sandT, _windShownT, _laharStillT, _crowdWaitT, _typhoonHudT, _ashSayT, _cnyT;
        private bool _inLahar, _laharFailed, _ashWarned, _typhoonWarned, _typhoonOn, _cnyShown;
        private int _evacuees, _bayaniCoins;
        private string _windLabel = "";
        /// <summary>The HUD pill under the rating when there is no traffic to report (Signal #3 wind, ASHFALL meter).</summary>
        private string _routePill = "";
        // Mayon ashfall: the drift slow-down, the bank being driven through, ABO SURVIVOR bonuses
        private float _ashSlowT;
        private bool _inAsh, _ashSpoiled;
        private int _ashHits, _ashSurvived;
        // Sa Aming Nayon: the spillway crossing (splash once per crossing, soaked engine), dust on the dry dirt road
        private bool _onSpill, _spillSplashed;
        private float _spillSoakT, _spillSprayT, _dustT, _flowT, _spillBumpM;
        // Sa Aming Nayon: the wooden bridge (waited your turn, cut in, too fast), people on the road
        private bool _onBridge, _bridgeWaited, _bridgeCut, _bridgeFast;
        /// <summary>The wooden bridge is the jeepney's (it got there first): oncoming vehicles stop before this Unity z (NaN = no hold).</summary>
        private float _bridgeHoldZ = float.NaN;
        /// <summary>Start of the bridge whose oncoming driver already waved you on.</summary>
        private float _bridgeGaveWayAt = -1f;
        private float _bridgeBumpM, _bridgeFastT;
        private Hazard _bridgeLast;
        private int _peopleSerial;
        // Samar-Leyte: the San Juanico Bridge (over the water, a clean crossing so far, overtaking / stopped timers)
        private bool _sjOn, _sjDirty, _sjStopped, _archShown;
        private float _sjOvertakeT, _sjOvertakeShownT, _sjStillT;
        private int _sjHits;
        // Davao City: the speed-limit zone (in it, ticketed, time since the sign), Kadayawan
        private bool _zoneOn, _zoneTicket, _kadayawanShown;
        private float _zoneT, _zoneFastT;

        private void SetupRoutes()
        {
            _section = RouteSection.None;
            _routeSpeed = _brakeGrip = 1f;
            _cobble = _cobbleGentle = _cobbleSayT = _sandT = _windShownT = _laharStillT = _crowdWaitT = _typhoonHudT = _ashSayT = _cnyT = 0f;
            _inLahar = _laharFailed = _ashWarned = _typhoonWarned = _typhoonOn = _cnyShown = false;
            _evacuees = _bayaniCoins = 0;
            _windLabel = _routePill = "";
            _ashSlowT = 0f;
            _inAsh = _ashSpoiled = false;
            _ashHits = _ashSurvived = 0;
            _onSpill = _spillSplashed = false;
            _spillSoakT = _spillSprayT = _dustT = _flowT = _spillBumpM = 0f;
            _onBridge = _bridgeWaited = _bridgeCut = _bridgeFast = false;
            _bridgeHoldZ = float.NaN;
            _bridgeGaveWayAt = -1f;
            _bridgeBumpM = _bridgeFastT = 0f;
            _bridgeLast = null;
            _peopleSerial = 0;
            _sjOn = _sjDirty = _sjStopped = _archShown = false;
            _sjOvertakeT = _sjOvertakeShownT = _sjStillT = 0f;
            _sjHits = 0;
            _zoneOn = _zoneTicket = _kadayawanShown = false;
            _zoneT = _zoneFastT = 0f;
            _ash = AshfallBanks.Has(_env) ? new AshfallBanks(_seed, _env) : null;
            _weather.Ash = 0f;
            Services.UI.SetAshHaze(0f);
            // the same road for everyone racing a ghost or playing a challenge: the calendar never changes it
            bool calendar = !Racing && !Challenge.HasValue;
            var today = PhilippineTime.Now;
            _director.CrowdScale = calendar ? RouteRules.CrowdScale(today.DayOfWeek) : 1f;
            _director.ChineseNewYear = calendar && ChineseNewYear.On(_env, today);
            _director.Kadayawan = calendar && RouteRules.Kadayawan(_env, today);
            if (_mayon == null && _env == EnvironmentKind.Bicol)
            {
                _mayon = new GameObject("Mayon").AddComponent<MayonBackdrop>();
                _mayon.transform.SetParent(transform, false);
            }
            if (_apo == null && _env == EnvironmentKind.Davao)
            {
                _apo = new GameObject("MountApo").AddComponent<MayonBackdrop>();
                _apo.Apo = true;
                _apo.transform.SetParent(transform, false);
            }
            // the one that goes away first (it hands the camera's far clip back), then the one that shows
            var first = _env == EnvironmentKind.Davao ? _mayon : _apo;
            var then = _env == EnvironmentKind.Davao ? _apo : _mayon;
            if (first != null) first.Init(_camera.transform, false);
            if (then != null) then.Init(_camera.transform, then == _apo ? _env == EnvironmentKind.Davao : _env == EnvironmentKind.Bicol);
            _director.Ash = AshfallBanks.Has(_env) ? new AshfallBanks(_seed, _env) : null; // same banks, its own copy
        }

        private bool HasRiders => _passengers != null && _passengers.Route != null && _passengers.Route.Count > 0;

        private void TickRoutes(float dt, float wet)
        {
            _routeSpeed = 1f;
            _brakeGrip = 1f;
            if (_dying) { if (_mayon != null) _mayon.Tick(0f); if (_apo != null) _apo.Tick(0f); return; }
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
                if ((_typhoonHudT -= dt) <= 0f) { _typhoonHudT = 0.5f; _routePill = $"SIGNAL #3 · HANGIN {TyphoonRules.WindKmh(gust)} KM/H"; }
            }
            else if (_typhoonWarned)
            {
                _typhoonWarned = false;
                _typhoonHudT = 0f;
                _routePill = "";
                if (_evacuees > 0) Services.UI.Float($"SALAMAT, BAYANI! {_evacuees} LUMIKAS NA LIGTAS", UIManager.FloatKind.Good);
            }

            if (_mayon != null) _mayon.Tick(_ash != null ? _ash.DensityAt(w) : 0f);
            if (_apo != null) _apo.Tick(0f);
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
            TickNayon(dt, w, v, baseV, wet);
            TickAsh(dt, w);
            TickPeople(dt, v, baseV);
            TickPalay();
            TickPabili(dt, v);
            TickSanJuanico(dt, w, v, playing);
            TickSpeedZone(dt, w, v, baseV, playing);
            if (_director.Kadayawan && !_kadayawanShown && playing && w > 40f)
            {
                _kadayawanShown = true;
                Services.UI.Float("KADAYAWAN FESTIVAL SA DAVAO!", UIManager.FloatKind.Big);
                Services.UI.Float("MAY PARADA · SUNDAN NANG DAHAN-DAHAN", UIManager.FloatKind.Info);
            }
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

        // ---------------------------------------------------------------- Sa Aming Nayon
        /// <summary>
        /// The barrio road: mud after rain (weaker brakes), dust behind the jeepney when it's dry, and
        /// the river spillway: cross the wet slab slowly (good for the rating); too fast throws up a
        /// wall of water that soaks the engine (speed only, never steering) and upsets the riders.
        /// </summary>
        private void TickNayon(float dt, float w, float v, float baseV, float wet)
        {
            if (_env != EnvironmentKind.Nayon) return;
            bool playing = Services.Game.State == GameState.Playing;
            _brakeGrip *= RouteRules.MudBrakeGrip(_env, wet);
            var at = _player.transform.position;
            if (wet < 0.2f && v > 4f && (_dustT -= dt) <= 0f) { _dustT = 0.22f; _fx.Dust(at + new Vector3(0, 0.1f, -2.2f)); }

            if (_spillSoakT > 0f) { _routeSpeed *= 1f - (1f - RouteRules.SpillwaySplashKeep) * Mathf.Clamp01(_spillSoakT / RouteRules.SpillwaySoakSeconds); _spillSoakT -= dt; }
            bool on = RouteSections.OnSpillway(_env, w);
            bool flooded = RouteRules.SpillwayFlooded(wet);
            if (on && !_onSpill)
            {
                _spillSplashed = false;
                if (playing && flooded) Services.UI.Float("MALALIM ANG TUBIG · DAHAN-DAHAN!", UIManager.FloatKind.Info);
            }
            // the river keeps running: the water slides across the slab and down the river
            _flowT += dt;
            MaterialLibrary.SetOffset("tex:river_flow", new Vector2(-(_flowT * RouteRules.RiverFlowSpeed) % 1f, 0f));
            MaterialLibrary.SetOffset("tex:spillway_flow", new Vector2(-(_flowT * RouteRules.SlabFlowSpeed) % 1f, 0f));
            if (RouteSections.IsSpillway(_env, w) && v > 1.5f && playing)
            {
                // rough, rocky slab: jolts every few metres (visual and a rumble only)
                _spillBumpM += v * dt;
                if (_spillBumpM >= RouteRules.SpillwayBumpEvery)
                {
                    _spillBumpM = Random.Range(-1.2f, 0.6f);
                    float k = RouteRules.SpillwayBump(v, baseV);
                    _player.Bump(k);
                    _camera.AddShake(k * 0.8f);
                    if (k > 0.06f) Haptics.Pulse(12);
                }
            }
            if (on)
            {
                if ((_spillSprayT -= dt) <= 0f && v > 1f) { _spillSprayT = 0.12f; _fx.Spray(at, _speed); }
                if (!_spillSplashed && playing && RouteRules.SpillwayTooFast(v, baseV, flooded))
                {
                    _spillSplashed = true;
                    _speed *= flooded ? RouteRules.SpillwayFloodKeep : RouteRules.SpillwaySplashKeep;
                    _spillSoakT = RouteRules.SpillwaySoakSeconds;
                    _fx.Splash(at, _speed, true);
                    _camera.AddShake(0.16f);
                    Services.Audio.Play(Logic.Audio.Sfx.Splash, 1f);
                    Haptics.Pulse(20);
                    Rate(RatingEvent.HumpFast);
                    Services.UI.Float("SPLASH! NABASA ANG MAKINA · DAHAN-DAHAN SA SPILLWAY", UIManager.FloatKind.Bad);
                    if (HasRiders) Services.UI.Say(_rng.Chance(0.5) ? "KUYA, BASA KAMI!" : "DAHAN-DAHAN, MALALIM DIYAN!", _passengers.RiderHead(), true);
                }
            }
            else if (_onSpill && !_spillSplashed && playing)
            {
                Rate(RatingEvent.Smooth);
                Services.UI.Float("MAINGAT NA TAWID!", UIManager.FloatKind.Good);
                if (HasRiders && _rng.Chance(0.5)) Services.UI.Say(Logic.RiderDialects.Phrase("GALING, KUYA! HINDI KAMI NABASA."), _passengers.RiderHead());
            }
            _onSpill = on;
            TickBridge(dt, w, v, baseV, wet, playing);
        }

        // ---------------------------------------------------------------- the wooden bridge (Sa Aming Nayon)
        /// <summary>An oncoming vehicle on the deck [<paramref name="d0"/>, <paramref name="d1"/>] (world distance), or null.</summary>
        private Hazard BridgeTaken(float d0, float d1, float w)
        {
            foreach (var h in _traffic.Active)
            {
                if (h.Hit || h.Speed >= 0f) continue;
                float hw = w + h.transform.localPosition.z;
                if (hw + h.Def.HalfLength > d0 && hw - h.Def.HalfLength < d1) return h;
            }
            return null;
        }

        /// <summary>
        /// The one-lane wooden bridge: one at a time (wait before the deck while an oncoming vehicle is
        /// on it: thanks and a tip; drive on anyway: rating), max 20 km/h on the planks (the jeepney eases
        /// down to it by itself once on the deck; arriving faster rattles everyone: rating), the planks
        /// clatter (visual and a rumble only), and they are slippery when wet (longer braking). Speed,
        /// braking and the rating only: the steering is never touched.
        /// </summary>
        private void TickBridge(float dt, float w, float v, float baseV, float wet, bool playing)
        {
            float b = RouteSections.NextBridge(w - RouteSections.DeckTo - _cfg.playerHalfLength - 1f);
            float d0 = b + RouteSections.DeckFrom, d1 = b + RouteSections.DeckTo;
            float front = w + _cfg.playerHalfLength, back = w - _cfg.playerHalfLength;
            bool onDeck = front > d0 && back < d1;
            if (!onDeck && d0 - front > RouteSections.BridgeWaitZone + 60f) { _onBridge = false; _bridgeHoldZ = float.NaN; return; } // nowhere near a bridge
            var taken = BridgeTaken(d0, d1, w);
            // whoever gets to the bridge first crosses first: the jeepney has it once it is at the mouth or on
            // the deck, or when it stands waiting at the approach with the deck clear; oncoming vehicles that
            // haven't reached the far end then stop there and wait (HazardManagerBase.Flow)
            bool mine = (front > d0 - BridgeClaimMargin && back < d1)
                || (taken == null && front <= d0 && d0 - front < RouteSections.BridgeWaitZone && v < 1f);
            _bridgeHoldZ = mine ? d1 + BridgeHoldPast - w : float.NaN;
            _bridgeHoldAt = b;
            if (taken != null) _bridgeLast = taken;
            float kmh = Logic.Speedometer.Kmh(v);
            if (!onDeck && front <= d0 && d0 - front < RouteSections.BridgeWaitZone && taken != null && v <= RouteRules.BridgeWaitSpeed) _bridgeWaited = true;
            if (onDeck && !_onBridge)
            {
                _bridgeCut = _bridgeFast = false;
                _bridgeFastT = _bridgeBumpM = 0f;
                if (playing && taken != null)
                {
                    // drove onto the bridge while it was taken: one at a time!
                    _bridgeCut = true;
                    Rate(RatingEvent.RudeHorn);
                    _arcade.Break();
                    Services.Audio.Play(Logic.Audio.Sfx.Horn, 0.8f, 0.85f);
                    Services.UI.Float("ISA-ISA LANG! MAY KASALUBONG PA SA TULAY", UIManager.FloatKind.Bad);
                    var t = taken.transform;
                    Services.UI.Say(_rng.Chance(0.5) ? "HOY! HINTAY KA MUNA!" : "ISA-ISA LANG, PARE!", () => t.position + Vector3.up * 2.2f, true);
                    if (HasRiders) Services.UI.Say(Logic.RiderDialects.Phrase("KUYA, DELIKADO 'YAN!"), _passengers.RiderHead(), true);
                }
                else if (playing && _bridgeWaited)
                {
                    // waited your turn: the other driver waves thanks
                    _score.AddScore(RouteRules.BridgeYieldScore);
                    _score.AddCoins(RouteRules.BridgeYieldCoins);
                    Rate(RatingEvent.Smooth);
                    Services.Audio.PlayCoin(1.1f);
                    Services.UI.Float($"SALAMAT SA PAGHINTAY! +{RouteRules.BridgeYieldScore} · +{RouteRules.BridgeYieldCoins} PISO", UIManager.FloatKind.Good);
                    if (_bridgeLast != null && _bridgeLast.gameObject.activeInHierarchy && !_bridgeLast.Hit)
                    {
                        var t = _bridgeLast.transform;
                        Services.UI.Say(_rng.Chance(0.5) ? "SALAMAT, PARE!" : "SALAMAT, BOSS!", () => t.position + Vector3.up * 2.2f);
                    }
                }
                _bridgeWaited = false;
                _bridgeLast = null;
                if (playing && RouteRules.BridgeTooFast(kmh)) BridgeTooFast();
            }
            if (onDeck)
            {
                _routeSpeed *= RouteRules.BridgeSpeedFactor(baseV); // the jeepney eases down to a crawl on the planks
                _brakeGrip *= RouteRules.BridgeBrakeGrip(wet);       // wet planks: longer braking
                if (v > 1f && playing)
                {
                    _bridgeBumpM += v * dt;
                    if (_bridgeBumpM >= RouteRules.BridgeClatterEvery)
                    {
                        // the planks clatter under the wheels (visual and a rumble only)
                        _bridgeBumpM = Random.Range(-0.4f, 0.3f);
                        float k = RouteRules.BridgeClatter(kmh);
                        _player.Bump(k);
                        _camera.AddShake(k * 0.6f);
                        Services.Audio.Play(Logic.Audio.Sfx.Bump, Mathf.Min(0.6f, 0.15f + k * 3f), Random.Range(1.5f, 1.9f));
                    }
                }
                if (playing && !_bridgeFast && RouteRules.BridgeTooFast(kmh)) { _bridgeFastT += dt; if (_bridgeFastT > 0.6f) BridgeTooFast(); }
                else _bridgeFastT = 0f;
            }
            else if (_onBridge && playing && !_bridgeCut && !_bridgeFast)
            {
                _score.AddScore(RouteRules.BridgeCleanScore);
                Rate(RatingEvent.Smooth);
                Services.UI.Float($"MAINGAT NA TAWID SA TULAY! +{RouteRules.BridgeCleanScore}", UIManager.FloatKind.Good);
                if (HasRiders && _rng.Chance(0.5)) Services.UI.Say(Logic.RiderDialects.Phrase("SALAMAT, KUYA! AKALA KO BIBIGAY ANG TULAY."), _passengers.RiderHead());
            }
            _onBridge = onDeck;
        }

        /// <summary>Over 20 km/h on the planks: the bridge bangs and shakes, the riders are scared (rating, a jolt; never steering).</summary>
        private void BridgeTooFast()
        {
            _bridgeFast = true;
            Rate(RatingEvent.HumpFast);
            _player.Bump(0.2f);
            _camera.AddShake(0.2f);
            Haptics.Pulse(25);
            Services.Audio.Play(Logic.Audio.Sfx.Bump, 1f, 0.8f);
            Services.UI.Float("LAMPAS 20 KM/H! KUMAKALABOG ANG TULAY", UIManager.FloatKind.Bad);
            if (HasRiders) Services.UI.Say(_rng.Chance(0.5) ? "KUYA, BAKA BUMIGAY ANG TULAY!" : "DAHAN-DAHAN! KAHOY LANG 'YAN!", _passengers.RiderHead(), true);
        }

        // ---------------------------------------------------------------- the San Juanico Bridge (Samar-Leyte)
        /// <summary>
        /// The longest bridge in the Philippines: one lane each way, no overtaking (staying in the oncoming
        /// lane over the water costs rating), no stopping on the deck (a warning; the bonus is lost), and the sea wind under the steel arch
        /// lowers the top speed. A clean crossing (no hit, no overtaking, no stop) earns a bonus. Speed and
        /// the rating only: the steering is never touched.
        /// </summary>
        private void TickSanJuanico(float dt, float w, float v, bool playing)
        {
            if (_env != EnvironmentKind.SamarLeyte) return;
            bool on = RouteSections.OnSanJuanico(_env, w);
            if (on && !_sjOn) { _sjDirty = _sjStopped = _archShown = false; _sjOvertakeT = _sjStillT = 0f; _sjHits = _hits; }
            if (on)
            {
                if (_hits != _sjHits) _sjDirty = true;
                // in the oncoming lane over the water
                _sjOvertakeT = _player.Lanes.Lane == Environments.OncomingLane && !_player.Lanes.Changing ? _sjOvertakeT + dt : 0f;
                if (_sjOvertakeShownT > 0f) _sjOvertakeShownT -= dt;
                if (playing && RouteRules.OvertakeOnBridge(_env, w, _player.Lanes.Lane, _cfg.laneCount, _sjOvertakeT) && _sjOvertakeShownT <= 0f)
                {
                    _sjOvertakeShownT = 8f;
                    _sjDirty = true;
                    Rate(RatingEvent.RudeHorn);
                    Services.UI.Float("BAWAL MAG-OVERTAKE SA TULAY!", UIManager.FloatKind.Bad);
                    if (HasRiders) Services.UI.Say(Lines.Pick(Lines.BridgeOvertake, _rng), _passengers.RiderHead(), true);
                }
                // stopped on the deck
                _sjStillT = v <= _cfg.stopSpeed + 0.2f ? _sjStillT + dt : 0f;
                if (playing && !_sjStopped && _sjStillT >= RouteRules.SjStopSeconds && !_dying)
                {
                    // a warning only (traffic ahead can stop you too): the clean-crossing bonus is lost, the rating is not
                    _sjStopped = _sjDirty = true;
                    Services.UI.Float("BAWAL HUMINTO SA TULAY! TULOY LANG", UIManager.FloatKind.Info);
                }
                // the sea wind under the arch (speed only)
                if (RouteSections.OnArch(_env, w))
                {
                    _routeSpeed *= RouteRules.ArchWindKeep;
                    if (playing && !_archShown) { _archShown = true; Services.UI.Float("MALAKAS ANG HANGIN SA ARKO", UIManager.FloatKind.Info); }
                }
            }
            else if (_sjOn && playing && !_sjDirty && _hits == _sjHits && w > RouteSections.SjFrom)
            {
                _score.AddScore(RouteRules.SanJuanicoCleanScore);
                Rate(RatingEvent.Smooth);
                Services.Audio.PlayCoin(1.1f);
                Services.UI.Float($"NATAWID ANG SAN JUANICO! +{RouteRules.SanJuanicoCleanScore}", UIManager.FloatKind.Good);
                if (HasRiders) Services.UI.Say(Lines.Pick(Lines.BridgeDone, _rng), _passengers.RiderHead());
            }
            _sjOn = on;
        }

        // ---------------------------------------------------------------- Davao City: the speed-limit zone
        /// <summary>
        /// Downtown Davao's speed-limit zone: at the SPEED LIMIT sign the jeepney eases down to just under
        /// 40 km/h by itself; arrive too fast and the speed gun catches you (a ticket, rating), drive the
        /// whole zone within the limit for a bonus. Speed, braking and the rating only.
        /// </summary>
        private void TickSpeedZone(float dt, float w, float v, float baseV, bool playing)
        {
            if (_env != EnvironmentKind.Davao) return;
            bool on = RouteSections.SpeedZone(_env, w);
            if (on && !_zoneOn)
            {
                _zoneTicket = false;
                _zoneT = _zoneFastT = 0f;
                if (playing) { Services.UI.Float($"SPEED LIMIT {RouteRules.ZoneLimitKmh:0} KM/H", UIManager.FloatKind.Big); Services.UI.Float("MAY SPEED GUN · MAGPRENO", UIManager.FloatKind.Info); }
            }
            if (on)
            {
                _zoneT += dt;
                _routeSpeed *= RouteRules.ZoneSpeedFactor(baseV);
                float kmh = Logic.Speedometer.Kmh(v);
                _zoneFastT = RouteRules.ZoneTooFast(kmh) ? _zoneFastT + dt : 0f;
                if (playing && !_zoneTicket && _zoneT > RouteRules.ZoneGraceSeconds && _zoneFastT > 0.4f)
                {
                    _zoneTicket = true;
                    int fine = EnforcerRules.Fine(_score.Coins);
                    _score.SpendCoins(fine);
                    Services.Audio.Play(Logic.Audio.Sfx.Whistle);
                    Rate(RatingEvent.Ticket);
                    Services.UI.Float(fine > 0 ? $"OVERSPEEDING! SPEED GUN · -{fine} COINS" : "OVERSPEEDING! WARNING", UIManager.FloatKind.Bad);
                    if (HasRiders) Services.UI.Say(Lines.Pick(Lines.ZoneTicket, _rng), _passengers.RiderHead(), true);
                }
            }
            else if (_zoneOn && playing && !_zoneTicket)
            {
                _score.AddScore(RouteRules.ZoneCleanScore);
                Rate(RatingEvent.PoliteCheckpoint);
                Services.UI.Float($"DISIPLINADONG TSUPER! +{RouteRules.ZoneCleanScore}", UIManager.FloatKind.Good);
            }
            _zoneOn = on;
        }

        // ---------------------------------------------------------------- palay drying on the road
        /// <summary>Drove around the palay without touching it: the farmers wave thanks.</summary>
        private void TickPalay()
        {
            foreach (var o in _obstacles.Active)
            {
                if (o.Kind != HazardKind.Palay || o.Hit) continue;
                if (o.transform.localPosition.z + o.Def.HalfLength > -_cfg.playerHalfLength - 1f) continue;
                o.Hit = true;
                if (Services.Game.State != GameState.Playing) continue;
                _score.AddScore(RouteRules.PalayAvoidScore);
                Rate(RatingEvent.Smooth);
                Services.UI.Float($"SALAMAT SA PAG-IWAS SA PALAY! +{RouteRules.PalayAvoidScore}", UIManager.FloatKind.Good);
            }
        }

        /// <summary>Drove over the drying palay: grain everywhere, a little speed lost, the farmers are angry (rating).</summary>
        private void HitPalay(Hazard h)
        {
            var pos = _player.transform.position;
            _speed *= RouteRules.PalayKeep;
            Rate(RatingEvent.ScaredCrowd);
            _arcade.Break();
            _player.Bump(0.05f);
            _fx.Dust(pos + new Vector3(0.6f, 0.1f, -1.5f));
            _fx.Dust(pos + new Vector3(-0.6f, 0.1f, -2.5f));
            Services.Audio.Play(Logic.Audio.Sfx.Bump, 0.45f, 1.5f);
            Services.UI.Float("NASAGASAAN ANG PALAY! GALIT ANG MAGSASAKA", UIManager.FloatKind.Bad);
            var t = h.transform;
            Services.UI.Say(_rng.Chance(0.5) ? "HOY! ANG PALAY KO!" : "ANO BA 'YAN! BINIBILAD NAMIN 'YAN!", () => t.position + new Vector3(3.5f, 2.2f, 0f), true);
            if (HasRiders && _rng.Chance(0.5)) Services.UI.Say(Logic.RiderDialects.Phrase("KAWAWA NAMAN ANG MAGSASAKA, KUYA!"), _passengers.RiderHead());
        }

        // ---------------------------------------------------------------- Mayon ashfall
        private void TickAsh(float dt, float w)
        {
            if (_ash == null) return;
            float d = _ash.DensityAt(w);
            bool playing = Services.Game.State == GameState.Playing;
            _weather.Ash = d;
            Services.UI.SetAshHaze(d);
            _brakeGrip *= 1f - AshfallBanks.Slippery * 0.5f * d;
            // a drift of ash under the wheels: a short loss of speed (never steering)
            if (_ashSlowT > 0f) { _routeSpeed *= 1f - 0.35f * Mathf.Clamp01(_ashSlowT); _ashSlowT -= dt; }

            if (d > 0.05f && !_inAsh)
            {
                // entering an ash bank: the PHIVOLCS alert, the volcano lights up
                _inAsh = true;
                _ashSpoiled = false;
                _ashHits = _hits;
                if (playing)
                {
                    Services.UI.Float("PHIVOLCS ALERT LEVEL 3 · MAYON ERUPTING!", UIManager.FloatKind.Big);
                    Services.UI.Float("ASHFALL! MADULAS AT MALABO · BUKSAN ANG ILAW", UIManager.FloatKind.Info);
                    if (HasRiders) Services.UI.Say(Logic.RiderDialects.Phrase("TAKPAN ANG ILONG, KUYA! ABO NG MAYON!"), _passengers.RiderHead());
                    if (_mayon != null) _mayon.Erupt();
                    _camera.AddShake(0.18f);
                    Haptics.Pulse(30);
                }
            }
            else if (d <= 0.01f && _inAsh)
            {
                // out of the bank: ABO SURVIVOR when nothing was hit and no drift was ploughed through
                _inAsh = false;
                if (!_typhoonOn) _routePill = "";
                if (playing && !_ashSpoiled && _hits == _ashHits)
                {
                    _ashSurvived++;
                    _score.AddScore(AshfallBanks.SurvivorScore);
                    Services.UI.Float($"ABO SURVIVOR! +{AshfallBanks.SurvivorScore}", UIManager.FloatKind.Big);
                    Services.Audio.PlayCoin(1.2f);
                    if (HasRiders) Services.UI.Say(Logic.RiderDialects.Phrase("SALAMAT, KUYA! NAKALABAS TAYO!"), _passengers.RiderHead());
                }
                else if (playing) Services.UI.Float("LUMABAS NA SA ABO", UIManager.FloatKind.Info);
            }
            if (_inAsh && !_typhoonOn) _routePill = $"ASHFALL · ABO {Mathf.RoundToInt(d * 100f)}%";
            if (d > 0.5f && HasRiders && (_ashSayT -= dt) <= 0f) { _ashSayT = 30f; Services.UI.Say(_rng.Chance(0.5) ? "WALANG MAKITA, KUYA!" : "INGAT, MADULAS!", _passengers.RiderHead()); }
        }

        /// <summary>Ploughing through an ash drift: a cloud of ash, a short slow-down, no ABO SURVIVOR for this bank.</summary>
        private void HitAshDrift(Hazard h)
        {
            var pos = _player.transform.position;
            _ashSlowT = 1.2f;
            _speed *= 0.88f;
            _ashSpoiled = true;
            _fx.AshPoof(pos + new Vector3(0, 0.4f, 0.8f));
            _player.Bump(0.08f);
            _camera.AddShake(0.12f);
            Haptics.Pulse(16);
            Services.Audio.Play(Logic.Audio.Sfx.Bump, 0.7f, 0.7f);
            Services.UI.Float("POOF! ASH DRIFT · BAGAL", UIManager.FloatKind.Bad);
            if (HasRiders && _rng.Chance(0.4)) Services.UI.Say(Logic.RiderDialects.Phrase("*UBO* *UBO* ANG KAPAL NG ABO!"), _passengers.RiderHead(), true);
        }

        // ---------------------------------------------------------------- people on the road
        /// <summary>
        /// People in your lane ahead (Quiapo crowds crossing, and in Sa Aming Nayon the bayanihan, the
        /// videoke dancers and the kid after the ball): slow down or stop as each asks and they clear the
        /// lane (thanks, a tip; see <see cref="RouteRules.People"/>); roll up on them and they scramble out
        /// of the way (rating). Never a crash.
        /// </summary>
        private void TickPeople(float dt, float v, float baseV)
        {
            Hazard who = null;
            float px = _player.transform.localPosition.x, best = float.MaxValue;
            foreach (var o in _obstacles.Active)
            {
                if (o.Hit || !HazardCatalog.IsPeople(o.Kind)) continue;
                float z = o.transform.localPosition.z;
                if (z < -2f || z > RouteRules.People(o.Kind).Far + o.Def.HalfLength + _cfg.playerHalfLength) continue;
                if (Mathf.Abs(o.transform.localPosition.x - px) > Mathf.Max(_cfg.laneSpacing * 0.5f, o.Def.HalfWidth) + _cfg.playerHalfWidth) continue;
                if (z < best) { best = z; who = o; }
            }
            if (who == null) { _crowdWaitT = 0f; return; }
            if (who.Serial != _peopleSerial) { _peopleSerial = who.Serial; _crowdWaitT = 0f; }
            var rule = RouteRules.People(who.Kind);
            float gap = best - who.Def.HalfLength - _cfg.playerHalfLength;
            if (rule.SlowEnough(v, baseV) && gap < rule.Far)
            {
                _crowdWaitT += dt;
                if (_crowdWaitT >= rule.WaitSeconds)
                {
                    _crowdWaitT = 0f;
                    ClearCrowd(who);
                    PeopleThanks(who, rule);
                }
                return;
            }
            _crowdWaitT = 0f;
            if (gap < rule.Near)
            {
                // too fast: they scramble clear, everyone is upset
                ClearCrowd(who);
                _arcade.Break();
                Rate(RatingEvent.ScaredCrowd);
                _player.Bump(0.06f);
                Haptics.Pulse(20);
                Services.Audio.Play(Logic.Audio.Sfx.BrakeSqueal, 0.7f);
                string bad, line;
                switch (who.Kind)
                {
                    case HazardKind.Bayanihan: bad = "MUNTIK MABANGGA ANG BAYANIHAN! HUMINTO"; line = _rng.Chance(0.5) ? "HOY! MAY BUHAT KAMI!" : "DAHAN-DAHAN NAMAN!"; break;
                    case HazardKind.Videoke: bad = "MUNTIK MASAGASAAN ANG NAGVI-VIDEOKE!"; line = _rng.Chance(0.5) ? "HOY! NAGKAKANTAHAN DITO!" : "WALANG RESPETO SA MANG-AAWIT!"; break;
                    case HazardKind.BallKid: bad = "MUNTIK MASAGASAAN ANG BATA! PRENO!"; line = "WAAAH! BOLA KO!"; break;
                    default: bad = "MUNTIK MAKASAGASA! HUMINTO SA TUMATAWID"; line = _rng.Chance(0.5) ? "HOY! MAY TUMATAWID!" : "DAHAN-DAHAN NAMAN!"; break;
                }
                Services.UI.Float(bad, UIManager.FloatKind.Bad);
                var t = who.transform;
                Services.UI.Say(line, () => t.position + Vector3.up * 2.2f, true);
            }
        }

        /// <summary>The jeepney "has" the bridge from this far before the deck (m).</summary>
        private const float BridgeClaimMargin = 3f;
        /// <summary>An oncoming vehicle waiting for you stops this far past the far end of the deck (m).</summary>
        private const float BridgeHoldPast = 1.5f;
        private float _bridgeHoldAt = -1f;

        /// <summary>You got to the bridge first: the oncoming driver stops at the far end and waves you on (once per bridge).</summary>
        private void BridgeGaveWay(Hazard h)
        {
            if (_bridgeHoldAt == _bridgeGaveWayAt) return;
            _bridgeGaveWayAt = _bridgeHoldAt;
            var t = h.transform;
            Services.UI.Say(_rng.Chance(0.5) ? "SIGE, MAUNA KA NA!" : "DAAN NA, BOSS!", () => t.position + Vector3.up * 2.2f);
        }

        /// <summary>You slowed down or waited for them: thanks, score, a tip.</summary>
        private void PeopleThanks(Hazard who, RouteRules.PeopleRule rule)
        {
            var t = who.transform;
            Rate(RatingEvent.Smooth);
            switch (who.Kind)
            {
                case HazardKind.Bayanihan:
                    _score.AddScore(rule.ThanksScore);
                    _score.AddCoins(rule.TipCoins);
                    Services.Audio.PlayCoin(1f);
                    _fx.Confetti(t.position + Vector3.up * 2.5f, 14);
                    Services.UI.Float($"SALAMAT SA PAGHINTAY! BAYANIHAN +{rule.ThanksScore} · +{rule.TipCoins} PISO", UIManager.FloatKind.Good);
                    Services.UI.Say(_rng.Chance(0.5) ? "SALAMAT PO, MANONG!" : "MABUHAY ANG BAYANIHAN!", () => t.position + Vector3.up * 2.8f);
                    break;
                case HazardKind.Videoke:
                    if (HasRiders)
                    {
                        // the riders sing along as you roll slowly past
                        _score.AddScore(rule.ThanksScore);
                        _score.AddCoins(rule.TipCoins);
                        Services.Audio.PlayCoin(1.15f);
                        Services.UI.Float($"SING-ALONG! +{rule.ThanksScore} · TIP +{rule.TipCoins}", UIManager.FloatKind.Big);
                        Services.UI.Say(_rng.Chance(0.5) ? "KANTA PA, KUYA!" : "ISA PANG KANTA!", _passengers.RiderHead());
                    }
                    else
                    {
                        _score.AddScore(rule.ThanksScore / 2);
                        Services.UI.Float($"SALAMAT SA PAGMENOR! +{rule.ThanksScore / 2}", UIManager.FloatKind.Good);
                    }
                    Services.UI.Say(_rng.Chance(0.5) ? "SALAMAT, PARE! TAGAY TAYO!" : "KANTAHAN NA!", () => t.position + Vector3.up * 2.2f);
                    break;
                case HazardKind.BallKid:
                    _score.AddScore(rule.ThanksScore);
                    Services.UI.Float($"NAKUHA ANG BOLA! +{rule.ThanksScore}", UIManager.FloatKind.Good);
                    Services.UI.Say(Logic.RiderDialects.Phrase("SALAMAT PO, KUYA!"), () => t.position + Vector3.up * 1.4f);
                    break;
                default:
                    _score.AddScore(rule.ThanksScore);
                    Services.UI.Float($"SALAMAT SA PAGHINTO! +{rule.ThanksScore}", UIManager.FloatKind.Good);
                    if (HasRiders) { _score.AddCoins(rule.TipCoins); Services.Audio.PlayCoin(1f); }
                    Services.UI.Say(_rng.Chance(0.5) ? "SALAMAT PO, MANONG!" : "DIYOS NA ANG BAHALA SA 'YO!", () => t.position + Vector3.up * 2.2f);
                    break;
            }
        }

        /// <summary>A honk: the videoke dancers step back to the tent, the kid stops at the edge (no harm, no thanks). Returns true if someone did.</summary>
        private bool HornPeople()
        {
            Hazard who = null;
            float px = _player.transform.localPosition.x;
            foreach (var o in _obstacles.Active)
            {
                if (o.Hit || !HazardCatalog.IsPeople(o.Kind) || !RouteRules.People(o.Kind).HornClears) continue;
                float z = o.transform.localPosition.z;
                if (z < 3f || z > 60f || Mathf.Abs(o.transform.localPosition.x - px) > _cfg.laneSpacing + _cfg.playerHalfWidth) continue;
                if (who == null || z < who.transform.localPosition.z) who = o;
            }
            if (who == null) return false;
            ClearCrowd(who);
            var t = who.transform;
            bool kid = who.Kind == HazardKind.BallKid;
            Services.UI.Float(kid ? "HUMINTO ANG BATA SA GILID" : "TUMABI ANG MGA SUMASAYAW", UIManager.FloatKind.Info);
            Services.UI.Say(kid ? "SORRY PO!" : _rng.Chance(0.5) ? "SORRY, PARE! TULOY KA!" : "SIGE, DAAN KA!", () => t.position + Vector3.up * (kid ? 1.4f : 2.2f));
            return true;
        }

        private void ClearCrowd(Hazard crowd)
        {
            crowd.Hit = true;
            crowd.SteppedAside = true;
            var c = crowd.GetComponent<BoxCollider>();
            if (c != null) c.enabled = false;
        }

        // ---------------------------------------------------------------- PABILI
        /// <summary>
        /// Is the jeepney on the next PABILI stall's box (any overlap, like a PARA box)? Then BRAKE
        /// always stops it inside the box (<see cref="ParaBox"/>), on every route with stalls.
        /// </summary>
        private bool PabiliBox(out float zoneZ)
        {
            zoneZ = 0f;
            if (_pabili == null) return false;
            var s = _pabili.Next();
            if (s == null) return false;
            zoneZ = s.transform.localPosition.z;
            return StopRules.InZone(zoneZ, _player.transform.localPosition.x, _cfg.LaneX(s.Stop.Lane), _cfg, PabiliRules.ZoneLength);
        }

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
                        bool mask = s.Stop.Item == PabiliRules.Mask, durian = s.Stop.Item == "DURIAN";
                        // Davao: BAWAL ANG DURIAN SA LOOB NG JEEP, so the durian rides home sealed in a box
                        Services.UI.Say(mask ? (_rng.Chance(0.5) ? "SALAMAT, KUYA! MAKAKAHINGA NA!" : "MAY MASK NA KAMI! TULOY TAYO!")
                            : durian ? (_rng.Chance(0.5) ? "NAKAKAHON PO, KUYA! WALANG AMOY!" : "SALAMAT! PANG-UWI 'TO, SELYADO!")
                            : _rng.Chance(0.5) ? "SALAMAT, KUYA! ANG SARAP!" : "AYOS! PASALUBONG 'TO!", _passengers.RiderHead());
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
            if (_env == EnvironmentKind.Nayon)
            {
                if (RouteSections.OnSpillway(_env, w)) { line = "SPILLWAY · DAHAN-DAHAN SA TUBIG"; return true; }
                float spill = RouteSections.NextSpillway(w) + RouteSections.SpillwayMargin - w;
                if (spill > 0f && spill < 100f) { line = $"SPILLWAY {Mathf.CeilToInt(spill)} m · MAG-MENOR"; return true; }
            }
            if (_env == EnvironmentKind.Nayon)
            {
                float b = RouteSections.NextBridge(w - RouteSections.DeckTo - _cfg.playerHalfLength - 1f);
                float d0 = b + RouteSections.DeckFrom, d1 = b + RouteSections.DeckTo, front = w + _cfg.playerHalfLength;
                if (_onBridge) { line = "TULAY NA KAHOY · MAX 20 KM/H · ISA-ISA LANG"; return true; }
                float to = d0 - front;
                if (to > 0f && to < 110f)
                {
                    line = BridgeTaken(d0, d1, w) != null ? "MAY KASALUBONG SA TULAY · HINTO MUNA" : $"TULAY {Mathf.CeilToInt(to)} m · MAG-MENOR · MAX 20 KM/H";
                    return true;
                }
            }
            foreach (var o in _obstacles.Active)
            {
                if (o.Hit || o.transform.localPosition.z <= 0f || o.transform.localPosition.z >= 45f) continue;
                switch (o.Kind)
                {
                    case HazardKind.Crowd: line = "TUMATAWID! HINTO · HUWAG BUSINA"; return true;
                    case HazardKind.Bayanihan: line = "BAYANIHAN! HINTO · HUWAG BUSINA"; return true;
                    case HazardKind.Videoke: line = "VIDEOKE PARTY · MAG-MENOR O BUSINA"; return true;
                    case HazardKind.BallKid: line = "MAY BATA SA DAAN! PRENO O BUSINA"; return true;
                }
            }
            foreach (var o in _obstacles.Active)
                if (o.Kind == HazardKind.Palay && !o.Hit && o.transform.localPosition.z > -o.Def.HalfLength && o.transform.localPosition.z < 60f)
                { line = "PALAY SA DAAN · LUMIPAT NG LANE KUNG LIGTAS"; return true; }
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
                if (HazardCatalog.IsPeople(o.Kind) && RouteRules.People(o.Kind).HornRude && !o.Hit && o.transform.localPosition.z > 0f && o.transform.localPosition.z < 40f)
                {
                    Rate(RatingEvent.RudeHorn);
                    var t = o.transform;
                    bool load = o.Kind == HazardKind.Bayanihan;
                    Services.UI.Float(load ? "BASTOS! HUWAG BUSINAHAN ANG BAYANIHAN" : "HUWAG BUSINAHAN ANG TUMATAWID", UIManager.FloatKind.Bad);
                    Services.UI.Say(load ? (_rng.Chance(0.5) ? "BASTOS! MABIGAT 'TO!" : "SANDALI LANG, MANONG!") : _rng.Chance(0.5) ? "ANO BA 'YAN, MANONG!" : "SANDALI LANG PO!", () => t.position + Vector3.up * 2.2f, true);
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
                    if (HasRiders && _rng.Chance(0.6)) Services.UI.Say(Logic.RiderDialects.Phrase("WAAAH! DUMUDULAS!"), _passengers.RiderHead(), true);
                }
                else
                {
                    _player.Bump(0.04f);
                    _score.AddScore(30);
                    Services.UI.Float("BUHANGIN · SMOOTH +30", UIManager.FloatKind.Good);
                }
                return true;
            }
            if (h.Kind == HazardKind.AshDrift) { HitAshDrift(h); return true; }
            if (h.Kind == HazardKind.Palay) { HitPalay(h); return true; }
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
