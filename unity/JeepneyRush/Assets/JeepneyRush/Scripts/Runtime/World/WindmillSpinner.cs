using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Turns a wind turbine's blades about their hub like the real Bangui turbines (~14 rpm,
    /// clockwise seen from the front). Each turbine has its own start angle and a slightly
    /// different speed, so a row of them never turns in lockstep.
    /// </summary>
    public sealed class WindmillSpinner : MonoBehaviour
    {
        /// <summary>Degrees per second around 14 rpm.</summary>
        public const float BaseSpeed = 84f;
        private float _angle, _speed;

        public void Init(float phase)
        {
            _angle = phase * Mathf.Rad2Deg;
            float f = Mathf.Repeat(phase * 7.31f, 1f);
            _speed = BaseSpeed * (0.85f + 0.3f * f);
            Apply();
        }

        private void Update()
        {
            _angle = Mathf.Repeat(_angle - _speed * Time.deltaTime, 360f); // negative about +Z = clockwise seen from -Z (the road)
            Apply();
        }

        private void Apply() => transform.localRotation = Quaternion.Euler(0f, 0f, _angle);
    }
}
