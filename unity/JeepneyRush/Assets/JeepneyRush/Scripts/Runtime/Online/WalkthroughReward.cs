using JeepneyRush.Logic;

namespace JeepneyRush
{
    /// <summary>
    /// Pays the guided first ride's coins once: the server when online (jr_walkthrough_claim), else the
    /// save file. If the server can't be reached yet, it is retried the next time the menu opens.
    /// </summary>
    public static class WalkthroughReward
    {
        public static void Pay(bool skipped, System.Action<int> paid = null)
        {
            var d = Services.Save.Data;
            if (d.walkthroughPaid) return;
            var o = Services.Online;
            if (o == null || !o.Configured)
            {
                d.walkthroughPaid = true;
                d.coins += Walkthrough.Reward;
                Services.Save.Save();
                paid?.Invoke(Walkthrough.Reward);
                return;
            }
            if (!o.SignedIn) return; // the guest account is still being made: retried from the menu
            o.WalkthroughClaim(skipped, (ok, msg, reward) =>
            {
                if (!ok && msg != OnlineService.ReasonText("already_claimed")) return; // offline: try again later
                d.walkthroughPaid = true;
                Services.Save.Save();
                if (ok) paid?.Invoke(reward > 0 ? reward : Walkthrough.Reward);
            });
        }

        /// <summary>Called when the menu opens: finishes a payment that couldn't reach the server.</summary>
        public static void Retry()
        {
            var d = Services.Save?.Data;
            if (d != null && d.walkthroughDone && !d.walkthroughPaid) Pay(false);
        }
    }
}
