using Exiled.API.Enums;
using Exiled.API.Features;
using MEC;
using RGM.API.Features;
using RGM.Modes;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RGM.RGM.Modes.Lock.Rank.RankAbilityList.변칙성
{
    [RankAbility("변칙 감지", "주변에 SCP가 있다면 시야가 잠시 흐려집니다.", RankAbilityType.변칙_감지, RankCategory.시설_경비, RankAbilityCategory.변칙성, "‼")]
    public class 변칙_감지 : RankAbility
    {
        int cooldown = 30;
        CoroutineHandle handle;

        public override void OnEnabled()
        {
            handle = Timing.RunCoroutine(loop());
        }

        public override void OnDisabled()
        {
            Timing.KillCoroutines(handle);
        }

        bool isDetected()
        {
            foreach (var player in Player.List.Where(x => x.IsScpRole()))
            {
                if (Vector3.Distance(Owner.Position, player.Position) < 15)
                    return true;
            }

            return false;
        }

        IEnumerator<float> loop()
        {
            while (true)
            {
                while (!isDetected())
                    yield return Timing.WaitForSeconds(1);

                Owner.AddEffect(EffectType.Blindness, 1, 0.5f);

                yield return Timing.WaitForSeconds(cooldown);
            }
        }
    }
}
