using System.Collections.Generic;
using Exiled.API.Features;
using MEC;

namespace RGM.Discord.IEnumerators
{
    public class ServerManagers
    {
        public static IEnumerator<float> SendHeartbeat()
        {
            while (true)
            {
                Log.Info("heartbeat sent");
                yield return Timing.WaitForSeconds(30f);
            }
        }
    }
}