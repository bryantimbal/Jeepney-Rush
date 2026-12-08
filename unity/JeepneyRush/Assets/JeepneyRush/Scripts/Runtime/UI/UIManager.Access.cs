using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>Accessibility and display options (Settings ▸ Accessibility / Display).</summary>
    public sealed partial class UIManager
    {
        /// <summary>Reduce motion: no camera shake, flashes or pulsing.</summary>
        public static bool ReduceMotion => Services.Save != null && Services.Save.Data.reduceMotion;
        public static bool ColourBlind => Services.Save != null && Services.Save.Data.colourBlind;
    }
}
