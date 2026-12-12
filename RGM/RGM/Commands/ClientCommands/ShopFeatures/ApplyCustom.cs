using CommandSystem;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Interactables.Interobjects.DoorUtils;
using RGM.API.Features;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using LabKeycardItem = LabApi.Features.Wrappers.KeycardItem;
using LabPlayer = LabApi.Features.Wrappers.Player;

namespace RGM.Commands.ClientCommands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class ApplyChangeDisplayNickname : ICommand
    {
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            string args = string.Join(" ", arguments).Trim();

            if (args.Count() > 20)
            {
                response = "닉네임은 최대 20자까지만 허용됩니다.\n-";
                return false;
            }

            if (args.Contains(",") || args.Contains("\"") || args.Contains("["))
            {
                response = "닉네임에 허용되지 않는 특수문자(',', '\"', '[')가 포함되어 있습니다.\n-";
                return false;
            }

            if (UsersManager.UsersCache.ContainsKey(player.UserId))
            {
                List<string> uc = UsersManager.UsersCache[player.UserId];

                if (uc[7].Split('/').Contains("커스텀 닉네임"))
                {
                    uc[5] = args == "" ? "0" : args;
                    UsersManager.UsersCache[player.UserId] = uc;

                    response = "닉네임 변경 완료!\n-";

                    UsersManager.SaveUsers();
                    return true;
                }
                else
                {
                    response = "해당 기능은 상점에서 구매할 수 있습니다.\n-";
                    return false;
                }
            }
            else
            {
                response = "플레이어 정보를 찾을 수 없습니다.\n-";
                return false;
            }
        }

        public string Command { get; } = "applychangedisplaynickname";

        public string[] Aliases { get; } = { "acdn", "닉네임" };

        public string Description { get; } = "[RGM] 다른 유저에게 보여지는 이름을 수정합니다.";

        public bool SanitizeResponse { get; } = true;
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class ApplyChangeCustomInfo : ICommand
    {
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            string args = string.Join(" ", arguments).Trim();

            if (args.Count() > 50)
            {
                response = "인포는 최대 50자까지만 허용됩니다.\n-";
                return false;
            }

            if (args.Contains(",") || args.Contains("\"") || args.Contains("["))
            {
                response = "인포에 허용되지 않는 특수문자(',', '\"', '[')가 포함되어 있습니다.\n-";
                return false;
            }

            if (UsersManager.UsersCache.ContainsKey(player.UserId))
            {
                List<string> uc = UsersManager.UsersCache[player.UserId];

                if (uc[7].Split('/').Contains("커스텀 인포"))
                {
                    uc[6] = args == "" ? "0" : args;
                    UsersManager.UsersCache[player.UserId] = uc;

                    response = "인포 변경 완료!\n-";

                    UsersManager.SaveUsers();
                    return true;
                }
                else
                {
                    response = "해당 기능은 상점에서 구매할 수 있습니다.\n-";
                    return false;
                }
            }
            else
            {
                response = "플레이어 정보를 찾을 수 없습니다.\n-";
                return false;
            }
        }

        public string Command { get; } = "인포";

        public string[] Aliases { get; } = { "acci" };

        public string Description { get; } = "[RGM] 다른 유저에게 보여지는 역할 설명을 수정합니다.";

        public bool SanitizeResponse { get; } = true;
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class CustomKeycard : ICommand
    {
        private static readonly Dictionary<string, ItemType> TypeMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["TaskForce"] = ItemType.KeycardCustomTaskForce,
            ["Site02"] = ItemType.KeycardCustomSite02,
            ["Management"] = ItemType.KeycardCustomManagement,
            ["MetalCase"] = ItemType.KeycardCustomMetalCase,
        };

        private static readonly Dictionary<string, string> NamedColors = new(StringComparer.OrdinalIgnoreCase)
        {
            ["red"] = "#ff0000",
            ["blue"] = "#0000ff",
            ["green"] = "#00ff00",
            ["yellow"] = "#ffff00",
            ["orange"] = "#ffa500",
            ["purple"] = "#800080",
            ["pink"] = "#ff69b4",
            ["white"] = "#ffffff",
            ["black"] = "#000000",
            ["gray"] = "#808080",
            ["grey"] = "#808080",
            ["cyan"] = "#00ffff",
            ["magenta"] = "#ff00ff",
        };

        private static HashSet<ItemType> CustomKeycards { get; set; } = new HashSet<ItemType>()
        {
            ItemType.KeycardCustomManagement,
            ItemType.KeycardCustomMetalCase,
            ItemType.KeycardCustomTaskForce,
            ItemType.KeycardCustomSite02,
            ItemType.KeycardChaosInsurgency,
            ItemType.KeycardO5,
            ItemType.SurfaceAccessPass
        };

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            response = "";
            Player player = Player.Get(sender);

            if (UsersManager.UsersCache.ContainsKey(player.UserId))
            {
                List<string> uc = UsersManager.UsersCache[player.UserId];

                if (uc[7].Split('/').Contains("커스텀 키카드")) 
                { 
                    // 허용
                }
                else
                {
                    response = "해당 기능은 상점에서 구매할 수 있습니다.";
                    return false;
                }
            }
            else
            {
                response = "해당 기능은 상점에서 구매할 수 있습니다.";
                return false;

            }

            if (!player.IsAlive)
            {
                response = "살아있을 때만 이 명령어를 사용할 수 있습니다.";
                return false;
            }

            if (arguments.Count != 5)
            {
                response = Usage();
                return false;
            }

            string typeArg = arguments.At(0);
            string labelArg = arguments.At(1);
            string permColorArg = arguments.At(2);
            string tintColorArg = arguments.At(3);
            string labelTextColorArg = arguments.At(4);

            if (!TypeMap.TryGetValue(typeArg, out ItemType targetCustomType))
            {
                response = "올바른 커스텀 키카드 타입이 아닙니다.\n" + Usage();
                return false;
            }

            Item item = player.CurrentItem;
            if (item is not Keycard heldKeycard)
            {
                response = "특정 키카드를 반드시 들어주셔야 합니다.";
                return false;
            }

            if (CustomKeycards.Contains(heldKeycard.Type))
            {
                response = "이 키카드는 변형이 불가한 카드입니다.";
                return false;
            }

            string label = (labelArg ?? "").Replace('_', ' ').Trim();
            if (string.IsNullOrWhiteSpace(label))
            {
                response = "라벨(Label) 부분은 비워둘 수 없습니다.";
                return false;
            }

            if (label.Length > 24)
            {
                response = "라벨(Label)은 최대 24자까지만 허용됩니다.";
                return false;
            }

            if (!TryParseColor(permColorArg, out Color permColor))
            {
                response = $"잘못된 권한 색상: {permColorArg}";
                return false;
            }
            if (!TryParseColor(tintColorArg, out Color tintColor))
            {
                response = $"잘못된 기본 색조 색상: {tintColorArg}";
                return false;
            }
            if (!TryParseColor(labelTextColorArg, out Color labelTextColor))
            {
                response = $"잘못된 라벨 텍스트 색상: {labelTextColorArg}";
                return false;
            }

            LabPlayer labPlayer = LabPlayer.Get(player.ReferenceHub);
            if (labPlayer == null)
            {
                response = "플레이어 정보를 찾을 수 없습니다.";
                return false;
            }

            var (lvl1, lvl2, lvl3) = GetLevelsFromVanillaCard(heldKeycard.Type);
            KeycardLevels permissions = new(lvl1, lvl2, lvl3);

            string invName = label;
            string holder = (player.DisplayNickname ?? string.Empty).Trim();
            if (holder.Length > 100)
                holder = holder.Substring(0, 100);

            byte wear = 0;
            string serial = MakeSerial(player).ToString();
            int rankDetail = 0;

            ItemType originalType = heldKeycard.Type;
            player.RemoveItem(heldKeycard);

            LabKeycardItem created = targetCustomType switch
            {
                ItemType.KeycardCustomSite02 => LabKeycardItem.CreateCustomKeycardSite02(
                    labPlayer,
                    new LabApi.Features.Wrappers.CustomKeycardSite02Params(
                        invName, holder, label, permissions, tintColor, permColor, labelTextColor, wear)),
                ItemType.KeycardCustomTaskForce => LabKeycardItem.CreateCustomKeycardTaskForce(
                    labPlayer,
                    new LabApi.Features.Wrappers.CustomKeycardTaskForceParams(
                        invName, label, permissions, tintColor, permColor, serial, rankDetail)),
                ItemType.KeycardCustomMetalCase => LabKeycardItem.CreateCustomKeycardMetal(
                    labPlayer,
                    new LabApi.Features.Wrappers.CustomKeycardMetalParams(
                        invName, holder, label, permissions, tintColor, permColor, labelTextColor, serial)),
                ItemType.KeycardCustomManagement => LabKeycardItem.CreateCustomKeycardManagement(
                    labPlayer,
                    new LabApi.Features.Wrappers.CustomKeycardManagementParams(
                        invName, label, permissions, tintColor, permColor, labelTextColor)),
                _ => null
            };

            if (created == null)
            {
                player.AddItem(originalType);
                response = "커스텀 키카드 생성에 실패했습니다.";
                return false;
            }

            response = $"커스텀 키카드가 만들어졌습니다: [{typeArg}] {label}";
            return true;
        }

        private static string Usage()
        {
            return "나만의 키카드를 만들려면 .keycard (키카드 유형) (라벨) (권한 색상) (기본 색조 색상) (라벨 텍스트 색상)을 입력하세요.\n" +
                    "| 라벨에는 단어 사이에 공백 대신 '_'를 입력하세요.\n" +
                    "| 색상에는 16진수 값 또는 이름을 사용하세요.\n" +
                    "| 키카드 유형은 TaskForce/Site02/Management/MetalCase 입니다.";
        }

        private static bool TryParseColor(string input, out Color colorOut)
        {
            colorOut = default;
            if (string.IsNullOrWhiteSpace(input)) return false;

            input = input.Trim();

            if (NamedColors.TryGetValue(input, out string mapped))
                return ColorUtility.TryParseHtmlString(mapped, out colorOut);

            if (!input.StartsWith("#")) input = "#" + input;

            return ColorUtility.TryParseHtmlString(input, out colorOut);
        }

        private static int MakeSerial(Player p)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + p.Id;
                h = h * 31 + (int)(DateTime.UtcNow.Ticks & 0xFFFF);
                return Math.Abs(h % 1000000) + 1;
            }
        }

        private static (int level1, int level2, int level3) GetLevelsFromVanillaCard(ItemType vanilla)
        {
            return vanilla switch
            {
                ItemType.KeycardJanitor => (1, 0, 0),
                ItemType.KeycardZoneManager => (1, 0, 1),
                ItemType.KeycardScientist => (2, 0, 0),
                ItemType.KeycardResearchCoordinator => (2, 0, 1),
                ItemType.KeycardContainmentEngineer => (3, 0, 1),

                ItemType.KeycardGuard => (1, 1, 1),
                ItemType.KeycardMTFPrivate => (2, 2, 1),
                ItemType.KeycardMTFOperative => (2, 2, 2),
                ItemType.KeycardMTFCaptain => (2, 3, 2),

                ItemType.KeycardFacilityManager => (3, 0, 3),

                _ => (0, 0, 0),
            };
        }

        public string Command { get; } = "키카드";
        public string[] Aliases { get; } = { "keycard", "커스텀키카드" };
        public string Description { get; } = "[RGM] 커스텀 키카드를 만들어보세요.";
        public bool SanitizeResponse { get; } = true;
    }
}
