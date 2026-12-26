using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// A roadside pickup point: waiting shed, stop sign, yellow PARA zone (trigger),
    /// floating arrow and the commuters waving the jeepney down.
    /// </summary>
    public sealed class PassengerStopView : MonoBehaviour
    {
        public PassengerStop Stop;
        public bool Done;
        public readonly List<Transform> Waiting = new List<Transform>();
        public readonly List<int> WaitingVariants = new List<int>();
        public Transform Shed, Arrow, DropArrow, Zone;
        public GameObject Sign;
        public BoxCollider Trigger;
        /// <summary>Barker calling riders at this stop (may be switched off for quiet stops).</summary>
        public Transform Barker, BarkerArm;
        public bool HasBarker;
        /// <summary>The horn already called an extra rider here.</summary>
        public bool Called;
        public float BarkT, SendOffT;
        public int BarkerCalls;

        private GameObject _arrowStd, _arrowCb, _dropStd, _dropCb;
        /// <summary>Colour-blind markers are showing (Settings ▸ Accessibility).</summary>
        public bool CbShown { get; private set; }

        public void SetColourBlind(bool cb)
        {
            CbShown = cb;
            _arrowStd.SetActive(!cb); _dropStd.SetActive(!cb);
            _arrowCb.SetActive(cb); _dropCb.SetActive(cb);
        }

        /// <summary>The floating arrow: normal (yellow / green) and colour-blind (orange SAKAY / blue BABA) versions.</summary>
        private static Transform Marker(string name, bool drop, Transform parent, out GameObject std, out GameObject cb)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            std = ModelLibrary.Instantiate(ModelLibrary.StopArrow(drop), "std", holder, castShadows: false);
            cb = ModelLibrary.Instantiate(ModelLibrary.StopArrowCb(drop), "cb", holder, castShadows: false);
            return holder;
        }

        /// <param name="barrio">Sa Aming Nayon: a bamboo waiting shed and a rustic pickup spot instead of the steel shed and the painted box.</param>
        public static GameObject Create(float zoneWidth, float zoneLength, bool barrio = false)
        {
            var root = new GameObject("PassengerStop");
            var v = root.AddComponent<PassengerStopView>();
            v.Shed = ModelLibrary.Instantiate(barrio ? ModelLibrary.BambooShed() : ModelLibrary.Shed(), "Shed", root.transform).transform;
            v.Zone = ModelLibrary.Instantiate(barrio ? ModelLibrary.StopSpot(zoneWidth, zoneLength) : ModelLibrary.Zone(zoneWidth, zoneLength), "Zone", root.transform, castShadows: false).transform;
            v.Zone.gameObject.AddComponent<RoadDecal>().Root = root.transform; // the paint follows hills and bends
            v.Arrow = Marker("Arrow", false, root.transform, out v._arrowStd, out v._arrowCb);
            v.DropArrow = Marker("DropArrow", true, root.transform, out v._dropStd, out v._dropCb);
            v.SetColourBlind(false);
            var trig = new GameObject("Trigger");
            trig.transform.SetParent(root.transform, false);
            v.Trigger = trig.AddComponent<BoxCollider>();
            v.Trigger.isTrigger = true;
            v.Trigger.size = new Vector3(zoneWidth, 2.5f, zoneLength);
            v.Trigger.center = new Vector3(0, 1.25f, 0);
            var rb = trig.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            trig.AddComponent<StopZoneTrigger>().View = v;
            int bv = Random.Range(0, PropBuilder.PersonVariants);
            v.Barker = ModelLibrary.Instantiate(ModelLibrary.Get("barker" + bv, () => PropBuilder.Barker(bv)), "Barker", root.transform).transform;
            v.BarkerArm = ModelLibrary.Instantiate(ModelLibrary.Get("barker_arm" + bv, () => PropBuilder.BarkerArm(bv)), "Arm", v.Barker, castShadows: false).transform;
            var sh = PropBuilder.BarkerShoulder;
            v.BarkerArm.localPosition = new Vector3(sh.X, sh.Y, sh.Z);
            return root;
        }
    }

    /// <summary>Marker on the zone collider so CollisionHandler can find the stop.</summary>
    public sealed class StopZoneTrigger : MonoBehaviour
    {
        public PassengerStopView View;
    }
}
