using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class PopupFilterTests
    {
        [TestCase("HUMP! ARAY!")] [TestCase("LUBAK! ARAY!")] [TestCase("RATING -0.3")] [TestCase("+2 SAKAY!")]
        [TestCase("TIP +5!")] [TestCase("SUNOD-SUNOD x1.2!")] [TestCase("PUTIK!")] [TestCase("BAHA!")]
        [TestCase("GABI NA! · BUKAS ANG ILAW")] [TestCase("TUMILA NA ANG ULAN!")] [TestCase("R · ATRAS")]
        [TestCase("ESTUDYANTE SUMAKAY")] [TestCase("2 NAKASABIT!")] [TestCase("DAHAN-DAHAN! +40")]
        [TestCase("+1 PAROL!")] [TestCase("FEVER x2 PAMASAHE!")] [TestCase("TALO SI BOSS DAGUL!")] [TestCase("")]
        public void SmallPlayByPlayIsMuted(string text) => Assert.IsTrue(PopupFilter.Muted(text), text);

        [TestCase("x3 COMBO!")] [TestCase("COIN RUSH! +2")] [TestCase("MUNTIK NA! +50")] [TestCase("TURBO!")]
        [TestCase("MAGNET!")] [TestCase("SHIELD!")] [TestCase("+1 BUHAY!")] [TestCase("+1 GEM!")]
        [TestCase("PASADA FEVER!")] [TestCase("AGAWAN NG PASAHERO!")] [TestCase("NAUNA KA!")] [TestCase("INAGAW! NAUNA SI BOSS DAGUL")]
        [TestCase("BANGGA!")] [TestCase("COMBO BROKEN")] [TestCase("TICKET! -20 COINS")] [TestCase("-1 PASAHERO")]
        [TestCase("UMUULAN! MADULAS ANG DAAN")] [TestCase("SIGNAL NO. 2! MAG-INGAT!")] [TestCase("MAKAPAL ANG HAMOG! DAHAN-DAHAN")]
        [TestCase("TRAFFIC JAM!")] [TestCase("PARA! PRENO!")] [TestCase("3 BABA · +24")] [TestCase("LOLA SUMAKAY · DAHAN-DAHAN!")]
        [TestCase("HINAHABOL KA NG PULIS!")] [TestCase("TERMINAL NA!")] [TestCase("ARANGKADA!")] [TestCase("LIKO COMBO x3! +90")]
        [TestCase("POSTCARD: BURNHAM PARK!")] [TestCase("SOBRANG BILIS SA LIKO!")] [TestCase("PABABA · PRENO!")]
        public void ImportantAndExcitingPopupsStay(string text) => Assert.IsFalse(PopupFilter.Muted(text), text);
    }
}
